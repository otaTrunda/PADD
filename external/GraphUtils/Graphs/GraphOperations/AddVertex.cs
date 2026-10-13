using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Datastructures;

namespace GraphUtils.Graphs.GraphOperations
{
	public class AddVertex<G, N, T> : GraphOperation<G, N, T, N> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
		public T label
		{
			get;
			private set;
		}

		public override N ApplyOperationInPlace(G g)
		{
			return g.AddNode(label);
		}

		internal override void ApplyNodeIDMap(BiDirectionalDictionary<int, int> newIDbyOldID)
		{
			//nothing here
		}

		internal override void ApplyNodeIDMapReverse(BiDirectionalDictionary<int, int> newIDbyOldID)
		{
			//nothing here
		}

		public AddVertex(T label) : base(GraphOperationType.addVertex)
		{
			this.label = label;
		}

		public override string ToString()
		{
			return "AddVertex: " + label.ToString();
		}
	}
}
