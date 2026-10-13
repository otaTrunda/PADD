using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QuickGraph;
using System.Drawing;
using Microsoft.Msagl;
using Microsoft.Msagl.Drawing;
using Color = Microsoft.Msagl.Drawing.Color;
using Accord.Collections;

namespace GraphUtils.Graphs
{

	[Serializable]
	public class SerializableIntLabeledGraph
	{
		public List<GraphNode> nodes;
		public List<(int, int)> edges;
		//public int labelSize;

		public IntLabeledGraph ToIntLabeledGraph()
		{
			IntLabeledGraph res = new IntLabeledGraph();

			List<(int oldID, int newID)> nodeIDMap = new List<(int, int)>();
			foreach (var item in nodes)
			{
				var addedNode = res.AddNode(item.label);
				addedNode.userString = item.userString;
				//addedNode.intLabel = item.intLabel;
				nodeIDMap.Add((item.ID, addedNode.ID));
			}
			foreach (var edge in edges)
			{
				res.AddEdge(nodeIDMap.Where(q => q.oldID == edge.Item1).Single().newID, nodeIDMap.Where(q => q.oldID == edge.Item2).Single().newID);
			}
			return res;
		}

		public SerializableIntLabeledGraph(IntLabeledGraph g)
		{
			this.nodes = new List<GraphNode>(g.Vertices);
			//this.labelSize = g.labelVectorSize;
			this.edges = g.Edges.Select(q => (q.Source.ID, q.Target.ID)).ToList();
		}

		/// <summary>
		/// Constructor enforced by Json deserializer
		/// </summary>
		public SerializableIntLabeledGraph()
		{

		}
	}

	[Serializable]
	public class SerializableVectorLabeledGraph
	{
		public List<GenericNode<float[]>> nodes;
		public List<(int, int)> edges;

		public VectorLabeledGraph ToVectorLabeledGraph()
		{
			VectorLabeledGraph res = new VectorLabeledGraph();

			List<(int oldID, int newID)> nodeIDMap = new List<(int, int)>();
			foreach (var item in nodes)
			{
				var addedNode = res.AddNode(item.label);
				nodeIDMap.Add((item.ID, addedNode.ID));
			}
			foreach (var edge in edges)
			{
				res.AddEdge(nodeIDMap.Where(q => q.oldID == edge.Item1).Single().newID, nodeIDMap.Where(q => q.oldID == edge.Item2).Single().newID);
			}
			return res;
		}

		public SerializableVectorLabeledGraph(VectorLabeledGraph g)
		{
			this.nodes = new List<GenericNode<float[]>>(g.Vertices);
			this.edges = g.Edges.Select(q => (q.Source.ID, q.Target.ID)).ToList();
		}
	}

	[Serializable]
	public class SerializableGenericLabeledGraph<G, N, T> where N : GenericNode<T>, new() where G : GenericLabeledGraph<N,T>, new()
	{
		public List<N> nodes;
		public List<(int, int)> edges;
		//public int labelSize;

		public G ToGraph()
		{
			G res = new G();

			List<(int oldID, int newID)> nodeIDMap = new List<(int, int)>();
			foreach (var item in nodes)
			{
				var addedNode = res.AddNode(item.label);
				//addedNode.intLabel = item.intLabel;
				addedNode.userString = item.userString;
				nodeIDMap.Add((item.ID, addedNode.ID));
			}
			foreach (var edge in edges)
			{
				res.AddEdge(nodeIDMap.Where(q => q.oldID == edge.Item1).Single().newID, nodeIDMap.Where(q => q.oldID == edge.Item2).Single().newID);
			}
			return res;
		}

		public SerializableGenericLabeledGraph(GenericLabeledGraph<N, T> g)
		{
			this.nodes = new List<N>(g.Vertices);
			//this.labelSize = g.labelVectorSize;
			this.edges = g.Edges.Select(q => (q.Source.ID, q.Target.ID)).ToList();
		}

		/// <summary>
		/// Public constructor used by Json deserializer.
		/// </summary>
		public SerializableGenericLabeledGraph()
		{
		} 
	}
}
