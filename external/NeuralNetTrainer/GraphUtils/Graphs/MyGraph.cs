using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using QuickGraph;
using Microsoft.Msagl;
using Microsoft.Msagl.Drawing;
using Accord.Collections;
using Utils.Datastructures;
using Utils.ExtensionMethods;
using UtilsNetStandard;
using System.Runtime.Serialization;

namespace GraphUtils.Graphs
{
	[Serializable]
	public class SerializableBidirectionalGraph<Vertex, Edge> where Edge : IEdge<Vertex>
	{
		[NonSerialized]
		BidirectionalGraph<Vertex, Edge> graph = new BidirectionalGraph<Vertex, Edge>();

		Vertex[] SerializedVertices;
		Edge[] SerializedEdges;

		[OnSerializing()]
		internal void OnSerializingMethod(StreamingContext context)
		{
			this.SerializedVertices = Vertices.ToArray();
			this.SerializedEdges = Edges.ToArray();
		}

		[OnDeserialized()]
		internal void OnDeserializedMethod(StreamingContext context)
		{
			graph = new BidirectionalGraph<Vertex, Edge>();
			foreach (var vertex in SerializedVertices)
			{
				if (!graph.AddVertex(vertex))
					throw new ArgumentException();
			}
			foreach (var edge in SerializedEdges)
			{
				if (!AddEdge(edge))
					throw new ArgumentException();
			}
		}

		public virtual bool RemoveVertex(Vertex vertex)
		{
			return graph.RemoveVertex(vertex);
		}
		public virtual bool AddVertex(Vertex vertex)
		{
			return graph.AddVertex(vertex);
		}
		public IEnumerable<Edge> InEdges(Vertex vertex)
		{
			return graph.InEdges(vertex);
		}
		public IEnumerable<Edge> OutEdges(Vertex vertex)
		{
			return graph.OutEdges(vertex);
		}
		public IEnumerable<Vertex> Vertices
		{
			get
			{
				return graph.Vertices;
			}
		}
		public IEnumerable<Edge> Edges
		{
			get
			{
				return graph.Edges;
			}
		}
		public bool AddEdge(Edge edge)
		{
			return graph.AddEdge(edge);
		}
		public bool TryGetEdge(Vertex source, Vertex target, out Edge edge)
		{
			return TryGetEdge(source, target, out edge);
		}
		public int Degree(Vertex vertex)
		{
			return graph.Degree(vertex);
		}
		public int VertexCount
		{
			get => graph.VertexCount;
		}
		public int EdgeCount
		{
			get => graph.EdgeCount;
		}
		public bool ContainsEdge(Vertex source, Vertex target)
		{
			return graph.ContainsEdge(source, target);
		}
	}

	/// <summary>
	/// 
	/// </summary>
	/// <typeparam name="N">Type used as Node</typeparam>
	/// <typeparam name="T">Type used as label of node</typeparam>
	[Serializable]
	public class GenericLabeledGraph<N, T> : SerializableBidirectionalGraph<N, GraphEdge<N, T>> where N : GenericNode<T>, new()
	{
		public string GraphName = "";

		protected GenericGraphNodeFactory<N, T> NodesFactory;
		protected Dictionary<int, N> nodesByIDs;

		Dictionary<int, int> _orderOfVertex;

		/// <summary>
		/// Returns order of the given vertex among all vertices. Indexed by vertex ID, returns integers from 0 (inclusive) to vertexCount (exclusive)
		/// </summary>
		public int GetOrderOfVertex(int vertexIndex)
		{
			if (_orderOfVertex == null)
				_orderOfVertex = createVertexOrders();
			return _orderOfVertex[vertexIndex];
		}

		protected Dictionary<int, int> createVertexOrders()
		{
			return nodesByIDs.Keys.OrderBy(q => q).Select((q, i) => (i, q)).ToDictionary(q => q.q, q => q.i);
		}

		/// <summary>
		/// Enumerates all connected induced subgraphs of the given graph. Subgraphs are returned as set of IDs of its vertices, every subgraphs is returned exactly once.
		/// Returns subgraphs of size 1 to <paramref name="maxSubgraphSize"/>
		/// </summary>
		/// <param name="g"></param>
		/// <param name="maxSubgraphSize"></param>
		/// <returns></returns>
		public static IEnumerable<List<int>> getAllConnectedSubgraphs<G>(G g, int maxSubgraphSize) where G : GenericLabeledGraph<N, T>
		{
			return getAllConnectedSubgraphs<G>(g, maxSubgraphSize, q => true);
		}

		/// <summary>
		/// Returns undirected successors
		/// </summary>
		/// <param name="sourceID"></param>
		/// <returns></returns>
		protected IEnumerable<int> GetSuccesors(int sourceID)
		{
			var graphNode = getNodeByID(sourceID);
			var InSuccessors = InEdges(graphNode).Select(e => e.Source.ID);
			var outSuccessors = OutEdges(graphNode).Select(e => e.Target.ID);

			foreach (var item in InSuccessors)
				yield return item;

			foreach (var item in outSuccessors)
				yield return item;
		}

		/// <summary>
		/// Enumerates all connected induced subgraphs of the given graph. Subgraphs are returned as set of IDs of its vertices, every subgraphs is returned exactly once.
		/// Returns subgraphs of size 1 to <paramref name="maxSubgraphSize"/>
		/// Will only return those subgraphs that contain at least one vertex that satisfies the <paramref name="mustContainAtLeastOneVertexLikeThis"/> condition.
		/// </summary>
		/// <param name="g"></param>
		/// <param name="maxSubgraphSize"></param>
		/// <returns></returns>
		public static IEnumerable<List<int>> getAllConnectedSubgraphs<G>(G g, int maxSubgraphSize, Func<N, bool> mustContainAtLeastOneVertexLikeThis) where G : GenericLabeledGraph<N, T>
		{
			Trie<int, bool> currentSubgraphs = new Trie<int, bool>();

			foreach (var vertex in g.Vertices.Where(v => mustContainAtLeastOneVertexLikeThis(v)))
			{
				var subgrphs = getAllConnectedSubgraphsContainingVertex(g, vertex, maxSubgraphSize, true).ToList();
				foreach (var item in subgrphs)
				{
					var sorted = item.OrderBy(t => t.ID).Select(s => s.ID).ToList();
					if (currentSubgraphs.ContainsAdd(sorted, true))
						continue;
					yield return sorted;
				}
			}
		}

		/// <summary>
		/// Returns distibution of subgraphs. For every combination of labels this returns how many times subgraph with such combination of vertex labels occurred
		/// </summary>
		/// <param name="g"></param>
		/// <param name="maxSubgraphSize"></param>
		public static IEnumerable<(List<T> types, int count)> getSubgraphsDistribution(GenericLabeledGraph<N, T> g, int maxSubgraphSize)
		{
			Trie<T, int> allSubgraphsByTypes = new Trie<T, int>();
			Trie<int, bool> currentSubgraphs = new Trie<int, bool>();
			foreach (var vertex in g.Vertices)
			{
				var subgrphs = getAllConnectedSubgraphsContainingVertex(g, vertex, maxSubgraphSize, true).ToList();
				foreach (var item in subgrphs)
				{
					var sorted = item.OrderBy(t => t.ID);
					if (currentSubgraphs.ContainsAdd(sorted.Select(s => s.ID).ToList(), true))
						continue;
					var types = sorted.Select(t => t.label).OrderBy(t => t).ToList();
					allSubgraphsByTypes.AddModify(types, count => count + 1, 1);
				}
			}
			return allSubgraphsByTypes.EnumerateAllValues();//.OrderBy(t => t.key.Count);
		}

		/// <summary>
		/// Returns all variations with size <paramref name="subgraphSize"/> selected from vertices of <paramref name="graph"/> such that every variation contains <paramref name="vertex"/> 
		/// and for every other vertex in the variation there exists an undirected path from <paramref name="vertex"/> to that vertex. The <paramref name="vertex"/> will always be the last in the variation.
		/// </summary>
		/// <param name="vertex"></param>
		/// <param name="subgraphSize"></param>
		/// <param name="returnAllSmaller">If set to true, subgraphs of all sizes from 1 to <paramref name="subgraphSize"/> will be returned. Otherwise only those of size exactly <paramref name="subgraphSize"/> will be returned.</param>
		/// <returns></returns>
		public static IEnumerable<List<N>> getAllConnectedSubgraphsContainingVertex(GenericLabeledGraph<N, T> graph, N vertex, int subgraphSize, bool returnAllSmaller = false)
		{
			List<int> forbidenIDs = new List<int>();
			forbidenIDs.Add(vertex.ID);
			List<int> remainingPossibilities = graph.getUndirectedNeighbours(vertex).Select(nei => nei.ID).ToList();

			foreach (var item in getSubgraphsRecur(graph, new List<N>(), forbidenIDs, remainingPossibilities, 0, subgraphSize - 1, returnAllSmaller))
			{
				item.Insert(0, vertex);
				yield return item;
			}
		}

		protected static IEnumerable<List<N>> getSubgraphsRecur(GenericLabeledGraph<N, T> g, List<N> currentSet, List<int> forbidenIDs, List<int> remainingPossibilities, int currentLength, int desiredLength, bool returnAllSmaller = false)
		{
			if (returnAllSmaller)
				yield return new List<N>(currentSet);

			if (currentLength == desiredLength)
			{
				if (!returnAllSmaller)
					yield return new List<N>(currentSet);
				/*
				var allPermutations = Utils.Combinatorics.GetAllPermutations(currentSet);
				foreach (var item in allPermutations)
				{
					yield return item;
				}
				*/
			}
			else
			{
				for (int i = 0; i < remainingPossibilities.Count; i++)
				{
					if (!forbidenIDs.Contains(remainingPossibilities[i]))
					{
						N node = g.getNodeByID(remainingPossibilities[i]);
						forbidenIDs.Add(node.ID);
						int forbidenIDsSize = forbidenIDs.Count;
						currentSet.Add(node);
						var neighbours = g.getUndirectedNeighbours(node).Select(nei => nei.ID).ToList();
						remainingPossibilities.AddRange(neighbours);
						var results = getSubgraphsRecur(g, currentSet, forbidenIDs, remainingPossibilities, currentLength + 1, desiredLength, returnAllSmaller).ToList();
						foreach (var item in results)
						{
							yield return item;
						}
						remainingPossibilities.RemoveRange(remainingPossibilities.Count - neighbours.Count, neighbours.Count);
						currentSet.RemoveAt(currentSet.Count - 1);
						forbidenIDs.RemoveRange(forbidenIDsSize, forbidenIDs.Count - forbidenIDsSize);
					}
				}

			}
		}

		protected static void countSubgraphsRecur(List<N> keys, Dictionary<N, List<N>> possibleVals, HashSet<int> usedVals, N[] selectedVals,
			GenericLabeledGraph<N, T> graph, GenericLabeledGraph<N, T> subgraph, int selectedKeyIndex, ref int totalCount)
		{
			if (selectedKeyIndex == keys.Count)
			{
				totalCount++;
				//Console.WriteLine(string.Join(", ", keys.Zip(selectedVals.Select(v => v.ID), (k, v) => (k, v)).Select(f => f.k.ID + "->" + f.v)));
				return;
			}

			foreach (var candidate in possibleVals[keys[selectedKeyIndex]])
			{
				if (usedVals.Contains(candidate.ID))
					continue;
				bool isOK = true;
				for (int otherMathedNodeIndex = 0; otherMathedNodeIndex < selectedKeyIndex; otherMathedNodeIndex++)
				{
					//must contain required edges
					if (subgraph.ContainsEdge(keys[otherMathedNodeIndex], keys[selectedKeyIndex]) &&
						!graph.ContainsEdge(selectedVals[otherMathedNodeIndex], candidate))
					{
						isOK = false;
						break;
					}
					//the other directed edge
					if (subgraph.ContainsEdge(keys[selectedKeyIndex], keys[otherMathedNodeIndex]) &&
						!graph.ContainsEdge(candidate, selectedVals[otherMathedNodeIndex]))
					{
						isOK = false;
						break;
					}
				}
				if (!isOK)
					continue;
				selectedVals[selectedKeyIndex] = candidate;
				usedVals.Add(candidate.ID);
				countSubgraphsRecur(keys, possibleVals, usedVals, selectedVals, graph, subgraph, selectedKeyIndex + 1, ref totalCount);
				usedVals.Remove(candidate.ID);
			}
		}

		public IEnumerable<N> getUndirectedNeighbours(N node)
		{
			return this.InEdges(node).Select(ed => ed.Source).Concat(this.OutEdges(node).Select(ed => ed.Target));
		}

		public N getNodeByID(int ID)
		{
			return nodesByIDs[ID];
		}

		public bool ContainsEdge(int sourceID, int targetID)
		{
			return this.ContainsEdge(nodesByIDs[sourceID], nodesByIDs[targetID]);
		}

		public bool ContainsEdge(int sourceID, int targetID, out double edgeCost)
		{
			var res = this.OutEdges(nodesByIDs[sourceID]).Where(e => e.Target.ID == targetID);
			if (res.Any())
			{
				edgeCost = res.Single().GetCost();
				return true;
			}
			edgeCost = 0;
			return false;
		}

		public int GetVertexCount()
		{
			return nodesByIDs.Count();
		}

		public void SetNodesFactory(GenericGraphNodeFactory<N, T> factory)
		{
			this.NodesFactory = factory;
		}

		/// <summary>
		/// Extracts induced subgraph from a given graph and returns its copy.
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="vertices"></param>
		/// <returns></returns>
		public static G CreateInducedSubgraph<G>(G graph, List<int> vertices) where G : GenericLabeledGraph<N, T>, new()
		{
			G res = new G();
			res.SetNodesFactory(graph.NodesFactory);
			Dictionary<int, int> IDsMap = new Dictionary<int, int>();
			foreach (var item in vertices)
			{
				var oldID = item;
				var label = graph.nodesByIDs[oldID].label;
				var node = res.AddNode(label);
				node.userString = graph.nodesByIDs[oldID].userString;
				IDsMap.Add(oldID, node.ID);
			}
			foreach (var v1 in vertices)
			{
				foreach (var v2 in vertices)
				{
					if (graph.ContainsEdge(v1, v2))
						res.AddEdge(IDsMap[v1], IDsMap[v2]);
				}
			}
			return res;
		}

		/// <summary>
		/// Extracts induced subgraph from a given graph and returns its copy.
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="vertices"></param>
		/// <returns></returns>
		public static G CreateInducedSubgraph<G>(G graph, HashSet<int> vertices) where G : GenericLabeledGraph<N, T>, new()
		{
			G res = new G();
			Dictionary<int, int> IDsMap = new Dictionary<int, int>();
			foreach (var item in vertices)
			{
				var oldID = item;
				var label = graph.nodesByIDs[oldID].label;
				var node = res.AddNode(label);
				node.userString = graph.nodesByIDs[oldID].userString;
				IDsMap.Add(oldID, node.ID);
			}
			foreach (var v1 in vertices)
			{
				foreach (var OutEdge in graph.OutEdges(graph.getNodeByID(v1)))
				{
					if (vertices.Contains(OutEdge.Target.ID) && !res.ContainsEdge(IDsMap[v1], IDsMap[OutEdge.Target.ID]))
						res.AddEdge(IDsMap[v1], IDsMap[OutEdge.Target.ID]);
				}
				foreach (var inEdge in graph.InEdges(graph.getNodeByID(v1)))
				{
					if (vertices.Contains(inEdge.Source.ID) && !res.ContainsEdge(IDsMap[inEdge.Source.ID], IDsMap[v1]))
						res.AddEdge(IDsMap[inEdge.Source.ID], IDsMap[v1]);
				}
			}
			return res;
		}

		/// <summary>
		/// Extracts induced subgraph from a given graph and returns its copy. Labels of the subgraphs are transformd by the given <paramref name="labelTransform"/>
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="vertices"></param>
		/// <returns></returns>
		public static G_new CreateTransformedInducedSubgraph<G, G_new, N_new, T_new>(G graph, List<int> vertices, Func<T, T_new> labelTransform)
			where G : GenericLabeledGraph<N, T>, new()
			where G_new : GenericLabeledGraph<N_new, T_new>, new()
			where N_new : GenericNode<T_new>, new()
		{
			G_new res = new G_new();
			List<(int oldID, int newID)> IDsMap = new List<(int oldID, int newID)>();
			foreach (var item in vertices)
			{
				var oldID = item;
				var label = graph.nodesByIDs[oldID].label;
				var node = res.AddNode(labelTransform(label));
				IDsMap.Add((oldID, node.ID));
			}
			foreach (var v1 in vertices)
			{
				foreach (var v2 in vertices)
				{
					if (graph.ContainsEdge(v1, v2))
						res.AddEdge(IDsMap.Where(q => q.oldID == v1).Single().newID, IDsMap.Where(q => q.oldID == v2).Single().newID);
				}
			}
			return res;
		}

		/// <summary>
		/// Extracts induced subgraph from a given graph and returns its copy. Also returns info about mapping between IDs of vertices from the original graph and IDs of corresponding vertices in the new graph
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="vertices"></param>
		/// <returns></returns>
		public static (G graph, Dictionary<int, int> OrigIDByNewID) CreateInducedSubgraphWithIDReference<G>(G graph, List<int> vertices) where G : GenericLabeledGraph<N, T>, new()
		{
			G res = new G();
			res.SetNodesFactory(graph.NodesFactory);
			List<(int oldID, int newID)> IDsMap = new List<(int oldID, int newID)>();
			foreach (var item in vertices)
			{
				var oldID = item;
				var label = graph.nodesByIDs[oldID].label;
				var node = res.AddNode(label);
				IDsMap.Add((oldID, node.ID));
			}
			foreach (var v1 in vertices)
			{
				foreach (var v2 in vertices)
				{
					if (graph.ContainsEdge(v1, v2))
						res.AddEdge(IDsMap.Where(q => q.oldID == v1).Single().newID, IDsMap.Where(q => q.oldID == v2).Single().newID);
				}
			}
			return (res, IDsMap.ToDictionary(q => q.newID, q => q.oldID));
		}

		public GenericLabeledGraph()
		{
			this.nodesByIDs = new Dictionary<int, N>();
		}

		#region Modification methods

		public N AddNode(T label)
		{
			if (NodesFactory != null)
			{
				N vertex = NodesFactory.Create(label);
				this.AddVertex(vertex);
				return vertex;
			}
			N vertex2 = new N();
			vertex2.label = label;
			this.AddVertex(vertex2);
			return vertex2;
		}

		public override bool RemoveVertex(N v)
		{
			nodesByIDs.Remove(v.ID);
			return base.RemoveVertex(v);
		}

		public override bool AddVertex(N v)
		{
			nodesByIDs.Add(v.ID, v);
			_orderOfVertex = null;
			return base.AddVertex(v);
		}

		public bool RemoveVertex(int ID)
		{
			return this.RemoveVertex(nodesByIDs[ID]);
		}

		public GraphEdge<N, T> AddEdge(int sourceID, int targetID)
		{
			if (!nodesByIDs.ContainsKey(sourceID) || !nodesByIDs.ContainsKey(targetID))
				throw new ArgumentException("Node with specified ID is not present in the graph");
			GraphEdge<N, T> e = new GraphEdge<N, T>(nodesByIDs[sourceID], nodesByIDs[targetID]);
			this.AddEdge(e);
			return e;
		}

		public GraphEdge<N, T> AddEdge(int sourceID, int targetID, double cost)
		{
			if (!nodesByIDs.ContainsKey(sourceID) || !nodesByIDs.ContainsKey(targetID))
				throw new ArgumentException("Node with specified ID is not present in the graph");
			GraphEdge<N, T> e = new GraphEdgeWithCost<N, T>(nodesByIDs[sourceID], nodesByIDs[targetID], cost);
			this.AddEdge(e);
			return e;
		}

		/// <summary>
		/// Merges given two vertices into one. Edges incident with either vertex will be preserved in the new vertex.
		/// Label of the new vertex will be set according to <paramref name="newLabel"/>.
		/// </summary>
		/// <param name="vertex1ID"></param>
		/// <param name="vertex2ID"></param>
		/// <param name="newIntLabel"></param>
		public N MergeVertices(int vertex1ID, int vertex2ID, T newLabel)
		{
			var newNode = this.AddNode(newLabel);
			copyEdges(vertex1ID, newNode.ID);
			copyEdges(vertex2ID, newNode.ID);
			RemoveVertex(vertex1ID);
			RemoveVertex(vertex2ID);
			return newNode;
		}

		/// <summary>
		/// Merges given two vertices into one. Edges incident with either vertex will be preserved in the new vertex.
		/// Label of the new vertex will be set according to <paramref name="newLabel"/>.
		/// Half of cost of edge between the two vertices (if any) will be added to costs of all incident edges.
		/// </summary>
		/// <param name="vertex1ID"></param>
		/// <param name="vertex2ID"></param>
		/// <param name="newIntLabel"></param>
		public N MergeVerticesWithEdgeCosts(int vertex1ID, int vertex2ID, T newLabel)
		{
			double costToAdd = 0d;
			if (this.TryGetEdge(nodesByIDs[vertex1ID], nodesByIDs[vertex2ID], out var edge))
				costToAdd = edge.GetCost() / 2;

			var newNode = this.AddNode(newLabel);
			copyEdges(vertex1ID, newNode.ID);
			copyEdges(vertex2ID, newNode.ID);
			RemoveVertex(vertex1ID);
			RemoveVertex(vertex2ID);

			return newNode;
		}

		/// <summary>
		/// Merges given vertices into one. Edges incident with either vertex will be preserved in the new vertex.
		/// Label of the new vertex will be set according to <paramref name="newLabel"/>.
		/// </summary>
		/// <param name="vertex1ID"></param>
		/// <param name="vertex2ID"></param>
		/// <param name="newIntLabel"></param>
		public N MergeVertices(IEnumerable<int> verticesIDs, T newLabel)
		{
			LinkedList<int> remainingIDs = new LinkedList<int>(verticesIDs);
			if (remainingIDs.Count == 1)
			{
				var node = getNodeByID(remainingIDs.First.Value);
				node.label = newLabel;
				return node;
			}

			while (remainingIDs.Count > 1)
			{
				var v1 = remainingIDs.First.Value;
				remainingIDs.RemoveFirst();
				var v2 = remainingIDs.First.Value;
				remainingIDs.RemoveFirst();

				var newVertex = MergeVertices(v1, v2, newLabel);
				remainingIDs.AddLast(newVertex.ID);
			}
			return getNodeByID(remainingIDs.First.Value);
		}

		/// <summary>
		/// For every edge that is incident with vertex <paramref name="copyFromVertexID"/>, it creates a copy of the edge, replaces <paramref name="copyFromVertexID"/> by <paramref name="copyToVertexID"/> 
		/// and inserts the new edge to the graph. I.e. vertex with ID <paramref name="copyToVertexID"/> will be connected to all vertices to which the original vertex is connected.
		/// If there is an edge between <paramref name="copyFromVertexID"/> and <paramref name="copyToVertexID"/>, a loop-edge will be created on <paramref name="copyToVertexID"/> if and only if the
		/// parameter <paramref name="addSelfLoops"/> is set to true.
		/// </summary>
		/// <param name="copyFromVertexID"></param>
		/// <param name="copyToVertexID"></param>
		protected void copyEdges(int copyFromVertexID, int copyToVertexID, bool addSelfLoops = false)
		{
			var edges1 = this.InEdges(this.getNodeByID(copyFromVertexID));
			foreach (var item in edges1)
			{
				if (item.Source.ID == copyToVertexID && !addSelfLoops)
					continue;
				AddEdge(item.Source.ID, copyToVertexID);
			}

			var edges2 = this.OutEdges(this.getNodeByID(copyFromVertexID));
			foreach (var item in edges2)
			{
				if (item.Target.ID == copyToVertexID && !addSelfLoops)
					continue;
				AddEdge(copyToVertexID, item.Target.ID);
			}
		}

		/// <summary>
		/// For every edge that is incident with vertex <paramref name="copyFromVertexID"/>, it creates a copy of the edge, replaces <paramref name="copyFromVertexID"/> by <paramref name="copyToVertexID"/> 
		/// and inserts the new edge to the graph. I.e. vertex with ID <paramref name="copyToVertexID"/> will be connected to all vertices to which the original vertex is connected.
		/// If there is an edge between <paramref name="copyFromVertexID"/> and <paramref name="copyToVertexID"/>, a loop-edge will be created on <paramref name="copyToVertexID"/> if and only if the
		/// parameter <paramref name="addSelfLoops"/> is set to true.
		/// Cost of the new edge will be the costs of original edge plus the given amount <paramref name="addToCosts"/>.
		/// </summary>
		/// <param name="copyFromVertexID"></param>
		/// <param name="copyToVertexID"></param>
		protected void copyEdgesWithCosts(int copyFromVertexID, int copyToVertexID, double addToCosts, bool addSelfLoops = false)
		{
			var edges1 = this.InEdges(this.getNodeByID(copyFromVertexID));
			foreach (var item in edges1)
			{
				if (item.Source.ID == copyToVertexID && !addSelfLoops)
					continue;
				AddEdge(item.Source.ID, copyToVertexID);
			}

			var edges2 = this.OutEdges(this.getNodeByID(copyFromVertexID));
			foreach (var item in edges2)
			{
				if (item.Target.ID == copyToVertexID && !addSelfLoops)
					continue;
				AddEdge(copyToVertexID, item.Target.ID);
			}
		}

		public void ChangeEdgeCost(GraphEdge<N, T> edge, double newCost)
		{
			edge.ModifyCost(newCost);
		}

		#endregion

		#region Clone methods

		/// <summary>
		/// Returns new graph isomorphic to the original.
		/// </summary>
		/// <returns></returns>
		public G CloneGraph<G>() where G : GenericLabeledGraph<N, T>, new()
		{
			return CloneGraphWithVertexMap<G>().graph;
		}

		/// <summary>
		/// Returns new graph isomorphic to the original together with the isomorphism (map from vertex IDs of the first on to vertex IDs of the second one - indexed by the vertices of this)
		/// </summary>
		/// <returns></returns>
		public (G graph, BiDirectionalDictionary<int, int> IDMap) CloneGraphWithVertexMap<G>() where G : GenericLabeledGraph<N, T>, new()
		{
			G res = new G();
			BiDirectionalDictionary<int, int> IDMask = new BiDirectionalDictionary<int, int>();
			foreach (var item in this.Vertices)
			{
				var newNode = res.AddNode(item.label);
				//newNode.SetVectorLabel(item.vectorLabel);
				IDMask.Add(item.ID, newNode.ID);
			}

			foreach (var item in this.Edges)
			{
				var newEdge = res.AddEdge(IDMask[item.Source.ID], IDMask[item.Target.ID]);
				newEdge.label = item.label;
			}

			return (res, IDMask);
		}

		#endregion

		/// <summary>
		/// Returns label-score of the graph - a sequence of degrees of all vertices. Sorted primarly by label and secondary by degree.
		/// I.e. (in case labels are integers) first, degrees of all vertices with label 0 (sorted by degree) then degrees of vertices with label 1 (sorted) and so on. Edge orientation is not taken into account.
		/// </summary>
		/// <returns></returns>
		public List<int> GetScoreByLabels()
		{
			var score = Vertices.Select(q => (q.label, Degree(q))).GroupBy(q => q.label).Select(t => (t.Key, t.Select(w => w.Item2).OrderBy(e => e))).OrderBy(q => q.Key).SelectMany(q => q.Item2).ToList();
			return score;
		}

		/// <summary>
		/// Returns score of the graph - a sorted sequence of degrees of all vertices. (Edge orientation is not taken into account).
		/// </summary>
		/// <returns></returns>
		public List<int> GetScore()
		{
			var score = Vertices.Select(q => Degree(q)).OrderBy(q => q).ToList();
			return score;
		}

		public void visualize(bool showLabels = false, bool showIDs = true)
		{
			UtilsMethods.GraphAsDialog(this.GraphName, this.ToMSAGLGraph(showLabels, showIDs));
		}

		public Graph ToMSAGLGraph(bool showLabels = false, bool showIDs = true)
		{
			Graph g = new Graph(this.GraphName);

			foreach (var item in nodesByIDs.Values)
			{
				var node = g.AddNode(item.ID.ToString());
				node.Attr.FillColor = MSAGLColorConverter.ToMSAGLColor(item.getRecomendedDrawingColor());
				//node.LabelText = (showIDs ? item.ID.ToString() : "") + (showLabels ? " (" + LabelToString(item.label) + ")" : "");
				node.LabelText = item.GetStringForDrawing(showIDs, showLabels);
				node.Attr.Shape = Shape.Box;
			}

			foreach (var item in nodesByIDs.Values)
			{
				foreach (var successorNodeEdge in this.OutEdges(item))
				{
					var e = g.AddEdge(item.ID.ToString(), successorNodeEdge.label, successorNodeEdge.Target.ID.ToString());
				}
			}
			return g;
		}

		protected virtual string LabelToString(T label)
		{
			return label.ToString();
		}

		/// <summary>
		/// Edge direction is taken into account
		/// </summary>
		/// <param name="g"></param>
		/// <param name="originID"></param>
		/// <returns></returns>
		protected static HashSet<int> findAllReacheableNodes(GenericLabeledGraph<N, T> g, int originID, int maxDistance = int.MaxValue)
		{
			HashSet<int> res = new HashSet<int>();
			var queue = new Queue<int>();
			queue.Enqueue(originID);
			queue.Enqueue(-1);
			int currentDistance = 0;
			while (queue.Count > 0)
			{
				var element = queue.Dequeue();
				if (element == -1)
				{
					currentDistance++;
					if (queue.Count == 0)
						return res;
					queue.Enqueue(-1);
					continue;
				}
				if (currentDistance > maxDistance)
					break;
				if (res.Contains(element))
					continue;
				res.Add(element);
				foreach (var item in g.OutEdges(g.getNodeByID(element)))
				{
					queue.Enqueue(item.Target.ID);
				}
			}
			return res;
		}

		/// <summary>
		/// Returns a new graph isomorphic to this. In the new graph, labels of all vertices will be transformed by a given <paramref name="labelTransform"/> from corresponding 
		/// labels in the oldGraph.
		/// </summary>
		/// <typeparam name="G">Type of graph that this method returns</typeparam>
		/// <typeparam name="N1">Type of vertices in the new graph</typeparam>
		/// <typeparam name="T1">Type of labels in the new graph</typeparam>
		/// <param name="oldGraph"></param>
		/// <param name="labelTransform"></param>
		/// <returns></returns>
		public G TransformLabels<G, N1, T1>(Func<T, T1> labelTransform) where G : GenericLabeledGraph<N1, T1>, new() where N1 : GenericNode<T1>, new()
		{
			G res = new G();
			Dictionary<int, int> idMap = new Dictionary<int, int>();

			foreach (var item in Vertices)
			{
				T1 newLabel = labelTransform(item.label);
				var newNode = res.AddNode(newLabel);
				idMap.Add(item.ID, newNode.ID);
			}

			foreach (var item in Edges)
			{
				var newEdge = res.AddEdge(idMap[item.Source.ID], idMap[item.Target.ID]);
				newEdge.label = item.label;
			}
			return res;
		}
	}

	/// <summary>
	/// Graph whose vertices are labeled by integers
	/// </summary>
	[Serializable]
	public class IntLabeledGraph : GenericLabeledGraph<GraphNode, int>
	{
		public float[,] userData;

		public IntLabeledGraph()
		{
			this.nodesByIDs = new Dictionary<int, GraphNode>();
			this.userData = null;
			this.NodesFactory = GraphNodeFactory.singleton;
		}

		/// <summary>
		/// Returns the number of subgraphs - i.e. how many times a given small graph can be found in given larger graph such that vertex labels match.
		/// </summary>
		/// <param name="g"></param>
		/// <param name="subgraph"></param>
		/// <returns></returns>
		public static int countSubgraphs(IntLabeledGraph g, IntLabeledGraph subgraph)
		{
			Dictionary<GraphNode, List<GraphNode>> possibilitiesToMatchBysubgraphNodeID = subgraph.Vertices.ToDictionary(n => n,
				n => g.Vertices.Where(v => v.label == n.label).OrderByDescending(v => g.Degree(v)).ToList());

			List<GraphNode> keysToIterate = possibilitiesToMatchBysubgraphNodeID.Keys.OrderBy(k => possibilitiesToMatchBysubgraphNodeID[k].Count * 10000 -
			subgraph.Degree(k)).ToList();

			int count = 0;

			countSubgraphsRecur(keysToIterate, possibilitiesToMatchBysubgraphNodeID, new HashSet<int>(), new GraphNode[subgraph.VertexCount], g, subgraph, 0, ref count);
			return count;
		}

		/// <summary>
		/// Transforms Microsoft.MSAGL.Graph to IntLabeledGraph. Node- and edge-structure is copied, nodes' labels are produced by given <paramref name="labelFunction"/>
		/// </summary>
		/// <param name="msaglGraph"></param>
		/// <param name="labelFunction"></param>
		/// <returns></returns>
		public static IntLabeledGraph createFromMSAGLGraph(Graph msaglGraph, Func<Node, int> labelFunction)
		{
			IntLabeledGraph g = new IntLabeledGraph();
			Dictionary<string, int> nodeIDBymsaglNodeID = new Dictionary<string, int>();

			foreach (var item in msaglGraph.Nodes)
			{
				int label = labelFunction(item);
				var node = g.AddNode(label);
				nodeIDBymsaglNodeID.Add(item.Id, node.ID);
			}

			foreach (var item in msaglGraph.Edges)
			{
				var sourceID = nodeIDBymsaglNodeID[item.SourceNode.Id];
				var targetID = nodeIDBymsaglNodeID[item.TargetNode.Id];
				g.AddEdge(sourceID, targetID);
			}
			return g;
		}

		public static float[,] transformTo2DField(IntLabeledGraph graph, int graphFilterSize, int numberOfPositions)
		{
			var match = graph.Vertices.Select(v => (v, getAllConnectedSubgraphsContainingVertex(graph, v, graphFilterSize).Select(m => m.Select(node => node.ID).ToList()).ToList())).ToList();

			float[,] output = new float[graph.VertexCount * graphFilterSize, (graphFilterSize + 1) * numberOfPositions];

			/*
			int val = 1;
			for (int i = 0; i < output.GetLength(0); i++)
			{
				for (int j = 0; j < output.GetLength(1); j++)
				{
					output[i, j] = val++;
				}
			}
			return output;
			*/

			//Parallel.For(0, graph.VertexCount, i => 
			for (int i = 0; i < graph.VertexCount; i++)
			{
				for (int filterMatch = 0; filterMatch < numberOfPositions; filterMatch++)
				{
					if (filterMatch < match[i].Item2.Count)
						addSingleFilterField(output, i * graphFilterSize, filterMatch * (graphFilterSize + 1), 1, match[i].Item2[filterMatch], graph, graphFilterSize);
				}
			}
			return output;
		}

		private static void addSingleFilterField(float[,] addToThis, int offsetX, int offsetY, int nodeLabelSize, List<int> match, IntLabeledGraph graph, int filterSize)
		{
			for (int i = 0; i < filterSize; i++)
			{
				for (int j = 0; j < filterSize; j++)
				{
					//var reshapedCoords = Utils.ExtensionMethods.GetReshapedCoordinates(filterSize + graph.labelVectorSize, filterSize, nodeLabelSize, nodeLabelSize, i, j);
					//res[i, j] = graph.ContainsEdge(match[i], match[j]) ? 1 : -1;
					//addToThis[offsetX + reshapedCoords.x, offsetY + reshapedCoords.y] = graph.ContainsEdge(match[i], match[j]) ? 1 : -1;
					addToThis[offsetX + i, offsetY + j] = graph.ContainsEdge(match[i], match[j]) ? 1 : -1;
				}

				addToThis[offsetX + i, offsetY + filterSize] = graph.getNodeByID(match[i]).label;
			}
		}


		#region Factories

		public static IntLabeledGraph createTestGraph()
		{
			IntLabeledGraph res = new IntLabeledGraph();

			for (int i = 0; i < 5; i++)
			{
				res.AddNode(i % 4);
			}

			res.AddEdge(0, 1);
			res.AddEdge(1, 2);
			res.AddEdge(1, 3);
			res.AddEdge(1, 4);
			res.AddEdge(2, 3);
			res.AddEdge(3, 1);

			return res;
		}

		public static IntLabeledGraph createRandomTestRootedGraph(int vertices, int maxTypes, double edgeDensity, Random r, int colorDistance = -1)
		{
			IntLabeledGraph res = new IntLabeledGraph();
			HashSet<(int, int)> edges = new HashSet<(int, int)>();
			List<GraphNode> nodes = new List<GraphNode>();

			for (int i = 0; i < vertices; i++)
			{
				nodes.Add(res.AddNode(r.Next(maxTypes)));
			}
			var root = nodes.RandomElement(r);

			while ((double)edges.Count / (vertices * (vertices - 1)) < edgeDensity * (1 + r.NextDouble() / 10 - 0.05))
			{
				int source = nodes[r.Next(vertices)].ID;
				int target = nodes[r.Next(vertices)].ID;
				if (source == target)
					continue;
				if (edges.Contains((source, target)))
					continue;
				res.AddEdge(source, target);
				edges.Add((source, target));
			}
			HashSet<int> reacheableFromRoot = findAllReacheableNodes(res, root.ID);
			while (reacheableFromRoot.Count < res.VertexCount)
			{
				var nonReachable = res.Vertices.First(v => !reacheableFromRoot.Contains(v.ID));
				var randomReachable = reacheableFromRoot.RandomElement(r);
				res.AddEdge(randomReachable, nonReachable.ID);
				reacheableFromRoot = findAllReacheableNodes(res, root.ID);
			}
			if (colorDistance > -1)
			{
				var nodesInDistanceAtMost = findAllReacheableNodes(res, root.ID, colorDistance);
				foreach (var item in nodesInDistanceAtMost)
				{
					res.getNodeByID(item).label = 1;
				}
				root.label = 2;
			}
			return res;
		}

		public static IntLabeledGraph createRandomTestGraph(int vertices, int maxTypes, double edgeDensity, Random r)
		{
			IntLabeledGraph res = new IntLabeledGraph();
			HashSet<(int, int)> edges = new HashSet<(int, int)>();
			List<GraphNode> nodes = new List<GraphNode>();

			for (int i = 0; i < vertices; i++)
			{
				nodes.Add(res.AddNode(r.Next(maxTypes)));
			}

			while ((double)edges.Count / (vertices * (vertices - 1)) < edgeDensity * (1 + r.NextDouble() / 10 - 0.05))
			{
				int source = nodes[r.Next(vertices)].ID;
				int target = nodes[r.Next(vertices)].ID;
				if (source == target)
					continue;
				if (edges.Contains((source, target)))
					continue;
				res.AddEdge(source, target);
				edges.Add((source, target));
			}
			return res;
		}

		#endregion
	}

	/// <summary>
	/// Graph whose vertices are labeled by vector of floats
	/// </summary>
	[Serializable]
	public class VectorLabeledGraph : GenericLabeledGraph<VectorGraphNode, float[]>
	{
		Lazy<KDTree<float[]>> vertexLabels;

		public int labelVectorSize { get; protected set; }
		public float[,] userData;

		protected KDTree<float[]> createKDTree()
		{
			KDTree<float[]> tree = new KDTree<float[]>(GraphNode.colorsByLabel.Count);

			foreach (var item in nodesByIDs.Values)
			{
				tree.Add(Array.ConvertAll(item.label, f => (double)f), item.label);
			}
			return tree;
		}

		#region Modification methods

		public override bool RemoveVertex(VectorGraphNode v)
		{
			if (vertexLabels.IsValueCreated)
				vertexLabels = new Lazy<KDTree<float[]>>(() => createKDTree());
			return base.RemoveVertex(v);
		}

		public override bool AddVertex(VectorGraphNode v)
		{
			if (labelVectorSize == 0)
				labelVectorSize = v.label.Length;
			else
			{
				if (this.labelVectorSize != v.label.Length)
					throw new ArgumentException("Labels of all vertices in the graph has to have the same length.");
			}
			if (vertexLabels.IsValueCreated)
				vertexLabels = new Lazy<KDTree<float[]>>(() => createKDTree());
			return base.AddVertex(v);
		}

		#endregion

		public VectorLabeledGraph()
		{
			this.vertexLabels = new Lazy<KDTree<float[]>>(() => createKDTree());
			this.userData = null;
			this.NodesFactory = VectorGraphNodeFactory.singleton;
		}

		/// <summary>
		/// Transforms Microsoft.MSAGL.Graph to VectorLabeledGraph. Node- and edge-structure is copied, nodes' labels are produced by given <paramref name="labelFunction"/>
		/// </summary>
		/// <param name="msaglGraph"></param>
		/// <param name="labelFunction"></param>
		/// <returns></returns>
		public static VectorLabeledGraph createFromMSAGLGraph(Graph msaglGraph, Func<Node, float[]> labelFunction)
		{
			VectorLabeledGraph g = new VectorLabeledGraph();
			Dictionary<string, int> nodeIDBymsaglNodeID = new Dictionary<string, int>();

			foreach (var item in msaglGraph.Nodes)
			{
				float[] label = labelFunction(item);
				var node = g.AddNode(label);
				nodeIDBymsaglNodeID.Add(item.Id, node.ID);
			}

			foreach (var item in msaglGraph.Edges)
			{
				var sourceID = nodeIDBymsaglNodeID[item.SourceNode.Id];
				var targetID = nodeIDBymsaglNodeID[item.TargetNode.Id];
				g.AddEdge(sourceID, targetID);
			}
			return g;
		}

		/// <summary>
		/// Transforms the graph into a 2D float array that is suitable ia an input to a convolutional NN with filter of size (squareFilterSize x squareFilterSize)
		/// </summary>
		/// <param name="graph"></param>
		/// <param name="graphFilterSize"></param>
		/// <param name="numberOfPositions"></param>
		/// <returns></returns>
		public static float[,] transformTo2DField(VectorLabeledGraph graph, int graphFilterSize, int numberOfPositions)
		{
			var match = graph.Vertices.Select(v => (v, getAllConnectedSubgraphsContainingVertex(graph, v, graphFilterSize).Select(m => m.Select(node => node.ID).ToList()).ToList())).ToList();

			float[,] output = new float[graph.VertexCount * graphFilterSize, (graphFilterSize + graph.labelVectorSize) * numberOfPositions];

			/*
			int val = 1;
			for (int i = 0; i < output.GetLength(0); i++)
			{
				for (int j = 0; j < output.GetLength(1); j++)
				{
					output[i, j] = val++;
				}
			}
			return output;
			*/

			//Parallel.For(0, graph.VertexCount, i => 
			for (int i = 0; i < graph.VertexCount; i++)
			{
				for (int filterMatch = 0; filterMatch < numberOfPositions; filterMatch++)
				{
					if (filterMatch < match[i].Item2.Count)
						addSingleFilterField(output, i * graphFilterSize, filterMatch * (graphFilterSize + graph.labelVectorSize), graph.labelVectorSize, match[i].Item2[filterMatch], graph, graphFilterSize);
				}
			}
			return output;
		}

		private static void addSingleFilterField(float[,] addToThis, int offsetX, int offsetY, int nodeLabelSize, List<int> match, VectorLabeledGraph graph, int filterSize)
		{
			for (int i = 0; i < filterSize; i++)
			{
				for (int j = 0; j < filterSize; j++)
				{
					//var reshapedCoords = Utils.ExtensionMethods.GetReshapedCoordinates(filterSize + graph.labelVectorSize, filterSize, nodeLabelSize, nodeLabelSize, i, j);
					//res[i, j] = graph.ContainsEdge(match[i], match[j]) ? 1 : -1;
					//addToThis[offsetX + reshapedCoords.x, offsetY + reshapedCoords.y] = graph.ContainsEdge(match[i], match[j]) ? 1 : -1;
					addToThis[offsetX + i, offsetY + j] = graph.ContainsEdge(match[i], match[j]) ? 1 : -1;
				}
				for (int j = 0; j < graph.labelVectorSize; j++)
				{
					//var reshapedCoords = Utils.ExtensionMethods.GetReshapedCoordinates(filterSize + graph.labelVectorSize, filterSize, nodeLabelSize, nodeLabelSize, i, filterSize + j);
					//res[i, filterSize + j] = graph.getNodeByID(match[i]).data[j];
					//addToThis[offsetX + reshapedCoords.x, offsetY + reshapedCoords.y] = graph.getNodeByID(match[i]).data[j];
					addToThis[offsetX + i, offsetY + filterSize + j] = graph.getNodeByID(match[i]).label[j];
				}
			}
		}

		protected override string LabelToString(float[] label)
		{
			return "<" + string.Join(",", label) + ">";
		}

		public static VectorLabeledGraph createRandomTestGraph(int vertices, int maxTypes, double edgeDensity, Random r)
		{
			VectorLabeledGraph res = new VectorLabeledGraph();
			HashSet<(int, int)> edges = new HashSet<(int, int)>();
			List<VectorGraphNode> nodes = new List<VectorGraphNode>();

			for (int i = 0; i < vertices; i++)
			{
				var pos = r.Next(maxTypes);
				nodes.Add(res.AddNode(VectorManipulation.GetUnitVector(maxTypes, pos).ToFloats()));
			}

			while ((double)edges.Count / (vertices * (vertices - 1)) < edgeDensity * (1 + r.NextDouble() / 10 - 0.05))
			{
				int source = nodes[r.Next(vertices)].ID;
				int target = nodes[r.Next(vertices)].ID;
				if (source == target)
					continue;
				if (edges.Contains((source, target)))
					continue;
				res.AddEdge(source, target);
				edges.Add((source, target));
			}
			return res;
		}


	}
}
