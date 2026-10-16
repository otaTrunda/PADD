using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using GraphUtils.GraphFeatureGeneration;
using GraphUtils.Graphs;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PAD.Planner;
using PADD_Support.KnowledgeExtraction;
using SASProblem = PAD.Planner.SAS.Problem;

namespace PADD_Support.Tests
{
	/// <summary>
	/// A features generator saved to JSON and loaded gives the same features (same subgraphs in the same order) as the original.
	/// </summary>
	[TestClass]
	public class FeaturesGeneratorSerializationTests
	{
		static List<IState> randomWalkStates(SASProblem problem, int count, int seed)
		{
			var random = new Random(seed);
			var states = new List<IState>();
			for (int i = 0; i < count; i++)
			{
				IState state = problem.GetInitialState();
				int length = random.Next(41);
				for (int step = 0; step < length; step++)
				{
					var successors = problem.GetSuccessors(state).ToList();
					state = successors[random.Next(successors.Count)].GetSuccessorState();
				}
				states.Add(state);
			}
			return states;
		}

		[TestMethod]
		[DataRow("zenotravel", "pfile10.sas", 3)]
		[DataRow("zenotravel", "pfile10.sas", 4)]
		[DataRow("blocks", "probBLOCKS-12-0.sas", 4)]
		public void SameFeaturesAfterSaveAndLoad(string domain, string problemFile, int maxSubgraphSize)
		{
			var problem = new SASProblem(Path.Combine(DataPaths.BenchmarksFolder, "benchmarksSAS_ALL_withoutAxioms", domain, problemFile), false);
			var template = new ObjectGraphTemplate(problem);
			var states = randomWalkStates(problem, 100, seed: 3);
			var graphs = states.Select(s => template.BuildGraph(s)).ToList();

			var generator = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();
			generator.train(graphs.Take(30), maxSubgraphSize, minOccurrence: 1, onlyGraphThatContainAtLeastOneVertexLikeThis: q => true);

			string file = Path.GetTempFileName();
			try
			{
				var watch = Stopwatch.StartNew();
				generator.save(file);
				var saveTime = watch.Elapsed;
				watch.Restart();
				var loaded = Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load(file);
				var loadTime = watch.Elapsed;
				Console.WriteLine($"{domain}/{problemFile}, subgraphs up to {maxSubgraphSize}: {generator.vectorSize()} features, file {new FileInfo(file).Length / 1024.0:F1} KB, " +
					$"save {saveTime.TotalMilliseconds:F1} ms, load {loadTime.TotalMilliseconds:F1} ms");

				Assert.AreEqual(generator.vectorSize(), loaded.vectorSize());
				foreach (var graph in graphs)
					CollectionAssert.AreEqual(generator.getFeatures(graph), loaded.getFeatures(graph));
			}
			finally
			{
				File.Delete(file);
			}
		}
	}
}
