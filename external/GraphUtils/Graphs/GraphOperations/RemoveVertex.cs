using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Datastructures;

namespace GraphUtils.Graphs.GraphOperations
{
	public class RemoveVertex<G, N, T> : GraphOperation<G, N, T, bool> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
		public int vertexID
		{
			get; private set;
		}

		public override bool ApplyOperationInPlace(G g)
		{
			return g.RemoveVertex(vertexID);
		}

		internal override void ApplyNodeIDMap(BiDirectionalDictionary<int, int> newIDbyOldID)
		{
			this.vertexID = newIDbyOldID[vertexID];
		}

		internal override void ApplyNodeIDMapReverse(BiDirectionalDictionary<int, int> newIDbyOldID)
		{
			this.vertexID = newIDbyOldID.GetKeyByValue(vertexID);
		}

		public RemoveVertex(int vertexID): base(GraphOperationType.removeVertex)
		{
			this.vertexID = vertexID;
		}

		public override string ToString()
		{
			return "RemoveVertex: " + vertexID;
		}
	}
}
