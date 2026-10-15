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
using PAD.Planner.Search;
using PADD_Support;
using PADD_Support.KnowledgeExtraction;
using RegressionModels;
using Utils.MachineLearning;
using SASProblem = PAD.Planner.SAS.Problem;

namespace PADD_WithRegressionModels.Tests
{
	/// <summary>
	/// Checks that <see cref="CachedFFRegressionModelHeuristic"/> gives the same values and the same searches as <see cref="SimpleFFRegressionModelHeuristic"/>.
	/// Uses a features generator trained here and a fixed linear model (instead of a trained network) in place of the model file.
	/// </summary>
	[TestClass]
	public class CachedHeuristicTests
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
			var original = new SimpleFFRegressionModelHeuristic(generatorPath, fakeModelPath, problem, useFF, TargetTransformationType.none);
			var cached = new CachedFFRegressionModelHeuristic(generatorPath, fakeModelPath, problem, useFF, TargetTransformationType.none);

			var states = sampleStates(problem, 100, seed: 2);
			var watchOriginal = new Stopwatch();
			var watchCached = new Stopwatch();
			foreach (var (state, predecessor, op) in states)
			{
				watchOriginal.Start();
				double expected = original.GetValue(state, predecessor, op);
				watchOriginal.Stop();

				// plain state (nothing stored) and StateWithFeatures (evaluated, then taken from the state)
				watchCached.Start();
				double actualPlain = cached.GetValue(state, predecessor, op);
				watchCached.Stop();
				var withFeatures = new StateWithFeatures((PAD.Planner.SAS.IState)state);
				double actualFirst = cached.GetValue(withFeatures, predecessor, op);
				double actualSecond = cached.GetValue(withFeatures, predecessor, op);

				Assert.AreEqual(expected, actualPlain, $"state {state}");
				Assert.AreEqual(expected, actualFirst, $"state {state}");
				Assert.AreEqual(expected, actualSecond, $"state {state}");
				Assert.AreEqual(expected, withFeatures.HeuristicValue);
				Assert.IsNotNull(withFeatures.Features);
			}
			Console.WriteLine($"{domain}/{problemFile}, FF as feature: {useFF}: {states.Count} states equal; original {watchOriginal.Elapsed.TotalMilliseconds / states.Count:F2} ms, " +
				$"cached {watchCached.Elapsed.TotalMilliseconds / states.Count:F2} ms per evaluation");
		}

		[TestMethod]
		[DataRow("zenotravel", "pfile3.sas")]
		[DataRow("blocks", "probBLOCKS-6-0.sas")]
		public void SameSearchAsOriginal(string domain, string problemFile)
		{
			const long memoryLimit = 2000;
			string generatorPath = trainGenerator(loadProblem(domain, problemFile), 3);

			var problemOriginal = loadProblem(domain, problemFile);
			var searchOriginal = new AStarSearch(problemOriginal, new SimpleFFRegressionModelHeuristic(generatorPath, fakeModelPath, problemOriginal, true, TargetTransformationType.none),
				null, false, TimeSpan.FromMinutes(30), memoryLimit);
			searchOriginal.Start();
			var resultsOriginal = searchOriginal.GetSearchResults();

			var problemCached = loadProblem(domain, problemFile);
			StateWithFeatures.SetAsInitialState(problemCached);
			var searchCached = new AStarSearch(problemCached, new CachedFFRegressionModelHeuristic(generatorPath, fakeModelPath, problemCached, true, TargetTransformationType.none),
				null, false, TimeSpan.FromMinutes(30), memoryLimit);
			searchCached.Start();
			var resultsCached = searchCached.GetSearchResults();

			Console.WriteLine($"original: {resultsOriginal.ResultStatus}, closed {resultsOriginal.ClosedNodes}, open {resultsOriginal.OpenNodes}, cost {resultsOriginal.SolutionCost}, time {resultsOriginal.SearchTime}");
			Console.WriteLine($"cached:   {resultsCached.ResultStatus}, closed {resultsCached.ClosedNodes}, open {resultsCached.OpenNodes}, cost {resultsCached.SolutionCost}, time {resultsCached.SearchTime}");

			Assert.AreEqual(resultsOriginal.ResultStatus, resultsCached.ResultStatus);
			Assert.AreEqual(resultsOriginal.ClosedNodes, resultsCached.ClosedNodes);
			Assert.AreEqual(resultsOriginal.OpenNodes, resultsCached.OpenNodes);
			Assert.AreEqual(resultsOriginal.MaxGValue, resultsCached.MaxGValue);
			Assert.AreEqual(resultsOriginal.SolutionCost, resultsCached.SolutionCost);
			Assert.AreEqual(resultsOriginal.SolutionPlan?.GetFullDescription(), resultsCached.SolutionPlan?.GetFullDescription());
		}
	}
}
