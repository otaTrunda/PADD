using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Datastructures;

namespace GraphUtils.Graphs.GraphOperations
{
	public abstract class GraphOpBase<G, N, T> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
	}

	public abstract class GraphOperation<G, N, T, R> : GraphOpBase<G, N, T> where G : GenericLabeledGraph<N, T>, new() where N : GenericNode<T>, new()
	{
		/// <summary>
		/// Doesn't modify the original
		/// </summary>
		/// <param name="g"></param>
		/// <returns></returns>
		public virtual G ApplyOperation(G original)
		{
			var clone = original.CloneGraphWithVertexMap<G>();
			ApplyNodeIDMap(clone.IDMap);
			this.ApplyOperationInPlace(clone.graph);
			this.ApplyNodeIDMapReverse(clone.IDMap);
			return clone.graph;
		}

		/// <summary>
		/// Changes parameters of this operation from original IDs to new IDs given by the map.
		/// </summary>
		internal abstract void ApplyNodeIDMap(BiDirectionalDictionary<int, int> newIDbyOldID);

		internal abstract void ApplyNodeIDMapReverse(BiDirectionalDictionary<int, int> newIDbyOldID);

		public abstract R ApplyOperationInPlace(G g);

		protected GraphOperationType type;

		protected GraphOperation(GraphOperationType type)
		{
			this.type = type;
		}

		public GraphOperationType GetOperationType()
		{
			return type;
		}
	}

	public enum GraphOperationType
	{
		addVertex,
		removeVertex,
		addEdge
	}
}
