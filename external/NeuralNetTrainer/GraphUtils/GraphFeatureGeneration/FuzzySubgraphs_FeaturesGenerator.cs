using GraphUtils.Graphs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Serialization;
using Accord.MachineLearning;
using Utils.ExtensionMethods;

namespace GraphUtils.GraphFeatureGeneration
{
	/// <summary>
	/// Computes occurences of subgraphs to assign features to a graph. Occurences are computed in a fuzzy manner, i.e. even subgraphs that are not identical but similar are taken into account.
	/// Similarity is used as weight for those subgraphs.
	/// Similarity between two structuraly-isomorphic graphs is computed as a product of similarities of individual (correponding) vertices. 
	/// Similarity of vertices is computed as inverse distance between their labels
	/// A mapping from <typeparamref name="T"/> to float[] must be provided which is used to compute distance between labels. 
	/// (It is computed as Euclidean distance between the corresponding float[] vectors.)
	/// </summary>
	public class FuzzySubgraphs_FeaturesGenerator<G, N, T> : GraphsFeaturesGenerator<G, N, T> where N : GenericNode<T>, new() where G : GenericLabeledGraph<N, T>, new()
	{
		FuzzyGraphDB<AdditionalScoreHolder> selectedSubgraphs;
		bool isTrained = false;
		int maxSubgraphSize, maxLabels;
		List<float[]> selectedLabels;
		KMeansClusterCollection selectedClusters;
		public string workingDir = ".", generatorPrefix = "fuzzyGraphFeaturesGenFULL";
		Func<T, float[]> labelsEmbedding;

		public override int vectorSize()
		{
			return selectedSubgraphs.keysCount;
		}

		private void determineLabels(IEnumerable<G> graphs)
		{
			Accord.Math.Random.Generator.Seed = 123;
			var data = graphs.SelectMany(g => g.Vertices).Select(v => labelsEmbedding(v.label).ToDoubles()).ToArray();
			KMeans kmeans = new KMeans(k: maxLabels);
			selectedClusters = kmeans.Learn(data);
			selectedLabels =  selectedClusters.Select(c => c.Centroid.ToFloats()).ToList();
		}

		public override void train(IEnumerable<G> graphs, int maxSubgraphSize)
		{
			Console.WriteLine("training fuzzyFraphFeatureGenerator_FULL started at " + DateTime.Now.ToString());
			determineLabels(graphs);
			this.selectedSubgraphs = determineSubgraphs(graphs, maxSubgraphSize);
			isTrained = true;
			//visualizeSelectedSubgraphs();
			this.maxSubgraphSize = maxSubgraphSize;
			Console.WriteLine("training ended at " + DateTime.Now.ToString());
		}

		public FuzzySubgraphs_FeaturesGenerator(int maxLabels, Func<T, float[]> labelsEmbedding)
		{
			this.maxLabels = maxLabels;
			this.labelsEmbedding = labelsEmbedding;
		}

		public override void VisualizeSelectedSubgraphs()
		{
			if (!isTrained)
				throw new ArgumentException();

			var graphs = selectedSubgraphs.getAllItems().Select(q => q.graph.ToMSAGLGraph(showLabels: true)).ToList();
			var g = GraphManipulation.mergeGraphs(graphs);
			g.visualize();
		}

		public override List<double> getFeatures(G g)
		{
			if (!isTrained)
				throw new ArgumentException();

			//g.visualize();

			var subgraphs = GenericLabeledGraph<N, T>.getAllConnectedSubgraphs(g, maxSubgraphSize)
				.Select(q => GenericLabeledGraph<N, T>.CreateTransformedInducedSubgraph<G, VectorLabeledGraph, VectorGraphNode, float[]>(g, q, label => labelsEmbedding(label)));
			foreach (var subgraph in subgraphs)
			{
				//subgraph.visualize();
				selectedSubgraphs.ModifySimilarGraphs(subgraph, (scoreHolder, similarity) =>
				{
					scoreHolder.IncreaseScore(similarity);
					return scoreHolder;
				});
			}
			/*
			foreach (var item in selectedSubgraphs.getAllItems())
			{
				Console.WriteLine(item.userData.getAdditionalScore());
				item.graph.visualize();
			}
			*/
			var result = selectedSubgraphs.getAllItems().Select(q => (double)q.userData.getAdditionalScoreAndReset()).ToList();
			return result;
		}

		/// <summary>
		/// Enumerates all subgraphs of given graphs that occurred at least twice in given samples and the number of occurences was not the same in all samples.
		/// Then each such subgraph is "rectified" - i.e. its labels are replaced by ID of a cluster giving us int-labeled graphs.
		/// On such int-labeled graphs, a set of feature-subgraphs is selected in the same way as in Subgraphs_FeaturesGenerator.determineSubgraphs.
		/// After that, these selected int-labeled graphs are transformed back to float[]-labeled by replacing each clusterID by cluster centroid.
		/// This gives us a set of "typical" graphs that are then used to generated features in a fuzzy manner.
		/// </summary>
		/// <param name="graphs"></param>
		/// <param name="maxSubgraphSize"></param>
		/// <returns></returns>
		private FuzzyGraphDB<AdditionalScoreHolder> determineSubgraphs(IEnumerable<G> graphs, int maxSubgraphSize)
		{
			GraphDB<IntLabeledGraph, GraphNode, int, AdditionalCountHolder> nonRigidSubgraphs = new GraphDB<IntLabeledGraph, GraphNode, int, AdditionalCountHolder>();
			GraphDB<IntLabeledGraph, GraphNode, int, bool> countOfSubgraphsInSamples = new GraphDB<IntLabeledGraph, GraphNode, int, bool>();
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
				var subgraphs = GenericLabeledGraph<N, T>.getAllConnectedSubgraphs(item, maxSubgraphSize)
					.Select(q => GenericLabeledGraph<N, T>.CreateTransformedInducedSubgraph<G, IntLabeledGraph, GraphNode, int>(item, q, label => selectedClusters.Decide(labelsEmbedding(label).ToDoubles())));
				GraphDB<IntLabeledGraph, GraphNode, int, bool> subgraphsInCurrentItem = new GraphDB<IntLabeledGraph, GraphNode, int, bool>();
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

			//now the set of typical int-labeled subgraphs is determined. They will be transofrmed to float[]-labeled

			FuzzyGraphDB<AdditionalScoreHolder> res = FuzzyGraphDB<AdditionalScoreHolder>.createFromItems(nonRigidSubgraphs.getAllItems().Select(q =>
			{
				var centroidsGraph = q.graph.TransformLabels<VectorLabeledGraph, VectorGraphNode, float[]>(label => selectedClusters[label].Centroid.ToFloats());
				return (centroidsGraph, new AdditionalScoreHolder());
			}));
			return res;
		}

		public override void save(string file, bool useJson)
		{
			selectedSubgraphs.save(file, useJson);
			UniversalSerialization.Serialize((isTrained, maxSubgraphSize, maxLabels, workingDir, generatorPrefix, labelsEmbedding), file + "meta", useJson);
		}

		public static FuzzySubgraphs_FeaturesGenerator<G, N, T> load(string file, bool useJson)
		{
			var meta = UniversalSerialization.Deserialize<(bool, int, int, string, string, Func<T, float[]>)>(file + "meta", useJson);
			FuzzyGraphDB<AdditionalScoreHolder> db = FuzzyGraphDB<AdditionalScoreHolder>.load(file, useJson);
			FuzzySubgraphs_FeaturesGenerator<G, N, T> res = new FuzzySubgraphs_FeaturesGenerator<G, N, T>(meta.Item3, meta.Item6);
			res.generatorPrefix = meta.Item5;
			res.isTrained = meta.Item1;
			res.maxSubgraphSize = meta.Item2;
			res.workingDir = meta.Item4;
			res.selectedSubgraphs = db;
			//res.visualizeSelectedSubgraphs();
			return res;
		}


	}

	public static class FuzzySubgraphs_FeaturesGenerator_TestClass
	{
		public static void test()
		{
			int maxLabels = 3;

			FuzzySubgraphs_FeaturesGenerator<VectorLabeledGraph, VectorGraphNode, float[]> gen =
				new FuzzySubgraphs_FeaturesGenerator<VectorLabeledGraph, VectorGraphNode, float[]>(maxLabels, a => a);
			Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int> gen_orig = new Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>();

			int count = 20, maxTypes = 3, maxSubgraphSize = 3, seed = 123;

			Random r = new Random(seed);
			var data = Enumerable.Range(0, count).Select(q => IntLabeledGraph.createRandomTestGraph((q + 1) * 2, maxTypes, 0.1, r)).ToList();
			List<float[]> vecs = new List<float[]>()
			{
				new float[] { 1, 0, 0 },
				new float[] { 0, 1, 0 },
				new float[] { 0, 0, 1 },
			};

			foreach (var item in data)
			{
				//item.visualize();
			}

			var data2 = data.Select(q => q.TransformLabels<VectorLabeledGraph, VectorGraphNode, float[]>(a => vecs[a]));

			gen.train(data2, maxSubgraphSize);
			//gen.visualizeSelectedSubgraphs();
			gen_orig.train(data, maxSubgraphSize);
			//gen_orig.visualizeSelectedSubgraphs();

			var graph = IntLabeledGraph.createRandomTestGraph(20, maxTypes, 0.1, r);
			var graph2 = graph.TransformLabels<VectorLabeledGraph, VectorGraphNode, float[]>(q => vecs[q]);

			//graph.visualize();
			var f1 = gen.getFeatures(graph2);
			var f2 = gen_orig.getFeatures(graph);

			Console.WriteLine(string.Join(" ", f1));
			Console.WriteLine(string.Join(" ", f2));

			return;
			/*
			gen.save("saved.bin");

			var gen2 = load("saved.bin");

			Console.WriteLine();
			Console.WriteLine();

			Console.WriteLine(string.Join(" ", gen2.getFeatures(graph)));
			*/
		}
	}

}

