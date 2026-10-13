using GraphUtils.Graphs;
using GraphUtils.Graphs.GraphOperations;
using System;
using System.Collections.Generic;
using System.Linq;
using Utils.Serialization;
using Utils.ExtensionMethods;
using System.Threading.Tasks;
using System.Runtime.Serialization;

namespace GraphUtils.GraphFeatureGeneration
{
	/// <summary>
	/// Computes occurences of subgraphs to assign features to graph.
	/// </summary>
	[Serializable]
	[KnownType(typeof(Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>))]
	public class Subgraphs_FeaturesGenerator<G, N, T> : GraphsFeaturesGenerator<G, N, T> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
		GraphDB<G, N, T, AdditionalCountHolder> selectedSubgraphs;
		GraphDB<G, N, T, ReferencesHolder<G, N, T>> selectedSubgraphsWithReferences;
		bool isTrained = false;
		int maxSubgraphSize;

		public override int vectorSize()
		{
			return selectedSubgraphs.keysCount;
		}

		public override void train(IEnumerable<G> graphs, int maxSubgraphSize)
		{
			train(graphs, maxSubgraphSize, minOccurrence: 2, onlyGraphThatContainAtLeastOneVertexLikeThis: q => true);
		}

		/// <summary>
		/// Same as train but will only select such subgraphs that contain at least one vertex which satisfies the condition given by <paramref name="onlyGraphThatContainAtLeastOneVertexLikeThis"/>
		/// </summary>
		/// <param name="graphs"></param>
		/// <param name="maxSubgraphSize"></param>
		/// <param name="onlyGraphThatContainAtLeastOneVertexLikeThis"></param>
		public void train(IEnumerable<G> graphs, int maxSubgraphSize, int minOccurrence, Func<N, bool> onlyGraphThatContainAtLeastOneVertexLikeThis)
		{
			Console.WriteLine("training graphFeatureGenerator started at " + DateTime.Now.ToString());
			this.selectedSubgraphs = determineSubgraphs(graphs, maxSubgraphSize, onlyGraphThatContainAtLeastOneVertexLikeThis, minimumNumberOfOccurrences: minOccurrence);
			
			this.selectedSubgraphsWithReferences = GraphDB<G, N, T, ReferencesHolder<G, N, T>>.createFromItems(selectedSubgraphs.getAllItems()
				.Select(q => (q.graph, new ReferencesHolder<G, N, T>(q.graph), q.count)));
			isTrained = true;
			this.maxSubgraphSize = maxSubgraphSize;
			Console.WriteLine("training ended at " + DateTime.Now.ToString());
		}

		public Subgraphs_FeaturesGenerator()
		{
		}

		public static Subgraphs_FeaturesGenerator<G, N, T> CreateFromSubgraphs(IEnumerable<G> subgraphs, int maxSubgraphsSize)
		{
			Subgraphs_FeaturesGenerator<G, N, T> res = new Subgraphs_FeaturesGenerator<G, N, T>();
			res.selectedSubgraphs = GraphDB<G, N, T, AdditionalCountHolder>.createFromItems(subgraphs.Select(q => (q, new AdditionalCountHolder(), 1)));

			res.selectedSubgraphsWithReferences = GraphDB<G, N, T, ReferencesHolder<G, N, T>>.createFromItems(res.selectedSubgraphs.getAllItems()
				.Select(q => (q.graph, new ReferencesHolder<G, N, T>(q.graph), q.count)));
			res.isTrained = true;
			res.maxSubgraphSize = maxSubgraphsSize;

			return res;
		}

		/// <summary>
		/// Visulizes only subgraphs that pass the filtering criterion
		/// </summary>
		/// <param name="vertexFilter"></param>
		public void VisualizeSelectedSubgraphs(Func<G, bool> filter)
		{
			if (!isTrained)
				throw new ArgumentException();

			var graphs = selectedSubgraphs.getAllItems().Select((gr, i) => (gr.graph, i)).Where(q => filter(q.graph)).Select(q => (q.graph.ToMSAGLGraph(showLabels: true), q.i)).ToList();
			var g = GraphManipulation.mergeGraphs(graphs);
			g.visualize();
		}

		public override void VisualizeSelectedSubgraphs()
		{
			VisualizeSelectedSubgraphs(q => true);
		}

		/// <summary>
		/// Exports the set of subgraphs to the given file in a human undestandable way.
		/// </summary>
		/// <param name="filename"></param>
		public void StoreSelectedSubgraphs(string filename)
		{
			using (var writter = new System.IO.StreamWriter(filename))
			{
				writter.WriteLine("_ID\tVertexCount\tVertices(ID,label,string)\tEdges(IdSource,IdTarget)");
				int ID = 0;
				foreach (var item in selectedSubgraphs.getAllItems())
				{
					writter.Write(ID++ + "\t" + item.graph.VertexCount + "\t");
					var verticesString = string.Join(",", item.graph.Vertices.Select(vertex => "(" + vertex.ID + "," + vertex.label + "," + vertex.userString + ")"));
					writter.Write(verticesString + "\t");
					var edgesString = string.Join(",", item.graph.Edges.Select(e => "(" + e.Source.ID + "," + e.Target.ID + ")"));
					writter.WriteLine(edgesString);
				}
			}
		}

		public ExtendedObjectGraph<G, N, T> GetGraphWithFeatures(G g)
		{
			if (!isTrained)
				throw new ArgumentException();

			//g.visualize();

			var subgraphs = GenericLabeledGraph<N, T>.getAllConnectedSubgraphs(g, maxSubgraphSize).Select(q => GenericLabeledGraph<N, T>.CreateInducedSubgraphWithIDReference(g, q));
			foreach (var subgraph in subgraphs)
			{
				selectedSubgraphsWithReferences.ModifyIfPresent(subgraph.graph, q => q, (q, isomorphism) =>
				{
					q.UpdateInfo(subgraph.graph, subgraph.OrigIDByNewID, isomorphism);
					return q;
				});
			}
			/*
			foreach (var item in selectedSubgraphs.getAllItems())
			{
				Console.WriteLine(item.userData.getAdditionalCount());
				item.graph.visualize();
			}
			*/
			var result = selectedSubgraphsWithReferences.getAllItems().Select(q => q.userData.GetAdditionalInfoAndReset()).ToList();
			var features = result.Select(q => (double)q.additionalCount).ToArray();

			Dictionary<int, List<ContributionItem<G, N, T>>> dependencies = new Dictionary<int, List<ContributionItem<G, N, T>>>();
			for (int i = 0; i < result.Count; i++)
			{
				foreach (var occ in result[i].Item2)
				{
					SubgraphOccurence<G, N, T> occurence = new SubgraphOccurence<G, N, T>(i, occ, g);
					foreach (var item in occ)
					{
						if (!dependencies.ContainsKey(item.vertexID))
							dependencies.Add(item.vertexID, new List<ContributionItem<G, N, T>>());
						dependencies[item.vertexID].Add(new ContributionItem<G, N, T>(occurence, item.positionInTemplate));
					}
				}
			}
			ExtendedObjectGraph<G, N, T> res = new ExtendedObjectGraph<G, N, T>(g, features, dependencies);
			if (res.features.Sum() != res.contributions.Values.SelectMany(q => q).Select(r => r.occurence).Distinct().Count())
			{
				var featuresSum = res.features.Sum();
				var occurencesCount = res.contributions.Values.SelectMany(q => q).Select(r => r.occurence).Distinct().Count();
				Console.WriteLine("ERROR");
			}
			return res;
		}

		public override double[] getFeatures(G g)
		{
			return getFeatures(g, v => true);
		}


		public double[] getFeatures(G g, Func<N, bool> onlyGraphThatContainAtLeastOneVertexLikeThis)
		{
			if (!isTrained)
				throw new ArgumentException();

			//g.visualize();

			var subgraphs = GenericLabeledGraph<N, T>.getAllConnectedSubgraphs(g, maxSubgraphSize, onlyGraphThatContainAtLeastOneVertexLikeThis).Select(q => GenericLabeledGraph<N, T>.CreateInducedSubgraph(g, q));
			foreach (var subgraph in subgraphs)
			{
				selectedSubgraphs.ModifyIfPresent(subgraph, q => q, q =>
				{
					q.increment();
					return q;
				});
			}
			/*
			foreach (var item in selectedSubgraphs.getAllItems())
			{
				Console.WriteLine(item.userData.getAdditionalCount());
				item.graph.visualize();
			}
			*/
			var result = selectedSubgraphs.getAllItems().Select(q => (double)q.userData.getAdditionalCountAndReset()).ToArray();
			return result;
		}

		[Obsolete("This method is bugged. Use \"determineSubgraphs\" instead.")]
		/// <summary>
		/// Returns a set of subgraphs that occured at least twice in given samples and the number of occurences was not the same in all samples.
		/// </summary>
		/// <param name="graphs"></param>
		/// <param name="maxSubgraphSize"></param>
		/// <returns></returns>
		private static GraphDB<G, N, T, AdditionalCountHolder> determineSubgraphsOLD(IEnumerable<G> graphs, int maxSubgraphSize)
		{
			GraphDB<G, N, T, AdditionalCountHolder> nonRigidSubgraphs = new GraphDB<G, N, T, AdditionalCountHolder>();
			GraphDB<G, N, T, bool> countOfSubgraphsInSamples = new GraphDB<G, N, T, bool>();
			int finished = 0;
			bool isFirst = true;
			foreach (var item in graphs)
			{
				/*
				if (finished % 10 != 0)
				{
					finished++;
					continue;
				}
				*/
				var subgraphs = GenericLabeledGraph<N, T>.getAllConnectedSubgraphs(item, maxSubgraphSize).Select(q => GenericLabeledGraph<N, T>.CreateInducedSubgraph(item, q));
				GraphDB<G, N, T, bool> subgraphsInCurrentItem = new GraphDB<G, N, T, bool>();
				foreach (var subgraph in subgraphs)
				{
					//subgraph.visualize();
					subgraphsInCurrentItem.AddModify(subgraph, 1, false, q => q + 1, q => false);
				}
				
				foreach (var subgraph in subgraphsInCurrentItem.getAllItems())
				{
					bool dummy = default;
					int previousCount = 0;
					//subgraph.graph.visualize();
					if (subgraph.graph.Vertices.Single().userString.Contains("potential"))
					{

					}

					if (countOfSubgraphsInSamples.TryGet(subgraph.graph, out dummy, out previousCount) || !isFirst)
					{
						if (previousCount != subgraph.count)    //adding to non-rigid subgraph (number of occurences is not constant in all samples)
							nonRigidSubgraphs.AddModify(subgraph.graph, 1, new AdditionalCountHolder(), q => 1, q => q);
					}
					countOfSubgraphsInSamples.AddModify(subgraph.graph, subgraph.count, false, q => subgraph.count, q => false);
				}
				finished++;
				//Console.WriteLine(finished);
				isFirst = false;
			}

			return nonRigidSubgraphs;
		}

		/// <summary>
		/// Returns a set of subgraphs that occured in at least <paramref name="minimumNumberOfOccurrences"/> samples and the number of occurences was not the same in all samples.
		/// Will only return subgraphs which contain at least one vertex that satisfied the condition given by <paramref name="condition"/>.
		/// </summary>
		/// <param name="graphs"></param>
		/// <param name="maxSubgraphSize"></param>
		/// <returns></returns>
		private static GraphDB<G, N, T, AdditionalCountHolder> determineSubgraphs(IEnumerable<G> graphs, int maxSubgraphSize, Func<N, bool> condition, int minimumNumberOfOccurrences = 2)
		{
			GraphDB<G, N, T, List<int>> countOfSubgraphsInSamples = new GraphDB<G, N, T, List<int>>();
			int finished = 0;
			foreach (var item in graphs)
			{
				/*
				if (finished % 10 != 0)
				{
					finished++;
					continue;
				}
				*/
				var subgraphs = GenericLabeledGraph<N, T>.getAllConnectedSubgraphs(item, maxSubgraphSize, condition).Select(q => GenericLabeledGraph<N, T>.CreateInducedSubgraph(item, q));
				GraphDB<G, N, T, bool> subgraphsInCurrentItem = new GraphDB<G, N, T, bool>();
				foreach (var subgraph in subgraphs)
				{
					//subgraph.visualize();
					subgraphsInCurrentItem.AddModify(subgraph, 1, false, q => q + 1, q => false);
				}

				foreach (var subgraph in subgraphsInCurrentItem.getAllItems())
				{
					countOfSubgraphsInSamples.AddModify(subgraph.graph, 1, new List<int>() { subgraph.count }, q => q + 1, q => { q.Add(subgraph.count); return q; });
				}
				finished++;
				//Console.WriteLine(finished);
			}

			var selected = countOfSubgraphsInSamples.getAllItems().Where(q => q.userData.Count >= minimumNumberOfOccurrences && (q.userData.Count != finished || q.userData.Distinct().Count() > 1));

			var res = new GraphDB<G, N, T, AdditionalCountHolder>();
			foreach (var item in selected)
			{
				if (item.count != item.userData.Count)
				{

				}

				res.AddModify(item.graph, 1, new AdditionalCountHolder(), q => 1, q => q);
			}

			return res;
		}

		public IEnumerable<G> GetSelectedSubgraphs()
		{
			return selectedSubgraphs.getAllItems().Select(q => q.graph);
		}

		public override void save(string file, bool useJson)
		{
			selectedSubgraphs.save(file, useJson);
			UniversalSerialization.Serialize((isTrained, maxSubgraphSize), file + "meta", useJson);
		}

		/// <summary>
		/// Loads a generator saved in the binary format (the original signature, used by the thesis code).
		/// </summary>
		public static Subgraphs_FeaturesGenerator<G, N, T> load(string file)
		{
			return load(file, useJson: false);
		}

		public static Subgraphs_FeaturesGenerator<G, N, T> load(string file, bool useJson)
		{
			var meta = UniversalSerialization.Deserialize<(bool, int)>(file + "meta", useJson);
			GraphDB<G, N, T, AdditionalCountHolder> db = GraphDB<G, N, T, AdditionalCountHolder>.load(file, useJson);
			Subgraphs_FeaturesGenerator<G, N, T> res = new Subgraphs_FeaturesGenerator<G, N, T>();
			res.isTrained = meta.Item1;
			res.maxSubgraphSize = meta.Item2;
			res.selectedSubgraphs = db;
			res.selectedSubgraphsWithReferences = GraphDB<G, N, T, ReferencesHolder<G, N, T>>.
				createFromItems(res.selectedSubgraphs.getAllItems().Select(q => (q.graph, new ReferencesHolder<G, N, T>(q.graph), q.count)));
			//res.visualizeSelectedSubgraphs();
			return res;
		}
	}

	public static class Subgraphs_FeaturesGenerator_TestClass
	{
		public static void test()
		{
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();

			Random r = new Random(5879);
			var data = Enumerable.Range(0, 50).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, 3, 0.2, r)).ToList();
			foreach (var item in data)
			{
				//item.visualize();
			}

			gen.train(data, 3);
			//gen.visualizeSelectedSubgraphs();

			var graph = IntLabeledGraph.createRandomTestGraph(20, 3, 0.2, r);
			//graph.visualize();
			Console.WriteLine(string.Join(" ", gen.getFeatures(graph)));

			gen.save("saved.bin", useJson: false);

			var gen2 = Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load("saved.bin", useJson: false);

			Console.WriteLine();
			Console.WriteLine();

			Console.WriteLine(string.Join(" ", gen2.getFeatures(graph)));

		}

		public static void test1()
		{
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();

			Random r = new Random(5879);
			var data = Enumerable.Range(0, 50).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, 3, 0.2, r)).ToList();
			foreach (var item in data)
			{
				//item.visualize();
			}

			gen.train(data, 3);
			//gen.visualizeSelectedSubgraphs();

			var graph = IntLabeledGraph.createRandomTestGraph(20, 3, 0.2, r);
			//graph.visualize();
			Console.WriteLine(string.Join(" ", gen.getFeatures(graph)));

			gen.save("saved.bin", useJson: true);

			var gen2 = Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load("saved.bin", useJson: true);

			Console.WriteLine();
			Console.WriteLine();

			Console.WriteLine(string.Join(" ", gen2.getFeatures(graph)));

		}

		public static void test1_1()
		{
			GenericLabeledGraph<GenericNode<int>, int> qq = new GenericLabeledGraph<GenericNode<int>, int>();

			Random r = new Random(5879);
			var data = Enumerable.Range(0, 2).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, 3, 0.2, r)).ToList();
			foreach (var item in data)
			{
				//item.visualize();
			}

			var listToSave = data.Select(q => new SerializableIntLabeledGraph(q)).ToList();
			UniversalSerialization.Serialize(listToSave, "saved.json", useJson: true);

			var loadedList = UniversalSerialization.Deserialize<List<SerializableIntLabeledGraph>>("saved.json", useJson: true);
			var loadedData = loadedList.Select(q => q.ToIntLabeledGraph()).ToList();
		}


		/// <summary>
		/// Tests the GraphWithFeatures functionality
		/// </summary>
		public static void test2()
		{
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();

			Random r = new Random(5879);
			int count = 5;
			var data = Enumerable.Range(0, count).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, 3, 0.2, r)).ToList();
			foreach (var item in data)
			{
				//item.visualize();
			}

			gen.train(data, 3);
			//gen.visualizeSelectedSubgraphs();

			var graph = IntLabeledGraph.createRandomTestGraph(20, 3, 0.051, r);
			//graph.visualize();
			Console.WriteLine(string.Join(" ", gen.getFeatures(graph)));

			var res = gen.GetGraphWithFeatures(graph);
			Console.WriteLine(res.features.ToStringValues());
			//gen.visualizeSelectedSubgraphs();

			gen.save("saved.bin", useJson: false);

			var gen2 = Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load("saved.bin", useJson: false);

			Console.WriteLine();
			Console.WriteLine();

			Console.WriteLine(string.Join(" ", gen2.getFeatures(graph)));
			var res2 = gen.GetGraphWithFeatures(graph);
			Console.WriteLine(res2.features.ToStringValues());
		}

		/// <summary>
		/// Tests graph operations functionality (remove vertex)
		/// </summary>
		public static void test3()
		{
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();
			GraphFeaturesManager<IntLabeledGraph, GraphNode, int> m = new GraphFeaturesManager<IntLabeledGraph, GraphNode, int>(gen);

			Random r = new Random(510729);
			int count = 50;
			var data = Enumerable.Range(0, count).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, 3, 0.1, r)).ToList();

			gen.train(data, 3);
			//gen.visualizeSelectedSubgraphs();

			int size = 50;
			var graph = IntLabeledGraph.createRandomTestGraph(size, 3, 0.051, r);
			//graph.visualize();
			var features = gen.GetGraphWithFeatures(graph);

			int tries = 100;
			for (int i = 0; i < tries; i++)
			{
				var operation = new RemoveVertex<IntLabeledGraph, GraphNode, int>(graph.Vertices.ToList().RandomElement(r).ID);

				var graph2 = operation.ApplyOperation(graph);
				//graph2.visualize();
				var res2 = gen.GetGraphWithFeatures(graph2);

				var res = m.GetGraphWithFeatures(features, operation);
				if (!Utils.ArrayDouble_EqualityComparer.singleton.Value.Equals(res2.features, res.features))
				{
					Console.WriteLine("ERROR");
				}

			}
		}

		/// <summary>
		/// Tests graph operations functionality (add vertex)
		/// </summary>
		public static void test4()
		{
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();
			GraphFeaturesManager<IntLabeledGraph, GraphNode, int> m = new GraphFeaturesManager<IntLabeledGraph, GraphNode, int>(gen);
			int labels = 3;
			Random r = new Random(5129);
			int count = 50;
			var data = Enumerable.Range(0, count).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, labels, 0.1, r)).ToList();

			gen.train(data, 3);
			//gen.visualizeSelectedSubgraphs();

			int size = 50;
			var graph = IntLabeledGraph.createRandomTestGraph(size, labels, 0.051, r);
			//graph.visualize();
			var features = gen.GetGraphWithFeatures(graph);

			int tries = 100;
			for (int i = 0; i < tries; i++)
			{
				var operation = new AddVertex<IntLabeledGraph, GraphNode, int>(r.Next(labels));

				var graph2 = operation.ApplyOperation(graph);
				//graph2.visualize();
				var res2 = gen.GetGraphWithFeatures(graph2);

				var res = m.GetGraphWithFeatures(features, operation);
				if (!Utils.ArrayDouble_EqualityComparer.singleton.Value.Equals(res2.features, res.features))
				{
					Console.WriteLine("ERROR");
				}

			}
		}

		/// <summary>
		/// Tests speedup when using incremental generator for "add edge"
		/// </summary>
		public static void test5()
		{
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();
			GraphFeaturesManager<IntLabeledGraph, GraphNode, int> m = new GraphFeaturesManager<IntLabeledGraph, GraphNode, int>(gen);
			int labels = 3;
			Random r = new Random(5129);
			int count = 100;
			var data = Enumerable.Range(0, count).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, labels, 0.1, r)).ToList();

			gen.train(data, 3);
			gen.VisualizeSelectedSubgraphs();

			int size = 10;
			var graph = IntLabeledGraph.createRandomTestGraph(size, labels, 0.051, r);
			//graph.visualize();
			var features = gen.GetGraphWithFeatures(graph);

			int tries = 100000;
			for (int i = 0; i < tries; i++)
			{
				graph = IntLabeledGraph.createRandomTestGraph(size, labels, 0.051, r);
				//graph.visualize();
				features = gen.GetGraphWithFeatures(graph);

				var firstVertex = graph.Vertices.ToList().RandomElement(r);
				var secondVertex = graph.Vertices.ToList().RandomElement(r);

				while (firstVertex == secondVertex || graph.ContainsEdge(firstVertex.ID, secondVertex.ID) || graph.ContainsEdge(secondVertex.ID, firstVertex.ID))
					secondVertex = graph.Vertices.ToList().RandomElement(r);

				var operation = new AddEdge<IntLabeledGraph, GraphNode, int>(firstVertex.ID, secondVertex.ID);

				var graph2 = operation.ApplyOperation(graph);
				//graph2.visualize();
				var res2 = gen.GetGraphWithFeatures(graph2);

				var res = m.GetGraphWithFeatures(features, operation);
				if (!Utils.ArrayDouble_EqualityComparer.singleton.Value.Equals(res2.features, res.features))
				{
					Console.WriteLine("ERROR");
				}
			}
		}

		/// <summary>
		/// Tests graph operations functionality (add edge)
		/// </summary>
		public static void test6()
		{
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();
			GraphFeaturesManager<IntLabeledGraph, GraphNode, int> m = new GraphFeaturesManager<IntLabeledGraph, GraphNode, int>(gen);
			int labels = 3;
			Random r = new Random(5129);
			int count = 50;
			var data = Enumerable.Range(0, count).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, labels, 0.1, r)).ToList();

			gen.train(data, 3);
			//gen.VisualizeSelectedSubgraphs();

			int size = 15;
			var graph = IntLabeledGraph.createRandomTestGraph(size, labels, 0.051, r);
			//graph.visualize();
			var features = gen.GetGraphWithFeatures(graph);

			List<(ExtendedObjectGraph<IntLabeledGraph, GraphNode, int> graph1, IntLabeledGraph graph2, AddEdge<IntLabeledGraph, GraphNode, int> operation)> testData = 
				new List<(ExtendedObjectGraph<IntLabeledGraph, GraphNode, int> graph1, IntLabeledGraph graph2, AddEdge<IntLabeledGraph, GraphNode, int> operation)>();

			int tries = 10000;
			for (int i = 0; i < tries; i++)
			{
				graph = IntLabeledGraph.createRandomTestGraph(size, labels, 0.16, r);
				//graph.visualize();
				features = gen.GetGraphWithFeatures(graph);

				var firstVertex = graph.Vertices.ToList().RandomElement(r);
				var secondVertex = graph.Vertices.ToList().RandomElement(r);

				while (firstVertex == secondVertex || graph.ContainsEdge(firstVertex.ID, secondVertex.ID) || graph.ContainsEdge(secondVertex.ID, firstVertex.ID))
					secondVertex = graph.Vertices.ToList().RandomElement(r);

				var operation = new AddEdge<IntLabeledGraph, GraphNode, int>(firstVertex.ID, secondVertex.ID);
				var graph2 = operation.ApplyOperation(graph);
				testData.Add((features, graph2, operation));
			}

			//standard procedure:
			var watch = System.Diagnostics.Stopwatch.StartNew();
			var res1 = testData.Select(q => gen.GetGraphWithFeatures(q.graph2).features).ToList();
			watch.Stop();
			Console.WriteLine("standard: " + watch.Elapsed.TotalSeconds + " sec");

			//incremental procedure:
			watch = System.Diagnostics.Stopwatch.StartNew();
			var res2 = testData.Select(q => m.GetGraphWithFeatures(q.graph1, q.operation).features).ToList();
			watch.Stop();
			Console.WriteLine("incremental: " + watch.Elapsed.TotalSeconds + " sec");

			//test correctness
			if (res1.Zip(res2, (a, b) => !Utils.ArrayDouble_EqualityComparer.singleton.Value.Equals(a, b)).Any(q => q))
				Console.WriteLine("ERROR");
			else Console.WriteLine("correct");

		}


	}

}
