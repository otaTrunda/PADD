using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using GraphUtils;
using GraphUtils.GraphFeatureGeneration;
using GraphUtils.Graphs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PAD.Planner;
using PAD.Planner.Heuristics;
using PAD.Planner.Search;
using PADD_Support;
using PADD_Support.KnowledgeExtraction;
using RegressionModels;
using Utils.MachineLearning;
using SASProblem = PAD.Planner.SAS.Problem;

namespace PADD_WithRegressionModels.Tests
{
	/// <summary>
	/// Checks that <see cref="SimpleFFRegressionModelHeuristic"/> gives the same values as the original thesis implementation (features of
	/// the object graph built by <see cref="PADD_Support.Tests.ReferenceObjectGraph"/>, FF heuristic, model), and that storing the values in
	/// <see cref="StateWithFeatures"/> doesn't change the search.
	/// Uses a features generator trained here and a fixed linear model (instead of a trained network) in place of the model file.
	/// </summary>
	[TestClass]
	public class RegressionModelHeuristicTests
	{
		/// <summary>
		/// Linear model with fixed weights: 1 for the last input (the FF heuristic, if used as a feature), small weights for the other inputs,
		/// so that the subgraph features affect the value.
		/// </summary>
		class FixedLinearModel : IRegressionModel
		{
			public double[] Evaluate(double[] inputs)
			{
				double sum = inputs[inputs.Length - 1];
				for (int i = 0; i < inputs.Length - 1; i++)
					sum += ((i * 37) % 11 - 5) * 0.01 * inputs[i];
				return new[] { sum };
			}

			public void Save(string filePath) => throw new NotSupportedException();
		}

		const string fakeModelPath = "fixed-linear-model.onnx";
		static Func<string, IRegressionModel> originalLoader;
		static string tempDir;

		[ClassInitialize]
		public static void Initialize(TestContext context)
		{
			originalLoader = RegressionModelLoader.Load;
			RegressionModelLoader.Load = path => path == fakeModelPath ? new FixedLinearModel() : originalLoader(path);
			tempDir = Path.Combine(Path.GetTempPath(), "PADD_WithRegressionModels.Tests-" + Guid.NewGuid());
			Directory.CreateDirectory(tempDir);
		}

		[ClassCleanup]
		public static void Cleanup()
		{
			RegressionModelLoader.Load = originalLoader;
			Directory.Delete(tempDir, recursive: true);
		}

		static SASProblem loadProblem(string domain, string problemFile)
		{
			return new SASProblem(Path.Combine(DataPaths.BenchmarksFolder, "benchmarksSAS_ALL_withoutAxioms", domain, problemFile), false);
		}

		/// <summary>
		/// Distinct states from random walks of length 0 to 40 from the initial state, each with its predecessor and the operator
		/// (null for the initial state).
		/// </summary>
		static List<(IState state, IState predecessor, IOperator op)> sampleStates(SASProblem problem, int count, int seed)
		{
			var random = new Random(seed);
			var states = new List<(IState, IState, IOperator)>();
			var seen = new HashSet<IState>();
			for (int attempt = 0; states.Count < count && attempt < count * 20; attempt++)
			{
				IState state = problem.GetInitialState(), predecessor = null;
				IOperator op = null;
				int length = random.Next(41);
				for (int step = 0; step < length; step++)
				{
					var successors = problem.GetSuccessors(state).ToList();
					if (successors.Count == 0)
						break;
					var successor = successors[random.Next(successors.Count)];
					predecessor = state;
					op = successor.GetAppliedOperator();
					state = successor.GetSuccessorState();
				}
				if (seen.Add(state))
					states.Add((state, predecessor, op));
			}
			return states;
		}

		/// <summary>
		/// Trains a features generator (subgraphs up to the given size) on the object graphs of a few states of the problem and saves it.
		/// </summary>
		static string trainGenerator(SASProblem problem, int maxSubgraphSize)
		{
			var template = new ObjectGraphTemplate(problem);
			var graphs = sampleStates(problem, 30, seed: 1).Select(s => template.BuildGraph(s.state)).ToList();
			var generator = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();
			generator.train(graphs, maxSubgraphSize, minOccurrence: 1, onlyGraphThatContainAtLeastOneVertexLikeThis: q => true);
			string path = Path.Combine(tempDir, $"{problem.GetProblemName()}_{maxSubgraphSize}.bin");
			generator.save(path, false);
			return path;
		}

		/// <summary>
		/// The value as computed by the original implementation: features of the object graph built through a PDDL file, the FF heuristic
		/// as the last feature, then the model (with no normalizer and no target transformation, as for ONNX models).
		/// </summary>
		static double originalValue(SASProblem problem, IState state, Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> generator,
			Func<Microsoft.Msagl.Drawing.Node, int> labelingFunc, FFHeuristic ff, bool useFF)
		{
			var initialState = problem.GetInitialState();
			problem.SetInitialState(state);
			var graph = IntLabeledGraph.createFromMSAGLGraph(PADD_Support.Tests.ReferenceObjectGraph.computeObjectGraph(problem).toMSAGLGraph(), labelingFunc);
			problem.SetInitialState(initialState);

			var features = generator.getFeatures(graph).Select(f => (float)f).ToArray();
			if (useFF)
				features = features.Append((float)ff.GetValue(state)).ToArray();
			return (float)new FixedLinearModel().Evaluate(features.Select(f => (double)f).ToArray()).Single();
		}

		[TestMethod]
		[DataRow("zenotravel", "pfile1.sas", true)]
		[DataRow("zenotravel", "pfile3.sas", true)]
		[DataRow("zenotravel", "pfile3.sas", false)]
		[DataRow("blocks", "probBLOCKS-5-0.sas", true)]
		[DataRow("blocks", "probBLOCKS-6-0.sas", false)]
		public void SameValuesAsOriginal(string domain, string problemFile, bool useFF)
		{
			var problem = loadProblem(domain, problemFile);
			string generatorPath = trainGenerator(problem, 3);
			var generator = Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load(generatorPath);
			// the original heuristic took the labeling function from the object graph of the initial state
			var labelingFunc = UtilsMethods.getLabelingFunction(PADD_Support.Tests.ReferenceObjectGraph.computeObjectGraph(problem).toMSAGLGraph()).labelingFunc;
			var ff = new FFHeuristic(problem);
			var heuristic = new SimpleFFRegressionModelHeuristic(generatorPath, fakeModelPath, problem, useFF, TargetTransformationType.none);

			var states = sampleStates(problem, 100, seed: 2);
			var watchOriginal = new Stopwatch();
			var watchNew = new Stopwatch();
			foreach (var (state, predecessor, op) in states)
			{
				watchOriginal.Start();
				double expected = originalValue(problem, state, generator, labelingFunc, ff, useFF);
				watchOriginal.Stop();

				// plain state (nothing stored) and StateWithFeatures (evaluated, then taken from the state)
				watchNew.Start();
				double actualPlain = heuristic.GetValue(state, predecessor, op);
				watchNew.Stop();
				var withFeatures = new StateWithFeatures((PAD.Planner.SAS.IState)state);
				double actualFirst = heuristic.GetValue(withFeatures, predecessor, op);
				double actualSecond = heuristic.GetValue(withFeatures, predecessor, op);

				Assert.AreEqual(expected, actualPlain, $"state {state}");
				Assert.AreEqual(expected, actualFirst, $"state {state}");
				Assert.AreEqual(expected, actualSecond, $"state {state}");
				Assert.AreEqual(expected, withFeatures.HeuristicValue);
				Assert.IsNotNull(withFeatures.Features);
			}
			Console.WriteLine($"{domain}/{problemFile}, FF as feature: {useFF}: {states.Count} states equal; original {watchOriginal.Elapsed.TotalMilliseconds / states.Count:F2} ms, " +
				$"new {watchNew.Elapsed.TotalMilliseconds / states.Count:F2} ms per evaluation");
		}

		[TestMethod]
		[DataRow("zenotravel", "pfile3.sas")]
		[DataRow("blocks", "probBLOCKS-6-0.sas")]
		public void SameSearchWithStoredValues(string domain, string problemFile)
		{
			const long memoryLimit = 2000;
			string generatorPath = trainGenerator(loadProblem(domain, problemFile), 3);

			SearchResults search(bool storeInStates)
			{
				var problem = loadProblem(domain, problemFile);
				if (storeInStates)
					StateWithFeatures.SetAsInitialState(problem);
				var astar = new AStarSearch(problem, new SimpleFFRegressionModelHeuristic(generatorPath, fakeModelPath, problem, true, TargetTransformationType.none),
					null, false, TimeSpan.FromMinutes(30), memoryLimit);
				astar.Start();
				return astar.GetSearchResults();
			}

			var plain = search(false);
			var stored = search(true);
			Console.WriteLine($"plain states:       {plain.ResultStatus}, closed {plain.ClosedNodes}, open {plain.OpenNodes}, cost {plain.SolutionCost}, time {plain.SearchTime}");
			Console.WriteLine($"StateWithFeatures:  {stored.ResultStatus}, closed {stored.ClosedNodes}, open {stored.OpenNodes}, cost {stored.SolutionCost}, time {stored.SearchTime}");

			Assert.AreEqual(plain.ResultStatus, stored.ResultStatus);
			Assert.AreEqual(plain.ClosedNodes, stored.ClosedNodes);
			Assert.AreEqual(plain.OpenNodes, stored.OpenNodes);
			Assert.AreEqual(plain.MaxGValue, stored.MaxGValue);
			Assert.AreEqual(plain.SolutionCost, stored.SolutionCost);
			Assert.AreEqual(plain.SolutionPlan?.GetFullDescription(), stored.SolutionPlan?.GetFullDescription());
		}
	}
}
