using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using UtilsNetStandard;

namespace GraphUtils.Graphs
{
	[Serializable]
	/// <summary>
	/// Stores a set of VectorLabeledGraphs, can decide whether or not a graph similar to a given graph is already contained in the structure.
	/// </summary>
	public class FuzzyGraphDB<V>
	{
		class GraphDBNode<T>
		{
			private static int ID_Holder = 0;

			public VectorLabeledGraph graph;
			public V userData;
			public int index;
			public int ID;

			public GraphDBNode(VectorLabeledGraph graph, V userData, int index)
			{
				this.graph = graph;
				this.userData = userData;
				this.index = index;
				this.ID = ID_Holder++;
			}
		}

		List<GraphDBNode<V>> allItems;

		// list of graphs indexed by sequence of vertex degrees indexed by edge count indexed by vertex count.
		Dictionary<int, Dictionary<int, Dictionary<List<int>, List<GraphDBNode<V>>>>> structure;
		UtilsNetStandard.ListInt_EqualityComparer comparer = UtilsNetStandard.ListInt_EqualityComparer.singleton.Value;

		public int keysCount;

		/// <summary>
		/// Compares the two graphs and produces a score of their similarity. 
		/// </summary>
		/// <param name="g1"></param>
		/// <param name="g2"></param>
		/// <returns></returns>
		public static double GetMatchScore(VectorLabeledGraph g1, VectorLabeledGraph g2)
		{
			//g1.visualize();
			//g2.visualize();

			List<(VectorGraphNode node, float[] label, int degree)> nodes1 = g1.Vertices.Select(q => (q, q.label, g1.Degree(q))).OrderBy(q => q.Item3).ToList(),
				nodes2 = g2.Vertices.Select(q => (q, q.label, g2.Degree(q))).OrderBy(q => q.Item3).ToList();
			List<(int v1, int v2)> isomorphism = new List<(int v1, int v2)>(),
				 bestIsomorphism = new List<(int v1, int v2)>();
			double res = 0d;
			findBestMatch(g1, g2, nodes1, nodes2, 0, new HashSet<int>(), isomorphism, bestIsomorphism, ref res);
			return res;
		}

		private static double getSimilarity(float[] label1, float[] label2)
		{
			//return Utils.ArrayFloat_EqualityComparer.singleton.Value.Equals(label1, label2) ? 1 : 0;
			return Utils.MachineLearning.GaussianKernel.GetActivation(label1, label2, Math.Sqrt(label1.Length));
			return (VectorManipulation.CosineSimilarity(label1, label2) + 1) / 2;	//to map the result from [-1, 1] to [0, 1]
		}

		private static double getMatchScore(List<(VectorGraphNode node, float[] label, int degree)> nodes1, List<(VectorGraphNode node, float[] label, int degree)> nodes2,
			List<(int v1_ID, int v2_ID)> mapping)
		{
			var matchAtVertices = mapping.Select(q => getSimilarity(nodes1.Where(n => n.node.ID == q.v1_ID).Single().label,
				nodes2.Where(n => n.node.ID == q.v2_ID).Single().label));
			var res = matchAtVertices.Product();
			return res;
		}

		/// <summary>
		/// Returns similarity between given two graphs. Goes over all structural-isomorphisms, for each of them computes the
		/// label-base similarity. The best similarity is returned. The corresponding isomorphism is returned via <paramref name="bestIsomorphism"/>.
		/// </summary>
		/// <param name="g1"></param>
		/// <param name="g2"></param>
		/// <param name="nodes1"></param>
		/// <param name="nodes2"></param>
		/// <param name="index"></param>
		/// <param name="wasUsed"></param>
		/// <param name="isomorphism"></param>
		/// <returns></returns>
		private static double findBestMatch(VectorLabeledGraph g1, VectorLabeledGraph g2, 
			List<(VectorGraphNode node, float[] label, int degree)> nodes1, List<(VectorGraphNode node, float[] label, int degree)> nodes2, 
			int index, HashSet<int> wasUsed, List<(int v1, int v2)> isomorphism, List<(int v1, int v2)> bestIsomorphism, ref double bestMatch)
		{
			if (index >= nodes1.Count)
			{
				var match = getMatchScore(nodes1, nodes2, isomorphism);
				if (match > bestMatch)
				{
					bestMatch = match;
					bestIsomorphism = new List<(int v1, int v2)>(isomorphism);
				}
				return bestMatch;
			}
			var currentNode = nodes1[index];
			var candidates = Enumerable.Range(0, nodes2.Count).
				Where(q => !wasUsed.Contains(nodes2[q].node.ID) && nodes2[q].degree == currentNode.degree).ToList();
			if (candidates.Count == 0)
				return bestMatch;
			var neighbours1 = g1.getUndirectedNeighbours(currentNode.node).ToList();

			foreach (var item in candidates)
			{
				bool isOKSoFar = true;
				foreach (var neighbour in neighbours1)
				{
					if (isomorphism.Any(q => q.v1 == neighbour.ID))
					{
						var image = isomorphism.Where(q => q.v1 == neighbour.ID).Single().v2;
						bool isEdge1 = g1.ContainsEdge(currentNode.node.ID, neighbour.ID) || g1.ContainsEdge(neighbour.ID, currentNode.node.ID);
						bool isEdge2 = g2.ContainsEdge(nodes2[item].node.ID, image) || g2.ContainsEdge(image, nodes2[item].node.ID);

						if (isEdge1 != isEdge2)
						{
							isOKSoFar = false;
							break;
						}
					}
				}
				if (!isOKSoFar)
					continue;
				var neighbours2 = g2.getUndirectedNeighbours(nodes2[item].node);
				foreach (var neighbour in neighbours2)
				{
					if (wasUsed.Contains(neighbour.ID))
					{
						var preimage = isomorphism.Where(q => q.v2 == neighbour.ID).Single().v1;
						bool isEdge1 = g1.ContainsEdge(currentNode.node.ID, preimage) || g1.ContainsEdge(preimage, currentNode.node.ID);
						bool isEdge2 = g2.ContainsEdge(nodes2[item].node.ID, neighbour.ID) || g2.ContainsEdge(neighbour.ID, nodes2[item].node.ID);

						if (isEdge1 != isEdge2)
						{
							isOKSoFar = false;
							break;
						}
					}
				}
				if (!isOKSoFar)
					continue;
				wasUsed.Add(nodes2[item].node.ID);
				isomorphism.Add((currentNode.node.ID, nodes2[item].node.ID));
				findBestMatch(g1, g2, nodes1, nodes2, index + 1, wasUsed, isomorphism, bestIsomorphism, ref bestMatch);
				isomorphism.RemoveAt(isomorphism.Count - 1);
				wasUsed.Remove(nodes2[item].node.ID);
			}
			return bestMatch;
		}

		/// <summary>
		/// Goes through all graphs currently stored in the structure that are structurally isomorphic to <paramref name="g"/> and computes their label-match with <paramref name="g"/>. 
		/// Then modifies the user data on all those entries by calling <paramref name="userDataModifier"/>. 
		/// Similarity between the graph and <paramref name="g"/> is given as argument to <paramref name="userDataModifier"/>.
		/// Returns true if there was at least one structurally isomorphic graph stored.
		/// </summary>
		/// <param name="g"></param>
		/// <param name="valueIfNotPresent"></param>
		/// <param name="initialUserData"></param>
		/// <param name="valueModificationIfPresent"></param>
		/// <param name="userDataModifier"></param>
		/// <returns></returns>
		public bool ModifySimilarGraphs(VectorLabeledGraph g, Func<V, double, V> userDataModifier)
		{
			//g.visualize();
			if (!structure.ContainsKey(g.VertexCount))
				return false;
			if (!structure[g.VertexCount].ContainsKey(g.EdgeCount))
				return false;
			var score = g.GetScore();
			if (!structure[g.VertexCount][g.EdgeCount].ContainsKey(score))
				return false;
			var items = structure[g.VertexCount][g.EdgeCount][score].ToList();
			if (items.Count == 0)
				return false;

			foreach (var item in items)
			{
				var similarity = GetMatchScore(g, item.graph);
				var newUserData = userDataModifier(item.userData, similarity);
				item.userData = newUserData;
				//var newItem = (item.graph, newUserData, item.index);
				//structure[g.EdgeCount][score][item.index] = newItem;

				//g.visualize();
				//item.graph.visualize();
			}
			return true;
		}

		public FuzzyGraphDB()
		{
			this.structure = new Dictionary<int, Dictionary<int, Dictionary<List<int>, List<GraphDBNode<V>>>>>();
			this.allItems = new List<GraphDBNode<V>>();
		}

		public IEnumerable<(VectorLabeledGraph graph, V userData)> getAllItems()
		{
			return allItems.Select(q => (q.graph, q.userData));
			/*
			foreach (var item in structure.Values)
			{
				foreach (var item2 in item.Values)
				{
					foreach (var item4 in item2)
					{
						yield return (item4.graph, item4.userData);
					}
					
				}
			}
			*/
		}

		private void addElement(VectorLabeledGraph g, V userData)
		{
			if (!structure.ContainsKey(g.VertexCount))
				structure.Add(g.VertexCount, new Dictionary<int, Dictionary<List<int>, List<GraphDBNode<V>>>>());
			if (!structure[g.VertexCount].ContainsKey(g.EdgeCount))
				structure[g.VertexCount].Add(g.EdgeCount, new Dictionary<List<int>, List<GraphDBNode<V>>>(comparer));
			var score = g.GetScore();
			if (!structure[g.VertexCount][g.EdgeCount].ContainsKey(score))
				structure[g.VertexCount][g.EdgeCount].Add(score, new List<GraphDBNode<V>>());

			var item = new GraphDBNode<V>(g, userData, structure[g.VertexCount][g.EdgeCount][score].Count);
			structure[g.VertexCount][g.EdgeCount][score].Add(item);
			allItems.Add(item);
			keysCount++;
		}

		public static FuzzyGraphDB<V> createFromItems(IEnumerable<(VectorLabeledGraph graph, V userData)> allItems)
		{
			FuzzyGraphDB<V> res = new FuzzyGraphDB<V>();
			foreach (var item in allItems)
			{
				res.addElement(item.graph, item.userData);
			}
			return res;
		}

		public void save(string file, bool useJson)
		{
			var items = getAllItems().Select(q => (new SerializableVectorLabeledGraph(q.graph), q.userData)).ToList();
			Utils.Serialization.UniversalSerialization.Serialize(items, file, useJson);
		}

		public static FuzzyGraphDB<V> load(string file, bool useJson)
		{
			var items = Utils.Serialization.UniversalSerialization.Deserialize<List<(SerializableVectorLabeledGraph, V userData, int count)>>(file, useJson);
			var res = createFromItems(items.Select(q => (q.Item1.ToVectorLabeledGraph(), q.userData)));
			return res;
		}
	}

}
