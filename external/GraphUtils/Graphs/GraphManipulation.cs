using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Msagl.Drawing;
using Color = Microsoft.Msagl.Drawing.Color;

namespace GraphUtils.Graphs
{
	public static class GraphManipulation
	{
		/// <summary>
		/// Puts several graphs into the same one. Useful for drawing multiple graphs at once.
		/// </summary>
		/// <param name="g1"></param>
		/// <param name=""></param>
		/// <param name=""></param>
		/// <returns></returns>
		public static Graph mergeGraphs(List<Graph> graphs, bool addSpecialVertex = true)
		{
			Graph res = new Graph();
			for (int i = 0; i < graphs.Count; i++)
			{
				addGraph(graphs[i], res, "_" + i, addSpecialVertex);
			}
			return res;
		}

		/// <summary>
		/// Puts several graphs into the same one. Useful for drawing multiple graphs at once. Adds a special vertex to each graph that indicates its number
		/// </summary>
		/// <param name="g1"></param>
		/// <param name=""></param>
		/// <param name=""></param>
		/// <returns></returns>
		public static Graph mergeGraphs(List<(Graph g, int number)> graphs, bool addSpecialVertex = true)
		{
			Graph res = new Graph();
			for (int i = 0; i < graphs.Count; i++)
			{
				addGraph(graphs[i].g, res, "_" + graphs[i].number, addSpecialVertex);
			}
			return res;
		}

		/// <summary>
		/// Adds one graph into another
		/// </summary>
		/// <param name="toAdd"></param>
		/// <param name="whereToAdd"></param>
		public static void addGraph(Graph toAdd, Graph whereToAdd, string nodesSuffix, bool addSpecialVertex = true)
		{
			foreach (var item in toAdd.Nodes)
			{
				var n = whereToAdd.AddNode(item.Id + nodesSuffix);
				n.Attr = item.Attr;
				n.LabelText = item.LabelText + nodesSuffix;
			}

			foreach (var edge in toAdd.Edges)
			{
				var e = whereToAdd.AddEdge(edge.Source + nodesSuffix, edge.Target + nodesSuffix);
				e.Attr = edge.Attr;
				e.LabelText = edge.LabelText;
			}

			if (addSpecialVertex)
			{
				var n = whereToAdd.AddNode(nodesSuffix);
				n.Attr.FillColor = Color.AliceBlue;
				foreach (var item in toAdd.Nodes)
				{
					var e = whereToAdd.AddEdge(item.Id + nodesSuffix, n.Id);
					e.Attr.Color = Color.AliceBlue;
				}
			}
		}

		public static void visualize(this Graph g)
		{
			UtilsMethods.GraphAsDialog("Graph", g);
		}
	}

}
