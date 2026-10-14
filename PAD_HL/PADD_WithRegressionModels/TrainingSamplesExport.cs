using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GraphUtils;
using GraphUtils.GraphFeatureGeneration;
using GraphUtils.Graphs;
using PAD.Planner.Heuristics;
using PAD.Planner.SAS;
using PADD_Support;
using PADD_Support.KnowledgeExtraction;
using Parquet;
using Parquet.Schema;

namespace PADD_WithRegressionModels
{
	/// <summary>
	/// Exports training samples (features of sampled states and their goal distances) to Parquet files for the Python training
	/// script (training/train_regression_model.py). Replaces storeTrainingSamples + filterUniqueTrainigSamples of SupportMethods.
	/// </summary>
	static class TrainingSamplesExport
	{
		/// <summary>
		/// For every file of sampled states (data/[domain]/sampledStates/c_[samplesCount]/[problem].tsv, created by
		/// SupportMethods.createSamplesByHistogram), computes the subgraph features of the states (by the given features generator
		/// from data/[domain]/featuresGen) and the FF heuristic, and writes data/[domain]/samples/c_[samplesCount]/[generator]/[problem].parquet
		/// with the columns domain, problem, state, target (goal distance), f0 ... fN (subgraph features), ff.
		/// The features of each distinct state are computed only once; a state sampled several times is stored at most
		/// <paramref name="maxOccurrences"/> times (as in filterUniqueTrainigSamples). Files that already exist are skipped.
		/// </summary>
		/// <param name="domainName">Domain (folder in the data folder and in the benchmarks).</param>
		/// <param name="samplesCount">Number of samples of the sampled states (the c_[samplesCount] folder).</param>
		/// <param name="generatorFileName">Features generator file in data/[domain]/featuresGen, e.g. "generator_4.bin".</param>
		/// <param name="maxOccurrences">Maximal number of copies of a state.</param>
		/// <param name="maxStatesPerFile">Process at most this many distinct states of every file (for testing); 0 = all.</param>
		public static void exportTrainingSamples(string domainName, int samplesCount, string generatorFileName, int maxOccurrences = 10, int maxStatesPerFile = 0)
		{
			string domainDirectory = Path.Combine(DataPaths.DataFolder, domainName);
			string statesDir = Path.Combine(domainDirectory, "sampledStates", "c_" + samplesCount);
			string generatorPath = Path.Combine(domainDirectory, "featuresGen", generatorFileName);
			string outputDir = Path.Combine(domainDirectory, "samples", "c_" + samplesCount, Path.GetFileNameWithoutExtension(generatorFileName));
			Directory.CreateDirectory(outputDir);

			// single-threaded: PAD's PDDL loader (used to build the object graphs) is not thread-safe
			Func<Microsoft.Msagl.Drawing.Node, int> labelingFunc = null;
			var worker = new Worker(generatorPath);

			foreach (var statesFile in Utils.IO.Directory.EnumerateFilesBySize(statesDir))
			{
				string problemName = Path.GetFileNameWithoutExtension(statesFile);
				string outputFile = Path.Combine(outputDir, problemName + ".parquet");
				if (File.Exists(outputFile))
				{
					Console.WriteLine("skipping " + outputFile + " (already exists)");
					continue;
				}

				// distinct states with their goal distances and numbers of occurrences, in the order of the file
				var states = new List<(string id, int distance)>();
				var occurrences = new Dictionary<string, int>();
				foreach (var line in File.ReadLines(statesFile))
				{
					var parts = line.Split('\t');
					if (occurrences.TryGetValue(parts[0], out int count))
						occurrences[parts[0]] = count + 1;
					else
					{
						occurrences[parts[0]] = 1;
						states.Add((parts[0], int.Parse(parts[1])));
					}
				}
				if (maxStatesPerFile > 0 && states.Count > maxStatesPerFile)
					states = states.Take(maxStatesPerFile).ToList();

				// the labeling function depends only on the domain (predicate and type symbols)
				labelingFunc ??= UtilsMethods.getLabelingFunction(worker.computeGraph(states[0].id)).labelingFunc;

				Console.WriteLine($"{DateTime.Now}: {problemName}: computing features of {states.Count} states");
				var watch = System.Diagnostics.Stopwatch.StartNew();
				var features = new double[states.Count][];
				var ff = new double[states.Count];
				for (int i = 0; i < states.Count; i++)
				{
					(features[i], ff[i]) = worker.computeFeatures(states[i].id, labelingFunc);
					if ((i + 1) % 1000 == 0)
						Console.WriteLine($"\t{i + 1} / {states.Count} states, {watch.Elapsed.TotalSeconds / (i + 1) * 1000:F1} ms per state");
				}

				var rows = Enumerable.Range(0, states.Count).SelectMany(i => Enumerable.Repeat(i, Math.Min(occurrences[states[i].id], maxOccurrences))).ToList();
				writeParquet(outputFile, domainName, problemName, rows.Select(i => states[i].id).ToArray(), rows.Select(i => states[i].distance).ToArray(),
					rows.Select(i => features[i]).ToArray(), rows.Select(i => (float)ff[i]).ToArray());
				Console.WriteLine($"{DateTime.Now}: {problemName}: {rows.Count} samples written to {outputFile} ({watch.Elapsed.TotalSeconds:F0} s)");
			}
		}

		static void writeParquet(string file, string domainName, string problemName, string[] stateIDs, int[] targets, double[][] features, float[] ff)
		{
			int featuresCount = features.Length > 0 ? features[0].Length : 0;
			var domainField = new DataField<string>("domain");
			var problemField = new DataField<string>("problem");
			var stateField = new DataField<string>("state");
			var targetField = new DataField<int>("target");
			var featureFields = Enumerable.Range(0, featuresCount).Select(j => new DataField<float>("f" + j)).ToList();
			var ffField = new DataField<float>("ff");
			var schema = new ParquetSchema(new Field[] { domainField, problemField, stateField, targetField }.Concat(featureFields).Append(ffField).ToArray());

			// written to a temporary file first, so that an interrupted export does not leave an incomplete file
			string tempFile = file + ".tmp";
			using (var stream = File.Create(tempFile))
			{
				Task.Run(async () =>
				{
					await using var writer = await ParquetWriter.CreateAsync(schema, stream, new ParquetOptions { CompressionMethod = CompressionMethod.Zstd });
					using var rowGroup = writer.CreateRowGroup();
					await rowGroup.WriteAsync(domainField, Enumerable.Repeat(domainName, stateIDs.Length).ToArray(), null);
					await rowGroup.WriteAsync(problemField, Enumerable.Repeat(problemName, stateIDs.Length).ToArray(), null);
					await rowGroup.WriteAsync(stateField, stateIDs, null);
					await rowGroup.WriteAsync<int>(targetField, targets, null, null, default);
					for (int j = 0; j < featuresCount; j++)
						await rowGroup.WriteAsync<float>(featureFields[j], features.Select(f => (float)f[j]).ToArray(), null, null, default);
					await rowGroup.WriteAsync<float>(ffField, ff, null, null, default);
				}).GetAwaiter().GetResult();
			}
			File.Move(tempFile, file, overwrite: true);
		}

		/// <summary>
		/// The features generator and the loaded problems (with FF heuristics).
		/// </summary>
		class Worker
		{
			readonly Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> generator;
			readonly Dictionary<string, (Problem problem, FFHeuristic ff)> problems = new Dictionary<string, (Problem, FFHeuristic)>();

			public Worker(string generatorPath)
			{
				generator = Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load(generatorPath);
			}

			/// <summary>
			/// Reconstructs the state from its ID ([domain]_[problem file]_[state values], as Helper.ReconstructState) and sets it as the
			/// initial state of the problem.
			/// </summary>
			(Problem problem, FFHeuristic ff, IState state) setState(string stateID)
			{
				string[] parts = stateID.Split('_');
				string problemKey = parts[0] + "_" + parts[1];
				if (!problems.TryGetValue(problemKey, out var p))
				{
					var problem = new Problem(Path.Combine(DataPaths.BenchmarksFolder, "benchmarksSAS_ALL_withoutAxioms", parts[0], parts[1]), false);
					p = (problem, new FFHeuristic(problem));
					problems.Add(problemKey, p);
				}
				var state = State.Parse(parts[2]);
				p.problem.SetInitialState(state);
				return (p.problem, p.ff, state);
			}

			public Microsoft.Msagl.Drawing.Graph computeGraph(string stateID)
			{
				return KnowledgeExtractionGraphs.computeObjectGraph(setState(stateID).problem).toMSAGLGraph();
			}

			public (double[] features, double ff) computeFeatures(string stateID, Func<Microsoft.Msagl.Drawing.Node, int> labelingFunc)
			{
				var (problem, ff, state) = setState(stateID);
				var graph = IntLabeledGraph.createFromMSAGLGraph(KnowledgeExtractionGraphs.computeObjectGraph(problem).toMSAGLGraph(), labelingFunc);
				return (generator.getFeatures(graph), ff.GetValue(state));
			}
		}
	}
}
