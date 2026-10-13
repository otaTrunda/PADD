using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Datastructures;

namespace GraphUtils.Graphs.GraphOperations
{
	public class AddEdge<G, N, T> : GraphOperation<G, N, T, GraphEdge<N, T>> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
		int sourceID, targetID;

		public AddEdge(int sourceID, int targetID) : base(GraphOperationType.addEdge)
		{
			this.sourceID = sourceID;
			this.targetID = targetID;
		}

		public override GraphEdge<N, T> ApplyOperationInPlace(G g)
		{
			return g.AddEdge(sourceID, targetID);
		}

		internal override void ApplyNodeIDMap(BiDirectionalDictionary<int, int> newIDbyOldID)
		{
			this.sourceID = newIDbyOldID[sourceID];
			this.targetID = newIDbyOldID[targetID];
		}

		internal override void ApplyNodeIDMapReverse(BiDirectionalDictionary<int, int> newIDbyOldID)
		{
			this.sourceID = newIDbyOldID.GetKeyByValue(sourceID);
			this.targetID = newIDbyOldID.GetKeyByValue(targetID);
		}

		public override string ToString()
		{
			return "AddEdge: " + sourceID + " " + targetID;
		}
	}
}
