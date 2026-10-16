# Training regression models

`train_regression_model.py` trains a feed-forward network (PyTorch) that estimates goal distances and exports it to ONNX
for `RegressionModels.Onnx.OnnxModel` (the input/output normalization is part of the model).

## Setup

```
python3 -m venv training/.venv
training/.venv/bin/pip install --index-url https://download.pytorch.org/whl/cpu torch==2.14.1
training/.venv/bin/pip install -r training/requirements.txt
```

## Samples

Parquet files, one row per state:

| column | |
|---|---|
| `target` | goal distance |
| `domain`, `problem`, `state` | optional IDs, not used as features (`problem` can be used with `--split-by problem`) |
| any other numeric column | feature, e.g. subgraph counts and the FF value `ff` |

The model expects the features in the order listed in `model.json` (`features`).

## Usage

```
training/.venv/bin/python training/train_regression_model.py <files or directories> --output <dir> [--hidden 64,32] [--split-by problem]
```

Outputs `model.onnx`, `model.json` (features, settings, error measures), `model.pt` and `training_log.tsv`.
See `--help` for all options (loss, epochs, early stopping, learning rate, dropout, excluded features, ...).

### Loss

`--loss mse` (default), `l1`, `huber` work on the goal distance. `--loss msle` is the mean squared logarithmic error
(MSLE; `sklearn.metrics.mean_squared_log_error`, Keras `"msle"`), called LogMSE in the thesis (section 3.3.1): the mean
of (log(y + 1) - log(y' + 1))^2 for target y and output y'. It is minimized by training with MSE on
log(y + 1); the exported model includes the transformation back, exp(.) - 1, clamped at 0, so its output is still the
goal distance. Compared with MSE, it is much more accurate on states close to the goal (relative error) at the cost of
a larger absolute error far from it, which the thesis found much better for the search (section 5.5).

The metrics in `model.json` include MSE, MAE, quantiles of the absolute error, MSLE and the ratio
max((y + 1) / (y' + 1), (y' + 1) / (y + 1)) (mean and maximum) for both losses.
