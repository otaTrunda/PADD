using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using QuickGraph;

namespace GraphUtils.Graphs
{
	[Serializable]
	public class GraphEdge<N, T> : IEdge<N> where N : GenericNode<T>
	{
		protected N source, target;

		public N Source => source;
		public N Target => target;

		public string label;

		public override bool Equals(object obj)
		{
			var edge = obj as GraphEdge<N, T>;
			return edge != null &&
				   EqualityComparer<N>.Default.Equals(source, edge.source) &&
				   EqualityComparer<N>.Default.Equals(target, edge.target);
		}

		public override int GetHashCode()
		{
			var hashCode = -1943342112;
			hashCode = hashCode * -1521134295 + EqualityComparer<N>.Default.GetHashCode(source);
			hashCode = hashCode * -1521134295 + EqualityComparer<N>.Default.GetHashCode(target);
			return hashCode;
		}

		public GraphEdge(N source, N target, string label)
			:this(source, target)
		{
			this.label = label;
		}

		public GraphEdge(N source, N target)
		{
			this.label = "";
			this.source = source;
			this.target = target;
		}

		public virtual double GetCost()
		{
			return 1;
		}

		public virtual void ModifyCost(double newCost)
		{
			throw new ArgumentException();
		}
	}

	[Serializable]
	public class GraphEdgeWithCost<N, T> : GraphEdge<N, T> where N : GenericNode<T>
	{
		protected double cost;

		public override bool Equals(object obj)
		{
			var edge = obj as GraphEdgeWithCost<N, T>;
			return edge != null &&
				   EqualityComparer<N>.Default.Equals(source, edge.source) &&
				   EqualityComparer<N>.Default.Equals(target, edge.target) &&
				   this.cost == edge.cost;
		}

		public override int GetHashCode()
		{
			var hashCode = -1943342112;
			hashCode = hashCode * -1521134295 + EqualityComparer<N>.Default.GetHashCode(source);
			hashCode = hashCode * -1521134295 + EqualityComparer<N>.Default.GetHashCode(target);
			hashCode = hashCode + (int)this.cost;
			return hashCode;
		}

		public GraphEdgeWithCost(N source, N target, double cost, string label)
			: base(source, target, label)
		{
			this.cost = cost;
		}

		public GraphEdgeWithCost(N source, N target, double cost)
			:base(source, target)
		{
			this.cost = cost;
		}

		public override double GetCost()
		{
			return cost;
		}

		public override void ModifyCost(double newCost)
		{
			this.cost = newCost;
		}
	}

}
