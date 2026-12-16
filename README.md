# PADD — heuristic learning for domain-independent planning

This branch (`develop`) contains the code of the PhD thesis

> Otakar Trunda: **Heuristic Learning for Domain-independent Planning**. Doctoral thesis, Charles University,
> Faculty of Mathematics and Physics, Department of Theoretical Computer Science and Mathematical Logic, Prague, 2022.
> Supervisor: prof. RNDr. Roman Barták, Ph.D.

ported to .NET 10 and to current machine-learning tools. The `master` branch holds the older
(2018–2019) development version of the project.

The thesis presents a way to learn a heuristic for A* automatically from previously solved problems of a planning domain:

1. every state is turned into an **object graph**: vertices for the objects (constants), predicate symbols, the facts
   that hold in the state and the goal facts (thesis, chapter 4);
2. the **features** of the state are the numbers of occurrences of small labeled subgraphs (up to 2–5 vertices) in its
   object graph, optionally together with the FastForward (FF) heuristic;
3. a **regression model** (a feed-forward neural network) learns to estimate the goal distance from the features,
   trained on states of the training problems with known goal distances;
4. the trained model is used as the heuristic of A* on new problems of the same domain.

The features don't depend on the domain, so the same procedure applies to any STRIPS domain; the thesis evaluates it on
Zenotravel and Blocks.

## Related publications

- Otakar Trunda, Roman Barták: Deep learning of heuristics for domain-independent planning. In *Proceedings of the 12th
  International Conference on Agents and Artificial Intelligence (ICAART 2020)*, Volume 2, pages 79–88. SCITEPRESS, 2020.
- Otakar Trunda, Roman Barták: Heuristic learning in domain-independent planning: theoretical analysis and experimental
  evaluation. In *Agents and Artificial Intelligence*, Lecture Notes in Computer Science, volume 12613, pages 254–279.
  Springer, 2021.

To cite the thesis:

```bibtex
@phdthesis{Trunda2022HeuristicLearning,
  author = {Otakar Trunda},
  title  = {Heuristic Learning for Domain-independent Planning},
  school = {Charles University, Faculty of Mathematics and Physics},
  address = {Prague},
  year   = {2022}
}
```

## Changes from the thesis version

The starting point is the source code of the thesis supplementary materials (first commit of this branch). Main changes:

- **.NET 10**, SDK-style projects; builds and runs on Linux.
- **Faster features.** The original code built the object graph of every evaluated state by writing it to a temporary
  PDDL file and parsing it (about 70 ms per state). `ObjectGraphTemplate` builds the part of the graph that is the same
  for all states once per problem and adds only the facts of the state (about 0.02 ms); the heuristic stores the
  features and its value with the states in the open list. The results are the same (checked by tests against a copy of
  the original code).
- **Models are ONNX files** (inference by ONNX Runtime) instead of BrightWire networks; training is done in Python
  (PyTorch), including the LogMSE loss of the thesis (mean squared logarithmic error).
- No BinaryFormatter: features generators are JSON files, training samples Parquet files.
- The SAS files match the published training data for all training problems.

Details, including library choices and known differences, are in [docs/PortingNotes.md](docs/PortingNotes.md).

## Repository layout

| Folder | Contents |
|---|---|
| `PAD/` | PAD, the planner (PDDL and SAS+ input, A* and other searches, heuristics) by Tomáš Hurt, with the extensions used by the thesis code |
| `PAD_HL/PADD_Support/` | object graphs and features (`KnowledgeExtraction/`), domain-specific solvers used to compute goal distances of training states (`DomainDependentSolvers/`), state sampling |
| `PAD_HL/PADD_WithRegressionModels/` | the learned heuristic (`SimpleFFRegressionModelHeuristic`), export of training samples, experiment code |
| `external/GraphUtils/` | labeled graphs, subgraph counting (`Subgraphs_FeaturesGenerator`) |
| `external/Utils/` | general utilities |
| `RegressionModels/` | model interface and the ONNX model loader |
| `training/` | training of the models in Python ([training/README.md](training/README.md)) |
| `Visualizer/` | Avalonia viewer of object graphs, domain states and other knowledge graphs |
| `benchmarks/benchmarksSAS_ALL_withoutAxioms/` | Zenotravel and Blocks problems (SAS+, PDDL, plans, bounds) |
| `*.Tests/` | tests (MSTest) |
| `docs/` | porting notes and the README of the thesis supplementary materials |

## Building and testing

Requirements: .NET 10 SDK; for training, Python 3 (see [training/README.md](training/README.md)).

```
dotnet build PADD-thesis.sln
dotnet test PADD-thesis.sln
```

The visualizer on Linux needs the X11 libraries `libice6` and `libsm6`.

## Running experiments

As in the thesis code, the experiments are started by editing `Main` in
`PAD_HL/PADD_WithRegressionModels/Program.cs`, which calls the methods of `SupportMethods` and `TrainingSamplesExport`.
Data produced by the experiments (sampled states, features generators, training samples, models) go to the folder
`data/` in the repository, or to the folder given by the environment variable `PADD_DATA`; the benchmark problems are
taken from `benchmarks/`, or from the folder given by `SASProblems`.

The typical pipeline:

1. sample states of the training problems and compute their goal distances;
2. train a features generator (the set of subgraphs to count) on object graphs of sampled states;
3. export the training samples (features and goal distances) to Parquet (`TrainingSamplesExport`);
4. train a model (`training/train_regression_model.py`, e.g. with `--loss msle`), which writes `model.onnx`;
5. run A* with `SimpleFFRegressionModelHeuristic` (the features generator and the ONNX model) on test problems.

## Acknowledgements

PAD was developed by Tomáš Hurt and is licensed under the GNU General Public License
v3.0.
