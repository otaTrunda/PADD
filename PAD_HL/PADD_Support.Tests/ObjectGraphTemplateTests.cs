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
using PADD_Support;
using PADD_Support.KnowledgeExtraction;
using SASProblem = PAD.Planner.SAS.Problem;

namespace PADD_Support.Tests
{
	/// <summary>
	/// Checks that <see cref="ObjectGraphTemplate"/> builds the same object graphs (and so the same features) as the original thesis code
	/// (<see cref="ReferenceObjectGraph.computeObjectGraph"/>), on states sampled by random walks.
	/// </summary>
	[TestClass]
	public class ObjectGraphTemplateTests
	{
		const int statesPerProblem = 100;
		const int trainingStatesPerProblem = 30;

		static SASProblem loadProblem(string domain, string problemFile)
		{
			return new SASProblem(Path.Combine(DataPaths.BenchmarksFolder, "benchmarksSAS_ALL_withoutAxioms", domain, problemFile), false);
		}

		/// <summary>
		/// Distinct states from random walks of length 0 to 40 from the initial state (fixed seed).
		/// </summary>
		static List<IState> sampleStates(SASProblem problem, int count, int seed)
		{
			var random = new Random(seed);
			var states = new List<IState>();
			var seen = new HashSet<IState>();
			for (int attempt = 0; states.Count < count && attempt < count * 20; attempt++)
			{
				IState state = problem.GetInitialState();
				int length = random.Next(41);
				for (int step = 0; step < length; step++)
				{
					var successors = problem.GetSuccessors(state).ToList();
					if (successors.Count == 0)
						break;
					state = successors[random.Next(successors.Count)].GetSuccessorState();
				}
				if (seen.Add(state))
					states.Add(state);
			}
			return states;
		}

		/// <summary>
		/// The original way: the state is written to a temporary PDDL file, parsed, converted to an MSAGL graph and then to IntLabeledGraph.
		/// </summary>
		static IntLabeledGraph originalGraph(SASProblem problem, IState state, Func<Microsoft.Msagl.Drawing.Node, int> labelingFunc)
		{
			var initialState = problem.GetInitialState();
			problem.SetInitialState(state);
			try
			{
				return IntLabeledGraph.createFromMSAGLGraph(ReferenceObjectGraph.computeObjectGraph(problem).toMSAGLGraph(), labelingFunc);
			}
			finally
			{
				problem.SetInitialState(initialState);
			}
		}

		/// <summary>
		/// Multiset of vertex descriptions (label, sorted labels of the out-neighbors and of the in-neighbors, with multiplicities of
		/// parallel edges), sorted. Equal for isomorphic graphs.
		/// </summary>
		static List<string> structureSignature(IntLabeledGraph graph)
		{
			var outLabels = graph.Vertices.ToDictionary(v => v.ID, v => new List<int>());
			var inLabels = graph.Vertices.ToDictionary(v => v.ID, v => new List<int>());
			foreach (var e in graph.Edges)
			{
				outLabels[e.Source.ID].Add(e.Target.label);
				inLabels[e.Target.ID].Add(e.Source.label);
			}
			return graph.Vertices.Select(v => v.label + ":" + string.Join(",", outLabels[v.ID].OrderBy(l => l)) + "|" + string.Join(",", inLabels[v.ID].OrderBy(l => l)))
				.OrderBy(s => s, StringComparer.Ordinal).ToList();
		}

		[TestMethod]
		[DataRow("zenotravel", "pfile1.sas")]
		[DataRow("zenotravel", "pfile2.sas")]
		[DataRow("zenotravel", "pfile3.sas")]
		[DataRow("zenotravel", "pfile4.sas")]
		[DataRow("zenotravel", "pfile5.sas")]
		[DataRow("blocks", "probBLOCKS-4-0.sas")]
		[DataRow("blocks", "probBLOCKS-5-0.sas")]
		[DataRow("blocks", "probBLOCKS-6-0.sas")]
		[DataRow("blocks", "probBLOCKS-7-0.sas")]
		[DataRow("blocks", "probBLOCKS-8-0.sas")]
		public void SameGraphsAndFeaturesAsOriginal(string domain, string problemFile)
		{
			var problem = loadProblem(domain, problemFile);
			var states = sampleStates(problem, statesPerProblem, seed: 12345);

			var labelingFunc = UtilsMethods.getLabelingFunction(ReferenceObjectGraph.computeObjectGraph(problem).toMSAGLGraph()).labelingFunc;
			var template = new ObjectGraphTemplate(problem);

			var watchOriginal = new Stopwatch();
			var watchTemplate = new Stopwatch();
			var originalGraphs = new List<IntLabeledGraph>();
			var templateGraphs = new List<IntLabeledGraph>();
			foreach (var state in states)
			{
				watchOriginal.Start();
				originalGraphs.Add(originalGraph(problem, state, labelingFunc));
				watchOriginal.Stop();
				watchTemplate.Start();
				templateGraphs.Add(template.BuildGraph(state));
				watchTemplate.Stop();
			}
			Console.WriteLine($"{domain}/{problemFile}: {states.Count} states, graph of {originalGraphs[0].VertexCount} vertices, " +
				$"original {watchOriginal.Elapsed.TotalMilliseconds / states.Count:F2} ms per graph, template {watchTemplate.Elapsed.TotalMilliseconds / states.Count:F3} ms per graph");

			for (int i = 0; i < states.Count; i++)
			{
				Assert.AreEqual(originalGraphs[i].VertexCount, templateGraphs[i].VertexCount, $"vertex count, state {states[i]}");
				Assert.AreEqual(originalGraphs[i].Edges.Count(), templateGraphs[i].Edges.Count(), $"edge count, state {states[i]}");
				CollectionAssert.AreEqual(structureSignature(originalGraphs[i]), structureSignature(templateGraphs[i]), $"structure, state {states[i]}");
			}

			// features by generators trained on the original graphs of some of the states (as the thesis generators were)
			foreach (int maxSubgraphSize in new[] { 3, 4 })
			{
				var generator = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();
				generator.train(originalGraphs.Take(trainingStatesPerProblem), maxSubgraphSize, minOccurrence: 1, onlyGraphThatContainAtLeastOneVertexLikeThis: q => true);
				for (int i = 0; i < states.Count; i++)
				{
					var expected = generator.getFeatures(originalGraphs[i]);
					var actual = generator.getFeatures(templateGraphs[i]);
					CollectionAssert.AreEqual(expected, actual, $"features (subgraphs up to {maxSubgraphSize}), state {states[i]}");
				}
				Console.WriteLine($"\tsubgraphs up to {maxSubgraphSize}: {generator.vectorSize()} features, all equal");
			}
		}

		/// <summary>
		/// Graph structure only (no features), on a few states of every benchmark problem, including the large ones.
		/// </summary>
		[TestMethod]
		[DataRow("zenotravel")]
		[DataRow("blocks")]
		public void SameGraphsAsOriginalOnAllProblems(string domain)
		{
			foreach (var file in Directory.EnumerateFiles(Path.Combine(DataPaths.BenchmarksFolder, "benchmarksSAS_ALL_withoutAxioms", domain), "*.sas").OrderBy(f => f))
			{
				var problem = loadProblem(domain, Path.GetFileName(file));
				var labelingFunc = UtilsMethods.getLabelingFunction(ReferenceObjectGraph.computeObjectGraph(problem).toMSAGLGraph()).labelingFunc;
				var template = new ObjectGraphTemplate(problem);
				var states = sampleStates(problem, 10, seed: 777);
				foreach (var state in states)
				{
					var original = originalGraph(problem, state, labelingFunc);
					var fromTemplate = template.BuildGraph(state);
					Assert.AreEqual(original.Edges.Count(), fromTemplate.Edges.Count(), $"edge count, {file}, state {state}");
					CollectionAssert.AreEqual(structureSignature(original), structureSignature(fromTemplate), $"structure, {file}, state {state}");
				}
				Console.WriteLine($"{Path.GetFileName(file)}: {states.Count} states, graph of {template.BuildGraph(states[0]).VertexCount} vertices, equal");
			}
		}

		/// <summary>
		/// Nodes (ID, label, color, shape) and edges (source, target, label, color) of an MSAGL graph, sorted.
		/// </summary>
		static (List<string> nodes, List<string> edges) msaglSignature(Microsoft.Msagl.Drawing.Graph graph)
		{
			var nodes = graph.Nodes.Select(n => $"{n.Id}|{n.LabelText}|{n.Attr.FillColor}|{n.Attr.Shape}").OrderBy(x => x, StringComparer.Ordinal).ToList();
			var edges = graph.Edges.Select(e => $"{e.Source}|{e.Target}|{e.LabelText}|{e.Attr.Color}").OrderBy(x => x, StringComparer.Ordinal).ToList();
			return (nodes, edges);
		}

		[TestMethod]
		[DataRow("zenotravel", "pfile3.sas")]
		[DataRow("blocks", "probBLOCKS-6-0.sas")]
		public void SameMSAGLGraphsAsOriginal(string domain, string problemFile)
		{
			var problem = loadProblem(domain, problemFile);
			var template = new ObjectGraphTemplate(problem);
			foreach (var state in sampleStates(problem, 20, seed: 99))
			{
				var initialState = problem.GetInitialState();
				problem.SetInitialState(state);
				var expected = msaglSignature(ReferenceObjectGraph.computeObjectGraph(problem).toMSAGLGraph());
				problem.SetInitialState(initialState);
				var actual = msaglSignature(template.BuildMSAGLGraph(state));
				CollectionAssert.AreEqual(expected.nodes, actual.nodes, $"nodes, state {state}");
				CollectionAssert.AreEqual(expected.edges, actual.edges, $"edges, state {state}");
			}
		}

		[TestMethod]
		public void StateWithFeaturesClonesAndEquality()
		{
			var problem = loadProblem("zenotravel", "pfile1.sas");
			var initial = new StateWithFeatures((PAD.Planner.SAS.IState)problem.GetInitialState());
			initial.Features = new float[] { 1, 2, 3 };
			initial.HeuristicValue = 7;

			// successors are created by cloning, so they are StateWithFeatures without the data of the predecessor
			var successor = problem.GetSuccessors(initial).First().GetSuccessorState();
			Assert.IsInstanceOfType<StateWithFeatures>(successor);
			Assert.IsNull(((StateWithFeatures)successor).Features);
			Assert.IsTrue(double.IsNaN(((StateWithFeatures)successor).HeuristicValue));

			// equality and hash code are the same as for a plain state with the same values
			var plain = problem.GetInitialState();
			Assert.IsTrue(initial.Equals(plain));
			Assert.IsTrue(plain.Equals(initial));
			Assert.AreEqual(plain.GetHashCode(), initial.GetHashCode());
		}
	}
}
