# Porting notes

Decisions and findings from porting the thesis code to .NET 10 / Linux that are not obvious from the code.

## Library choices

Rule: a library is replaced only if the replacement performs better; old .NET Framework libraries that still run on
.NET 10 (via .NET Framework compatibility, warning NU1701) are kept.

### GAF (genetic algorithms) — kept

`ZenotravelGASolver` (GAF 2.3.1) is the default Zenotravel solver. `ZenotravelGeneticSharpSolver` implements the same
algorithm with GeneticSharp 3.1.4 and is kept as an alternative (commented out in `ZenotravelSolver`).

Thesis zenotravel problems, 10 runs each, population 100, 20 generations without improvement (plan length, lower is better):

| Problem | GAF mean (min–max) | GeneticSharp mean (min–max) | s/run GAF / GeneticSharp |
|---|---|---|---|
| pfile3 | 6.0 (6–6) | 6.0 (6–6) | 0.08 / 0.03 |
| pfile8 | 11.0 (11–11) | 11.0 (11–11) | 0.04 / 0.03 |
| pfile12 | 21.0 (21–21) | 21.7 (21–22) | 0.10 / 0.04 |
| pfile14 | 30.0 (30–30) | 30.0 (30–30) | 0.07 / 0.04 |
| pfile16 | 42.6 (42–43) | 42.5 (42–44) | 0.12 / 0.07 |
| pfile17 | 63.7 (61–69) | 62.6 (61–65) | 0.17 / 0.11 |
| pfile18 | 65.0 (63–69) | 66.5 (63–70) | 0.19 / 0.11 |
| pfile19 | 77.2 (73–82) | 77.4 (73–81) | 0.22 / 0.15 |
| pfile20 | 86.7 (84–88) | 87.7 (82–94) | 0.24 / 0.17 |

GeneticSharp is faster but slightly worse on some problems; it may need tuning.

### QuickGraph (graph data structure in GraphUtils) — kept

QuikGraph 2.5.0 is a drop-in replacement: only the namespace (`QuickGraph` -> `QuikGraph`) and the package reference
change. Benchmark of the feature pipeline (450 object graphs of random-walk states from zenotravel pfile5/8/12):

| Step | QuickGraph 3.6 | QuikGraph 2.5 |
|---|---|---|
| Convert MSAGL graph to IntLabeledGraph | 55 ms | 55 ms |
| Subgraph size 2: train / extract | 659 / 571 ms | 661 / 573 ms |
| Subgraph size 3: train / extract | 2804 / 2458 ms | 2962 / 2378 ms |
| Subgraph size 4: train / extract | 15508 / 14341 ms | 16756 / 15369 ms |

The features are identical up to the order of the feature columns. That order (the order of the selected subgraphs)
differs between runs even with QuickGraph alone, so it is not a property of the library; a saved generator keeps its order.

### BrightWire — removed

All "neural network" names were renamed to "regression model" names (the models need not be networks), e.g.
`PADD_WithNeuralNets` -> `PADD_WithRegressionModels`, `SimpleFFNetHeuristic` -> `SimpleFFRegressionModelHeuristic`,
`HeuristicType.net` -> `HeuristicType.regressionModel`. File names of data/results in string literals were kept, except
their extensions: features generators are `.json`, models `.onnx`, stored MSAGL graphs `.msagl` (XML).

Replaced by the `RegressionModels` abstraction (`IRegressionModel`, `IRegressionModelTrainer`; models are loaded by
`RegressionModelLoader.Load`). The original `NeuralNetTrainer.Network` (a network with a normalizer of its inputs and
outputs, and a transformation of the target) has no counterpart: all of that is part of the ONNX model. The code that used BrightWire directly (`BrightWireRegressionModel`) is removed; the file-based heuristic of the early experiments (`FileBasedHeuristic`, a lookup table `FileBasedModel` read from `histograms/dataToLearn_Mean.tsv` or `_Median.tsv`) no longer depends on it.

Inference uses ONNX models (`RegressionModels.Onnx.OnnxModel`, ONNX Runtime): any regression model exported to ONNX can be
used (PyTorch networks, scikit-learn models via skl2onnx, LightGBM/XGBoost via onnxmltools). Training is done in
Python: `training/train_regression_model.py` (PyTorch) trains on Parquet samples and exports the model (see
`training/README.md`) on the samples exported by `TrainingSamplesExport` (features of the training states, Parquet). Conventions for the exported models:

- a single input of shape [batch, features] (float or double), the first output of shape [batch, outputs] or [batch];
- normalization of inputs/outputs and any transformation of the target are part of the model (e.g. a scikit-learn
  Pipeline with a scaler); the model's output is used as the heuristic value.

### BinaryFormatter — removed

.NET 9+ removed BinaryFormatter; the code used it for its files. Now:

- features generators: one JSON file (`Subgraphs_FeaturesGenerator.save`/`load`: the maximal subgraph size and the
  selected subgraphs in the order of the features, each as vertex labels, edges as index pairs, and count);
  saving and loading take about 1 ms (files of a few KB);
- samples collected by the heuristic during search (`newSamples`): TSV (state, target, output, features);
- removed as unused: `TSPInput` file save/load, `LinearTransformation` file store/load, the generators
  `FuzzySubgraphs_FeaturesGenerator` and `SubgraphsSignatures_FeaturesGenerator` with `FuzzyGraphDB`, and the old
  network files with their normalizers (`.meta`); models are ONNX files.

Files written by the original code in these formats can't be read.

## PAD

The thesis code (PAD_HL) was written against a modified version of PAD ("PAD-hurthys") that is not available; the PAD in
the supplementary materials is a later, cleaned-up release. The missing API was reconstructed in PAD (see the commit
"Port to .NET 10 ..."): GetDescription, ISearchHeap, ...ID names, heuristic evaluation with predecessor and operator,
SetNextCallHint, enumerable solution plans.

PDDL names are case-insensitive (as PDDL defines them): the original PAD failed (assertion) on files whose names differ in
case from the declarations, e.g. the thesis blocksworld problems (`(CLEAR C)` with the domain declaring `clear`). The ID
mapping (`EntityIdManager`) now compares names case-insensitively; the names keep the case of their first registration
(the declaration), so plans and loaded data keep their original case. An unknown name now throws `KeyNotFoundException`
naming the entity instead of a debug assertion (which terminated the process).

The blocksworld problems probBLOCKS-21-0 ... 29-0 (except 25 and 28) declared their objects `- block` although the domain
has no types (`:requirements :strips`), which PAD rejects; `- block` was removed from these files in `benchmarks/`. They
have no SAS files, so the thesis code does not use them.

## Data

### Training data and SAS files

The states in the supplementary training data (`Training data/<domain>/states for training/*.tsv`) are arrays of SAS
variable values, so they are only meaningful with the SAS files they were generated from.

- zenotravel: the SAS files of the supplementary materials did not match (different variable order; pfile2, 4, 7, 13, 14,
  15 also lack one variable, e.g. the location of person2 in pfile2, which a newer translator removes). The matching files
  were found in `D:\Projects\PADD\benchmarks\benchmarksSAS_ALL - medium\zenotravel` (same problems, older translator
  run) and replaced the zenotravel SAS files in `benchmarks/` (converted to LF).
- blocks: the supplied SAS files match (the `probBLOCKS-10-0.sas` of the "medium" folder does not). The SAS files of the
  training problems that were missing (16-1, 21-0 ... 24-0, 26-0, 27-0, 29-0) and the PDDL file of 16-1 were taken from the
  thesis-time folder `I:\Zalohy\Studium\disertacka\results\newResults\blocks\problemy\blocks_Original`, whose other files
  are identical to the ones here; all states of the training data are valid for them (number of variables, ranges of
  values, mutex groups, goal exactly at distance 0). The zenotravel SAS files are identical to that folder's as well.

Checks (all zenotravel and blocks training files): state length = number of variables, all values in range, states with
value 0 satisfy the goal. Column 2 ("real goal distance") was compared with the exact goal distance (breadth-first search
over the SAS state space) on zenotravel pfile1-3 and blocks 4-0 ... 6-0: all states are valid, but the value is not always
the exact distance (e.g. blocks 6-0: 90 % exact, otherwise larger in the examples checked; zenotravel pfile3: 75 % exact,
otherwise larger in the examples checked). The problems' initial states are not in the data.

### Plans and problem info

The `plans/` and `pddl/_problemInfo/` folders read by some code (`DBCreator.getPlanLength`, `solveDomain`) are not in the
supplementary materials; they were taken from the same thesis-time folders (`...\problemy\blocks_Original`,
`...\zeno\problemy\zenotravel`) for all problems here except blocks 16-0, which has none.

### Performance note

The original code built the object graph of a state (`KnowledgeExtractionGraphs.computeObjectGraph`) by writing the
state as a temporary PDDL file and parsing it, about 70 ms per state, for every heuristic evaluation (twice: also for the
predecessor, whose features were not used). The thesis (section 4.5.1) says the graph data was stored with each state in
the open list; that code is not in the supplementary materials.

It is replaced by `ObjectGraphTemplate` (PADD_Support/KnowledgeExtraction): the part of the graph that is the same for
all states is built once per problem (by the original `PredicateConstantGraph` code), and only the facts of the SAS
variables are added per state (about 0.02 ms). `SimpleFFRegressionModelHeuristic` stores the features and the value in
the states when they are `StateWithFeatures` (a derived SAS state; successors are created by `Clone`, so a search started
from one generates only those): call `StateWithFeatures.SetAsInitialState(problem)` before creating the search (both
`runPlanner` methods do). Counting the subgraphs is now nearly the whole cost of an evaluation.

The graphs, features, heuristic values and searches are the same as with the original code: PADD_Support.Tests and
PADD_WithRegressionModels.Tests compare them with a copy of the original code (`ReferenceObjectGraph`, in the tests only).
One difference: when collecting samples (`storeStates`), a state evaluated again (A* found a cheaper path to it) is not
stored as a sample a second time.
