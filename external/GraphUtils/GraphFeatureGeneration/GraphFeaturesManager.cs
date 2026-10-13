using GraphUtils.Graphs;
using GraphUtils.Graphs.GraphOperations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Datastructures;

namespace GraphUtils.GraphFeatureGeneration
{
	/// <summary>
	/// This object holds info about previously assigned features to graphs. Can identify dependencies between changes in graphs and changes in features.
	/// It can utilize that info to assign features to graphs quickly based on their difference from some other graph with known features.
	/// </summary>
	public class GraphFeaturesManager<G, N, T> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
		Subgraphs_FeaturesGenerator<G, N, T> generator;
		Dictionary<T, List<(int index, int change)>> changesForVertexAdditions;
		Dictionary<T, int> featureIndexByLabelType;
		Trie<int, List<(int index, int change)>> changesForEdgeAdditions;
		int cacheHits = 0, cacheAdds = 0;

		public GraphFeaturesManager(Subgraphs_FeaturesGenerator<G, N, T> generator)
		{
			this.generator = generator;
			this.changesForVertexAdditions = new Dictionary<T, List<(int index, int change)>>();
			featureIndexByLabelType = new Dictionary<T, int>();
			changesForEdgeAdditions = new Trie<int, List<(int index, int change)>>();
		}

		public ExtendedObjectGraph<G, N, T> GetGraphWithFeatures(ExtendedObjectGraph<G, N, T> oldGraph, List<GraphOpBase<G, N, T>> ops)
		{
			var res = oldGraph;

			foreach (var item in ops)
			{
				if (item is RemoveVertex<G, N, T>)
				{
					res = GetGraphWithFeatures(res, item as RemoveVertex<G, N, T>);
					continue;
				}
				if (item is AddVertex<G, N, T>)
				{
					res = GetGraphWithFeatures(res, item as AddVertex<G, N, T>);
					continue;
				}
				if (item is AddEdge<G, N, T>)
				{
					res = GetGraphWithFeatures(res, item as AddEdge<G, N, T>);
					continue;
				}
			}
			return res;
		}

		public ExtendedObjectGraph<G, N, T> GetGraphWithFeatures(ExtendedObjectGraph<G, N, T> oldGraph, RemoveVertex<G, N, T> op)
		{
			int vertexID = op.vertexID;
			var res = oldGraph.Clone();
			op.ApplyNodeIDMap(res.IDMap);
			op.ApplyOperationInPlace(res.g);
			foreach (var item in res.contributions[vertexID])
			{
				res.features[item.occurence.indexInFeaturesVector]--;
			}
			res.contributions.Remove(vertexID);
			op.ApplyNodeIDMapReverse(res.IDMap);
			return res;
		}

		public ExtendedObjectGraph<G, N, T> GetGraphWithFeatures(ExtendedObjectGraph<G, N, T> oldGraph, AddVertex<G, N, T> op)
		{
			var res = oldGraph.Clone();
			var newVertex = op.ApplyOperationInPlace(res.g);

			if (!changesForVertexAdditions.ContainsKey(op.label))
			{
				var newFeatures = generator.getFeatures(res.g).ToArray();
				var changes = GetChanges(oldGraph.features, newFeatures);
				changesForVertexAdditions.Add(op.label, changes);
				int indexOfChange = changes.Single().index;
				featureIndexByLabelType.Add(op.label, indexOfChange);
			}
			SubgraphOccurence<G, N, T> newOccurence = new SubgraphOccurence<G, N, T>(featureIndexByLabelType[op.label], new List<(int ID, int relativePositionInSubgraph)>() { (newVertex.ID, 0) }, res.g);
			ApplyChanges(res.features, changesForVertexAdditions[op.label]);
			res.contributions.Add(newVertex.ID, new List<ContributionItem<G, N, T>>() { new ContributionItem<G, N, T>(newOccurence, 0) });
			return res;
		}

		public ExtendedObjectGraph<G, N, T> GetGraphWithFeatures(ExtendedObjectGraph<G, N, T> oldGraph, AddEdge<G, N, T> op)
		{
			var res = oldGraph.Clone();
			op.ApplyNodeIDMap(res.IDMap);
			var newEdge = op.ApplyOperationInPlace(res.g);
			op.ApplyNodeIDMapReverse(res.IDMap);
			var operationSignature = getAddedEdgeSignature(newEdge, res);

			/*
			if (Utils.ListInt_EqualityComparer.singleton.Value.Equals(operationSignature, new List<int>() { 5, 1, 10, 0, 10, 0, 12, 1, 12, 1, 29, 1, 29, 2, 33, 2, -1, 5, 1, 10, 0, 10, 0, 12, 1, 12, 1, 29, 1, 29, 2, 33, 2, -1 }))
			{
				oldGraph.g.visualize();
			}
			*/

			List<(int index, int change)> changes;
			if (changesForEdgeAdditions.TryGetValue(operationSignature, out changes))
			{
				ApplyChanges(res.features, changes);
				cacheHits++;
				return res;
			}

			var result = generator.GetGraphWithFeatures(res.g);
			changes = GetChanges(oldGraph.features, result.features);
			changesForEdgeAdditions.Add(operationSignature, changes);
			cacheAdds++;
			return result;
		}

		/// <summary>
		/// Returns data that uniquelly identify changes that occurs in the graph after adding edge
		/// </summary>
		/// <param name="e"></param>
		/// <returns></returns>
		protected List<int> getAddedEdgeSignature(GraphEdge<N, T> e, ExtendedObjectGraph<G, N, T> graph)
		{
			List<int> res = new List<int>();
			var dependencies = graph.GetContributions(e.Source.ID, e.Target.ID);
			
			foreach (var item in dependencies.onlySource)
			{
				res.Add(item.occurence.indexInFeaturesVector);
				res.Add(item.positionInGraph);
			}
			res.Add(-1);
			foreach (var item in dependencies.onlyTarget)
			{
				res.Add(item.occurence.indexInFeaturesVector);
				res.Add(item.positionInGraph);
			}
			res.Add(-1);
			foreach (var item in dependencies.both)
			{
				res.Add(item.occurence.indexInFeaturesVector);
				res.Add(item.positionInGraph);
			}
			return res;
		}

		protected static List<(int index, int change)> GetChanges(double[] v1, double[] v2)
		{
			List<(int index, int change)> res = new List<(int index, int change)>();
			for (int i = 0; i < v1.Length; i++)
			{
				int item1 = (int)v1[i];
				int item2 = (int)v2[i];

				if (item1 == item2)
					continue;
				res.Add((i, (item2 - item1)));
			}
			return res;
		}

		protected void ApplyChanges(double[] featuresVector, List<(int index, int change)> changes)
		{
			Parallel.ForEach(changes, c =>
			{
				featuresVector[c.Item1] += c.change;
			});
		}

	}
}
