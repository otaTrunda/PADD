using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Utils;

namespace GraphUtils.Graphs
{
	[Serializable]
	/// <summary>
	/// Stores a set of IntLabeledGraphs, can decide whether or not a graph isomorphic to a given graph is already contained in the structure.
	/// </summary>
	public class GraphDB<G, N, T, V> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
		[Serializable]
		class GraphDBNode<Z>
		{
			private static int ID_Holder = 0;

			public G graph;
			public Z userData;
			public int index;
			public int count;
			public int ID;

			public GraphDBNode(G graph, Z userData, int index, int count)
			{
				this.graph = graph;
				this.userData = userData;
				this.index = index;
				this.count = count;
				this.ID = ID_Holder++;
			}
		}

		List<GraphDBNode<V>> allItems;

		// list of graphs indexed by sequence of vertex degrees indexed by sequence of labels indexed by edge count indexed by vertex count.
		Dictionary<int, Dictionary<List<T>, Dictionary<List<int>, List<GraphDBNode<V>>>>> structure;
		ListInt_EqualityComparer comparer = ListInt_EqualityComparer.singleton.Value;
		Utils.GenericList_EqualityComparer<T> labelsComparer = Utils.GenericList_EqualityComparer<T>.singleton.Value;

		public int keysCount;

		public static bool IsIsomorphicAsUndirected(G g1, G g2)
		{
			//g1.visualize();
			//g2.visualize();

			var nodes1 = g1.Vertices.Select(q => (q, q.label, g1.Degree(q))).OrderBy(q => q.label).ToList();
			var nodes2 = g2.Vertices.Select(q => (q, q.label, g2.Degree(q))).OrderBy(q => q.label).ToList();
			List<(int v1, int v2)> isomorphism = new List<(int v1, int v2)>();

			return findUndirectedIsomorphism(g1, g2, nodes1, nodes2, 0, new HashSet<int>(), isomorphism);
		}

		/// <summary>
		/// Same as before but also returns the found isomorphism
		/// </summary>
		/// <param name="g1"></param>
		/// <param name="g2"></param>
		/// <returns></returns>
		public static (bool isIsomorphic, List<(int v1, int v2)> isomorphism) IsIsomorphicAsUndirectedWithIsomorphism(G g1, G g2)
		{
			//g1.visualize();
			//g2.visualize();

			List<(N node, T label, int degree)> nodes1 = g1.Vertices.Select(q => (q, q.label, g1.Degree(q))).OrderBy(q => q.label).ToList(),
				nodes2 = g2.Vertices.Select(q => (q, q.label, g2.Degree(q))).OrderBy(q => q.label).ToList();
			List<(int v1, int v2)> isomorphism = new List<(int v1, int v2)>();

			var res = findUndirectedIsomorphism(g1, g2, nodes1, nodes2, 0, new HashSet<int>(), isomorphism);
			return (res, isomorphism);
		}

		/// <summary>
		/// Returns true if it was already present
		/// </summary>
		/// <param name="g"></param>
		/// <param name="valueIfNotPresent"></param>
		/// <param name="valueModificationIfPresent"></param>
		/// <returns></returns>
		public bool AddModify(G g, int valueIfNotPresent, V initialUserData, Func<int, int> valueModificationIfPresent, Func<V, V> userDataModifier)
		{
			//g.visualize();

			if (!structure.ContainsKey(g.EdgeCount))
				structure.Add(g.EdgeCount, new Dictionary<List<T>, Dictionary<List<int>, List<GraphDBNode<V>>>>(labelsComparer));
			var signature = g.Vertices.Select(q => q.label).OrderBy(q => q).ToList();
			if (!structure[g.EdgeCount].ContainsKey(signature))
				structure[g.EdgeCount].Add(signature, new Dictionary<List<int>, List<GraphDBNode<V>>>(comparer));
			var score = g.GetScoreByLabels();
			if (!structure[g.EdgeCount][signature].ContainsKey(score))
				structure[g.EdgeCount][signature].Add(score, new List<GraphDBNode<V>>());
			var items = structure[g.EdgeCount][signature][score].Where(q => IsIsomorphicAsUndirected(g, q.graph)).ToList();
			if (items.Count > 0)
			{
				var item = items.Single();
				var newVal = valueModificationIfPresent(item.count);
				var newUserData = userDataModifier(item.userData);
				item.count = newVal;
				item.userData = newUserData;
				
				//g.visualize();
				//item.graph.visualize();

				return true;
			}
			else
			{
				var count = structure[g.EdgeCount][signature][score].Count;
				var itemToAdd = new GraphDBNode<V>(g, initialUserData, count, valueIfNotPresent);
				structure[g.EdgeCount][signature][score].Add(itemToAdd);
				allItems.Add(itemToAdd);
				keysCount++;
				return false;
			}
		}

		/// <summary>
		/// If a graph isomorphic to the given one is present, statistics about the entry will be updated. If the item is not present, nothing will happen.
		/// Returns true if the item was present.
		/// </summary>
		/// <param name="g"></param>
		/// <param name="valueIfNotPresent"></param>
		/// <param name="initialUserData"></param>
		/// <param name="valueModificationIfPresent"></param>
		/// <param name="userDataModifier"></param>
		/// <returns></returns>
		public bool ModifyIfPresent(G g, Func<int, int> valueModificationIfPresent, Func<V, V> userDataModifier)
		{
			//g.visualize();

			if (!structure.ContainsKey(g.EdgeCount))
				return false;
			var signature = g.Vertices.Select(q => q.label).OrderBy(q => q).ToList();
			if (!structure[g.EdgeCount].ContainsKey(signature))
				return false;
			var score = g.GetScoreByLabels();
			if (!structure[g.EdgeCount][signature].ContainsKey(score))
				return false;
			var items = structure[g.EdgeCount][signature][score].Where(q => IsIsomorphicAsUndirected(g, q.graph)).ToList();
			if (items.Count > 0)
			{
				var item = items.Single();
				var newVal = valueModificationIfPresent(item.count);
				var newUserData = userDataModifier(item.userData);
				item.count = newVal;
				item.userData = newUserData;

				//var newItem = (item.graph, newUserData, item.index, newVal);
				//structure[g.EdgeCount][signature][score][item.index] = newItem;

				//g.visualize();
				//item.graph.visualize();

				return true;
			}
			else
			{
				return false;
			}
		}

		/// <summary>
		/// If a graph isomorphic to the given one is present, statistics about the entry will be updated. If the item is not present, nothing will happen.
		/// Returns true if the item was present.
		/// </summary>
		/// <param name="g"></param>
		/// <param name="valueIfNotPresent"></param>
		/// <param name="initialUserData"></param>
		/// <param name="valueModificationIfPresent"></param>
		/// <param name="userDataModifier"></param>
		/// <returns></returns>
		public bool ModifyIfPresent(G g, Func<int, int> valueModificationIfPresent, Func<V, List<(int, int)>, V> userDataModifier)
		{
			//g.visualize();

			if (!structure.ContainsKey(g.EdgeCount))
				return false;
			var signature = g.Vertices.Select(q => q.label).OrderBy(q => q).ToList();
			if (!structure[g.EdgeCount].ContainsKey(signature))
				return false;
			var score = g.GetScoreByLabels();
			if (!structure[g.EdgeCount][signature].ContainsKey(score))
				return false;
			var items = structure[g.EdgeCount][signature][score].Select(q => (q, IsIsomorphicAsUndirectedWithIsomorphism(g, q.graph))).Where(q => q.Item2.isIsomorphic).ToList();
			if (items.Count > 0)
			{
				var item = items.Single();
				var newVal = valueModificationIfPresent(item.q.count);
				var newUserData = userDataModifier(item.q.userData, item.Item2.isomorphism);
				item.q.count = newVal;
				item.q.userData = newUserData;

				//var newItem = (item.graph, newUserData, item.index, newVal);
				//structure[g.EdgeCount][signature][score][item.index] = newItem;

				//g.visualize();
				//item.graph.visualize();

				return true;
			}
			else
			{
				return false;
			}
		}


		public bool TryGet(G g, out V userData, out int count)
		{
			userData = default;
			count = default;

			if (!structure.ContainsKey(g.EdgeCount))
				return false;
			var signature = g.Vertices.Select(q => q.label).OrderBy(q => q).ToList();
			if (!structure[g.EdgeCount].ContainsKey(signature))
				return false;
			var score = g.Vertices.Select(q => (q.label, g.Degree(q))).GroupBy(q => q.label).Select(t => (t.Key, t.Select(w => w.Item2).OrderBy(e => e))).OrderBy(q => q.Key).SelectMany(q => q.Item2).ToList();
			if (!structure[g.EdgeCount][signature].ContainsKey(score))
				return false;
			var items = structure[g.EdgeCount][signature][score].Where(q => IsIsomorphicAsUndirected(g, q.graph)).ToList();
			if (items.Count > 0)
			{
				var item = items.Single();
				userData = item.userData;
				count = item.count;
				return true;
			}
			else
			{
				return false;
			}
		}

		public GraphDB()
		{
			this.structure = new Dictionary<int, Dictionary<List<T>, Dictionary<List<int>, List<GraphDBNode<V>>>>>();
			this.allItems = new List<GraphDBNode<V>>();
		}

		/// <summary>
		/// Returns true if there exists an isomorphism between <paramref name="g1"/> and <paramref name="g2"/> that is consistent with labels. 
		/// If present, the isomorpish is returned via <paramref name="isomorphism"/>.
		/// </summary>
		/// <param name="g1"></param>
		/// <param name="g2"></param>
		/// <param name="nodes1"></param>
		/// <param name="nodes2"></param>
		/// <param name="index"></param>
		/// <param name="wasUsed"></param>
		/// <param name="isomorphism"></param>
		/// <returns></returns>
		private static bool findUndirectedIsomorphism(G g1, G g2, List<(N node, T label, int degree)> nodes1, List<(N node, T label, int degree)> nodes2, int index, HashSet<int> wasUsed,
			List<(int v1, int v2)> isomorphism)
		{
			if (index >= nodes1.Count)
				return true;
			var currentNode = nodes1[index];
			var candidates = Enumerable.Range(0, nodes2.Count).
				Where(q => !wasUsed.Contains(nodes2[q].node.ID) && nodes2[q].degree == currentNode.degree && nodes2[q].label.Equals(currentNode.label)).ToList();
			if (candidates.Count == 0)
				return false;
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
				if (findUndirectedIsomorphism(g1, g2, nodes1, nodes2, index + 1, wasUsed, isomorphism))
					return true;
				isomorphism.RemoveAt(isomorphism.Count - 1);
				wasUsed.Remove(nodes2[item].node.ID);
			}
			return false;
		}

		public IEnumerable<(G graph, V userData, int count)> getAllItems()
		{
			return allItems.Select(q => (q.graph, q.userData, q.count));
			/*
			foreach (var item in structure.Values)
			{
				foreach (var item2 in item.Values)
				{
					foreach (var item3 in item2.Values)
					{
						foreach (var item4 in item3)
						{
							yield return (item4.graph, item4.userData, item4.count);
						}
					}
				}
			}
			*/
		}

		public void Test()
		{
			Random r = new Random(145);
			int count = 200;
			var graphs = Enumerable.Range(0, count).Select(i =>
				IntLabeledGraph.createRandomTestGraph(5, 3, 0.2, r));

			GraphDB<IntLabeledGraph, GraphNode, int, bool> db = new GraphDB<IntLabeledGraph, GraphNode, int, bool>();
			foreach (var item in graphs)
			{
				db.AddModify(item, 1, false, q => q + 1, q => false);
			}

			foreach (var item in db.getAllItems())
			{
				Console.WriteLine(item.Item1.ToString() + "\t" + item.Item2);
			}
		}

		public static GraphDB<G, N, T, V> createFromItems(IEnumerable<(G graph, V userData, int count)> allItems)
		{
			GraphDB<G, N, T, V> res = new GraphDB<G, N, T, V>();
			foreach (var item in allItems)
			{
				res.AddModify(item.graph, item.count, item.userData, q => throw new ArgumentException(), q => throw new ArgumentException());
			}
			return res;
		}

		/// <summary>
		/// A graph as stored in JSON files: labels of the vertices, edges as pairs of indices into the labels, and the count.
		/// Indices (not vertex IDs) are stored, because vertex IDs are assigned anew when graphs are created.
		/// </summary>
		public class StoredGraph
		{
			public List<T> labels;
			public List<int[]> edges;
			public int count;
		}

		/// <summary>
		/// Converts the items, in their order, to the form stored in JSON files.
		/// </summary>
		public List<StoredGraph> ToStoredGraphs()
		{
			return allItems.Select(item =>
			{
				var vertices = item.graph.Vertices.ToList();
				var indexByID = vertices.Select((v, i) => (v.ID, i)).ToDictionary(q => q.ID, q => q.i);
				return new StoredGraph()
				{
					labels = vertices.Select(v => v.label).ToList(),
					edges = item.graph.Edges.Select(e => new[] { indexByID[e.Source.ID], indexByID[e.Target.ID] }).ToList(),
					count = item.count
				};
			}).ToList();
		}

		/// <summary>
		/// Creates the database from stored graphs (inverse of <see cref="ToStoredGraphs"/>), keeping their order.
		/// </summary>
		/// <param name="createUserData">Creates the user data of each graph (it is not stored).</param>
		public static GraphDB<G, N, T, V> FromStoredGraphs(IEnumerable<StoredGraph> storedGraphs, Func<V> createUserData)
		{
			return createFromItems(storedGraphs.Select(stored =>
			{
				var graph = new G();
				var vertexIDs = stored.labels.Select(label => graph.AddNode(label).ID).ToArray();
				foreach (var edge in stored.edges)
					graph.AddEdge(vertexIDs[edge[0]], vertexIDs[edge[1]]);
				return (graph, createUserData(), stored.count);
			}));
		}
	}

}
