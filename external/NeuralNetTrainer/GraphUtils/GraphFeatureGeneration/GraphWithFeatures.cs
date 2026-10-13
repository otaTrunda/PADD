using GraphUtils.Graphs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Datastructures;
using Utils.ExtensionMethods;

namespace GraphUtils.GraphFeatureGeneration
{
	/// <summary>
	/// Represents graph together with its features. Can be used to quickly determine features of a graph that originated from this one through applying some local changes.
	/// </summary>
	/// <typeparam name="G"></typeparam>
	/// <typeparam name="N"></typeparam>
	/// <typeparam name="T"></typeparam>
	public class ExtendedObjectGraph<G, N, T> where N : GenericNode<T>, new() where G : GenericLabeledGraph<N, T>, new()
	{
		public G g;
		public double[] features;

		public BiDirectionalDictionary<int, int> IDMap;

		/// <summary>
		/// For each vertex, there is a list of contributions - i.e. references to subgraphs from the bag that coincide with that vertex. Indexed by ID of the vertex.
		/// </summary>
		public Dictionary<int, List<ContributionItem<G, N, T>>> contributions;

		/// <summary>
		/// Returns list of all dependencies associated with given vertex
		/// </summary>
		/// <param name="vertexID"></param>
		/// <param name="useIDMap"></param>
		/// <returns></returns>
		public List<ContributionItem<G, N, T>> GetContributions(int vertexID, bool useIDMap = true)
		{
			if (useIDMap)
				return contributions[IDMap.GetKeyByValue(vertexID)];
			return contributions[vertexID];
		}

		/// <summary>
		/// Returns all contributions associated with given pair of vertices. Returns separately contributions only associated with the first vertex, only with the second vertex.
		/// and those associated with both vertices.
		/// Contributions in each list are sorted.
		/// </summary>
		/// <param name="vertexID"></param>
		/// <param name="useIDMap"></param>
		/// <returns></returns>
		public (List<ContributionItem<G, N, T>> onlySource, List<ContributionItem<G, N, T>> onlyTarget, List<ContributionItem<G, N, T>> both) GetContributions(int sourceVertexID, int targetVertexID, bool useIDMap = true)
		{
			if (!useIDMap)
				throw new NotImplementedException();

			var contributionsSource = GetContributions(sourceVertexID);
			var contributionsTarget = GetContributions(targetVertexID);

			var sourceOnly = contributionsSource.SplitOn(d => !d.occurence.vertices.Any(v => v.ID == IDMap.GetKeyByValue(targetVertexID)));
			var targetOnly = contributionsTarget.SplitOn(d => !d.occurence.vertices.Any(v => v.ID == IDMap.GetKeyByValue(sourceVertexID)));

			var contributionsBoth = sourceOnly.dontSatisfy.Concat(targetOnly.dontSatisfy);

			return (sourceOnly.satisfy.OrderBy(d => d).ToList(),
					targetOnly.satisfy.OrderBy(d => d).ToList(),
					contributionsBoth.OrderBy(d => d).ToList());
		}

		public ExtendedObjectGraph(G g, double[] features, Dictionary<int, List<ContributionItem<G, N, T>>> contributions)
		{
			this.g = g;
			this.features = features;
			this.contributions = contributions;
		}

		public ExtendedObjectGraph<G, N, T> Clone()
		{
			var graph = g.CloneGraphWithVertexMap<G>();
			var res = new ExtendedObjectGraph<G, N, T>(graph.graph, features.ToArray(), contributions.Keys.ToDictionary(q => q, q => contributions[q].Select(w => w.Clone()).ToList()));
			if (this.IDMap == null || this.IDMap.Count == 0)
				res.IDMap = graph.IDMap;
			else
				res.IDMap = this.IDMap.CombineWith(graph.IDMap);
			return res;
		}
	}

	public class ContributionItem<G, N, T> : IComparable<ContributionItem<G, N, T>> where G : GenericLabeledGraph<N, T> where N : GenericNode<T>, new()
	{
		/// <summary>
		/// Occurence of the subgraph that contains this vertex
		/// </summary>
		public SubgraphOccurence<G, N, T> occurence;

		/// <summary>
		/// Position of this vertex in the subgraph
		/// </summary>
		public int positionInGraph;

		public ContributionItem(SubgraphOccurence<G, N, T> occurence, int positionInGraph)
		{
			this.occurence = occurence;
			this.positionInGraph = positionInGraph;
		}

		public int CompareTo(ContributionItem<G, N, T> other)
		{
			if (this.occurence.indexInFeaturesVector == other.occurence.indexInFeaturesVector)
				return this.positionInGraph - other.positionInGraph;
			return this.occurence.indexInFeaturesVector - other.occurence.indexInFeaturesVector;
		}

		public override string ToString()
		{
			return "featureIndex: " + occurence.indexInFeaturesVector + ", positionInGraph: " + positionInGraph;
		}

		public ContributionItem<G, N, T> Clone()
		{
			return new ContributionItem<G, N, T>(this.occurence.Clone(), this.positionInGraph);
		}
	}

	/// <summary>
	/// Record of occurence of subgraph in given graph. It holds IDs of vertices that compose the subgraph (together with their position in the subgraph) and position of this type of subgraph in the features vector.
	/// </summary>
	public class SubgraphOccurence<G, N, T> where G : GenericLabeledGraph<N, T> where N : GenericNode<T>, new()
	{
		public int indexInFeaturesVector;
		public List<(int ID, int relativePositionInSubgraph)> vertices;
		public G graph;

		public SubgraphOccurence<G, N, T> Clone()
		{
			SubgraphOccurence<G, N, T> res = new SubgraphOccurence<G, N, T>();
			res.indexInFeaturesVector = this.indexInFeaturesVector;
			res.vertices = new List<(int ID, int relativePositionInSubgraph)>();
			res.graph = this.graph;
			foreach (var item in vertices)
			{
				res.vertices.Add((item.ID, item.relativePositionInSubgraph));
			}
			return res;
		}

		private SubgraphOccurence()
		{

		}

		public SubgraphOccurence(int indexInFeaturesVector, List<(int ID, int relativePositionInSubgraph)> vertices, G graph)
		{
			this.indexInFeaturesVector = indexInFeaturesVector;
			this.vertices = vertices;
			this.graph = graph;
		}
	}
}
