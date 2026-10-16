"""Trains a feed-forward regression model (goal-distance estimator) on stored samples and exports it to ONNX.

Input: one or more Parquet files (or directories with them), one row per state:
  - target column (default "target"): the goal distance;
  - optional ID columns (default "domain", "problem", "state"), not used as features;
  - all other numeric columns are features (e.g. subgraph counts f0, f1, ... and the FF value "ff").

Output (in --output):
  - model.onnx: input "features" [batch, n] float32 -> output "value" [batch, 1] float32. The normalization of inputs and
    targets (and, for --loss msle, the logarithmic transformation of the target) is part of the model, so it can be used
    directly by RegressionModels.Onnx.OnnxModel;
  - model.json: feature column names (in the order the model expects them), the architecture, training settings and metrics;
  - model.pt: the PyTorch weights (for further training);
  - training_log.tsv: train/validation loss per epoch.

Losses: mse, l1, huber (on the goal distance), and msle, the mean squared logarithmic error (called LogMSE in the thesis,
section 3.3.1; e.g. sklearn.metrics.mean_squared_log_error, Keras "msle"): mean of (log(y + 1) - log(y' + 1))^2 for target y
and output y'. It is minimized by training with MSE on log(y + 1);
the model's output is then exp(.) - 1, clamped at 0 (the thesis replaces negative estimates by 0).

Example:
  training/.venv/bin/python training/train_regression_model.py data/zenotravel/samples --output data/zenotravel/models/mlp --hidden 64,32
"""
import argparse
import json
import math
import time
from pathlib import Path

import numpy as np
import onnxruntime
import pyarrow.parquet as pq
import torch
from torch import nn


def parse_args():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("inputs", nargs="+", type=Path, help="Parquet files or directories with Parquet files")
    p.add_argument("--output", type=Path, required=True, help="output directory")
    p.add_argument("--target", default="target", help="target column (default: target)")
    p.add_argument("--id-columns", default="domain,problem,state", help="non-feature columns, comma-separated")
    p.add_argument("--exclude", default="", help="feature columns to leave out, comma-separated (e.g. ff)")
    p.add_argument("--hidden", default="64,32", help="sizes of the hidden layers, comma-separated (default: 64,32)")
    p.add_argument("--dropout", type=float, default=0.0)
    p.add_argument("--loss", choices=["mse", "l1", "huber", "msle"], default="mse")
    p.add_argument("--epochs", type=int, default=200)
    p.add_argument("--patience", type=int, default=20, help="stop after this many epochs without validation improvement")
    p.add_argument("--batch-size", type=int, default=1024)
    p.add_argument("--lr", type=float, default=1e-3)
    p.add_argument("--weight-decay", type=float, default=0.0)
    p.add_argument("--validation", type=float, default=0.2, help="fraction of the data used for validation")
    p.add_argument("--split-by", default="", help="column whose values are kept together in the split (e.g. problem); random rows if empty")
    p.add_argument("--max-samples", type=int, default=0, help="use at most this many samples (random subset); 0 = all")
    p.add_argument("--seed", type=int, default=0)
    p.add_argument("--threads", type=int, default=0, help="CPU threads for PyTorch; 0 = default")
    return p.parse_args()


def list_files(inputs):
    files = []
    for path in inputs:
        files += sorted(path.rglob("*.parquet")) if path.is_dir() else [path]
    if not files:
        raise SystemExit("no Parquet files found")
    return files


def load(files, target, id_columns, exclude):
    """Returns (features [n, f] float32, targets [n] float32, feature names, group values or None per id column)."""
    tables = [pq.read_table(f) for f in files]
    names = [c for c in tables[0].column_names if c != target and c not in id_columns and c not in exclude]
    for f, t in zip(files, tables):
        missing = set(names + [target]) - set(t.column_names)
        if missing:
            raise SystemExit(f"{f}: missing columns {sorted(missing)}")
    x = np.concatenate([np.column_stack([t[c].to_numpy(zero_copy_only=False) for c in names]) for t in tables]).astype(np.float32)
    y = np.concatenate([t[target].to_numpy(zero_copy_only=False) for t in tables]).astype(np.float32)
    ids = {c: np.concatenate([t[c].to_numpy(zero_copy_only=False) for t in tables])
           for c in id_columns if all(c in t.column_names for t in tables)}
    return x, y, names, ids


def split(n, validation, groups, rng):
    """Indices of the training and validation samples; with groups, each group goes entirely to one side."""
    if groups is None:
        perm = rng.permutation(n)
        n_val = int(round(n * validation))
        return perm[n_val:], perm[:n_val]
    values = np.unique(groups)
    rng.shuffle(values)
    n_val = max(1, int(round(len(values) * validation)))
    is_val = np.isin(groups, values[:n_val])
    return np.flatnonzero(~is_val), np.flatnonzero(is_val)


class RegressionModel(nn.Module):
    """MLP with built-in standardization of the inputs and the target (so the exported model takes raw features).
    With log_target, the network estimates log(y + 1) (standardized by y_mean, y_std) and the output is exp(.) - 1, clamped at 0."""

    def __init__(self, n_features, hidden, dropout, x_mean, x_std, y_mean, y_std, log_target=False):
        super().__init__()
        self.log_target = log_target
        self.register_buffer("x_mean", torch.as_tensor(x_mean))
        self.register_buffer("x_std", torch.as_tensor(x_std))
        self.register_buffer("y_mean", torch.as_tensor(y_mean))
        self.register_buffer("y_std", torch.as_tensor(y_std))
        layers, size = [], n_features
        for h in hidden:
            layers += [nn.Linear(size, h), nn.ReLU()] + ([nn.Dropout(dropout)] if dropout > 0 else [])
            size = h
        layers.append(nn.Linear(size, 1))
        self.net = nn.Sequential(*layers)

    def forward_normalized(self, x):
        """Output in the standardized (and, with log_target, logarithmic) target scale (used for the loss)."""
        return self.net((x - self.x_mean) / self.x_std)

    def forward(self, x):
        y = self.forward_normalized(x) * self.y_std + self.y_mean
        return torch.clamp(torch.expm1(y), min=0) if self.log_target else y

    def training_target(self, y):
        """The target in the scale of forward_normalized."""
        return ((torch.log1p(y) if self.log_target else y) - self.y_mean) / self.y_std


def error_measures(target, output):
    """The measures of the thesis (SupportMethods.getErrors): MSE and the 80/90/95% quantiles of the absolute error; also MSLE
    and the ratio max((y + 1) / (y' + 1), (y' + 1) / (y + 1)) of section 5.4.3 (outputs below 0 count as 0)."""
    abs_err = np.sort(np.abs(output - target))
    q = lambda p: float(abs_err[min(len(abs_err) - 1, int(len(abs_err) * p))])
    nonneg = np.maximum(output, 0)
    ratio = np.maximum((target + 1) / (nonneg + 1), (nonneg + 1) / (target + 1))
    return {"mse": float(np.mean((output - target) ** 2)), "mae": float(abs_err.mean()),
            "abs_err_q80": q(0.8), "abs_err_q90": q(0.9), "abs_err_q95": q(0.95),
            "msle": float(np.mean((np.log1p(target) - np.log1p(nonneg)) ** 2)),
            "ratio_mean": float(ratio.mean()), "ratio_max": float(ratio.max())}


def predict(model, x, batch_size=65536):
    model.eval()
    with torch.no_grad():
        return np.concatenate([model(torch.from_numpy(x[i:i + batch_size])).numpy()[:, 0] for i in range(0, len(x), batch_size)])


def main():
    args = parse_args()
    if args.threads:
        torch.set_num_threads(args.threads)
    rng = np.random.default_rng(args.seed)
    torch.manual_seed(args.seed)
    split_list = lambda s: [v for v in s.split(",") if v]
    hidden = [int(h) for h in split_list(args.hidden)]

    files = list_files(args.inputs)
    x, y, names, ids = load(files, args.target, split_list(args.id_columns), split_list(args.exclude))
    if args.max_samples and len(y) > args.max_samples:
        keep = rng.choice(len(y), args.max_samples, replace=False)
        x, y, ids = x[keep], y[keep], {c: v[keep] for c, v in ids.items()}
    if args.split_by and args.split_by not in ids:
        raise SystemExit(f"--split-by column {args.split_by} not found")
    train_idx, val_idx = split(len(y), args.validation, ids.get(args.split_by) if args.split_by else None, rng)
    print(f"{len(files)} files, {len(y)} samples, {len(names)} features; training {len(train_idx)}, validation {len(val_idx)}")

    x_train, y_train = x[train_idx], y[train_idx]
    log_target = args.loss == "msle"
    if log_target and (y < 0).any():
        raise SystemExit("--loss msle needs non-negative targets")
    t_train = np.log1p(y_train) if log_target else y_train  # the target in the scale the network learns
    x_std = x_train.std(axis=0)
    x_std[x_std == 0] = 1  # constant features
    t_std = max(float(t_train.std()), 1e-6)
    model = RegressionModel(len(names), hidden, args.dropout, x_train.mean(axis=0), x_std,
                            np.float32(t_train.mean()), np.float32(t_std), log_target)
    # msle: MSE of the standardized log(y + 1), i.e. MSLE / t_std^2
    loss_fn = {"mse": nn.MSELoss(), "l1": nn.L1Loss(), "huber": nn.HuberLoss(), "msle": nn.MSELoss()}[args.loss]
    optimizer = torch.optim.Adam(model.parameters(), lr=args.lr, weight_decay=args.weight_decay)

    with torch.no_grad():
        xt, yt = torch.from_numpy(x_train), model.training_target(torch.from_numpy(y_train))[:, None]
        xv, yv = torch.from_numpy(x[val_idx]), model.training_target(torch.from_numpy(y[val_idx]))[:, None]

    args.output.mkdir(parents=True, exist_ok=True)
    best_val, best_state, best_epoch, log = math.inf, None, 0, []
    start = time.time()
    for epoch in range(1, args.epochs + 1):
        model.train()
        perm = torch.randperm(len(xt))
        train_loss = 0.0
        for i in range(0, len(xt), args.batch_size):
            batch = perm[i:i + args.batch_size]
            optimizer.zero_grad()
            loss = loss_fn(model.forward_normalized(xt[batch]), yt[batch])
            loss.backward()
            optimizer.step()
            train_loss += loss.item() * len(batch)
        train_loss /= len(xt)
        model.eval()
        with torch.no_grad():
            val_loss = loss_fn(model.forward_normalized(xv), yv).item() if len(xv) else train_loss
        log.append((epoch, train_loss, val_loss))
        if val_loss < best_val:
            best_val, best_epoch = val_loss, epoch
            best_state = {k: v.clone() for k, v in model.state_dict().items()}
        if epoch == 1 or epoch % 10 == 0 or epoch - best_epoch >= args.patience:
            print(f"epoch {epoch}: train loss {train_loss:.5f}, validation loss {val_loss:.5f} (best {best_val:.5f} at {best_epoch}), {time.time() - start:.0f} s")
        if epoch - best_epoch >= args.patience:
            break
    model.load_state_dict(best_state)

    metrics = {"train": error_measures(y_train, predict(model, x_train))}
    if len(val_idx):
        metrics["validation"] = error_measures(y[val_idx], predict(model, x[val_idx]))
    print("metrics:", json.dumps(metrics, indent=1))

    # export and check that ONNX Runtime gives the same outputs
    onnx_path = args.output / "model.onnx"
    model.eval()
    torch.onnx.export(model, (torch.from_numpy(x[:2]),), onnx_path, input_names=["features"], output_names=["value"],
                      dynamic_shapes=({0: torch.export.Dim("batch")},), dynamo=True, external_data=False)
    check = x[: min(len(x), 1000)]
    onnx_out = onnxruntime.InferenceSession(onnx_path).run(None, {"features": check})[0][:, 0]
    max_diff = float(np.max(np.abs(onnx_out - predict(model, check))))
    if max_diff > 1e-3:
        raise SystemExit(f"ONNX output differs from PyTorch (max difference {max_diff})")

    torch.save(model.state_dict(), args.output / "model.pt")
    with open(args.output / "training_log.tsv", "w") as f:
        f.write("epoch\ttrain_loss\tvalidation_loss\n")
        f.writelines(f"{e}\t{t}\t{v}\n" for e, t, v in log)
    info = {"features": names, "target": args.target, "hidden": hidden, "dropout": args.dropout, "loss": args.loss,
            "best_epoch": best_epoch, "samples": len(y), "train_samples": len(train_idx), "validation_samples": len(val_idx),
            "split_by": args.split_by or None, "seed": args.seed, "inputs": [str(f) for f in files], "metrics": metrics,
            "onnx_check_max_difference": max_diff}
    (args.output / "model.json").write_text(json.dumps(info, indent=1))
    print(f"saved {onnx_path} (ONNX/PyTorch max difference {max_diff:.2e})")


if __name__ == "__main__":
    main()
