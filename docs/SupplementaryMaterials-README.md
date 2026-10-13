# Supplementary materials

## Domain files
Contains input files of the planning problems used in experiments. There are both PDDL and SAS versions. PDDL files were downloaded from [http://api.planning.domains/json/classical/problems/17](http://api.planning.domains/json/classical/problems/17 "http://api.planning.domains/json/classical/problems/17") (zenotravel) and [http://api.planning.domains/json/classical/problems/112](http://api.planning.domains/json/classical/problems/112 "http://api.planning.domains/json/classical/problems/112") (blocks). SAS variants were obtained using the translator available at [https://github.com/aibasel/downward/tree/main/src/translate](https://github.com/aibasel/downward/tree/main/src/translate "https://github.com/aibasel/downward/tree/main/src/translate").

## Training data
All data samples we've collected. Folder *states for training* contains samples for individual problems. The structure is following: each row represents a state, columns:
- collumn 1: full ID of the state
- collumn 2: real goal distance of the state
- collumn 3: value of *FastForward* heuristic on that state
- collumns 4-5 are redundant and used just to check consistency of our methods

Full ID of a state consists of *domain name* _ *file name* _ *array of SAS state values*. It uniquely identifies the state and the state can be reconstructed out of it.

The *graphs.xlsx* contains statistical properties of the data, tables and graphs.

## Heuristic accuracy
Accuracy of *FastForward* heuristic on the collected states. There is the raw data as well as various statistics and graphs.

## Heuristic adjustments results

Search results for *FastForward* heuristic, *GoalCount* heuristic and their adjusted versions on both domains. Folder *results_30mins_1M* contains runs with time limit of 30 minutes and memory limit of 1 million expanded nodes. In folder *results_30mins_5M* there are runs with 5 million memory limit. Only results from *results_30mins_5M* are presented in the thesis.

## Experiments results

Contains raw data of results of search runs. *FastForward* heuristic and the 12 variants of learned heuristics. There are aggregated results, tables and graphs.

## source

Sources of our planner and our HL framework.
