using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Microsoft.Msagl.Core.Geometry.Curves;
using LineSegment = Microsoft.Msagl.Core.Geometry.Curves.LineSegment;
using Curve = Microsoft.Msagl.Core.Geometry.Curves.Curve;
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Layout.MDS;
using Microsoft.Msagl.Miscellaneous;
using MsaglPoint = Microsoft.Msagl.Core.Geometry.Point;
using DrawingGraph = Microsoft.Msagl.Drawing.Graph;
using DrawingColor = Microsoft.Msagl.Drawing.Color;
using DrawingShape = Microsoft.Msagl.Drawing.Shape;

namespace PADD.Visualizer.Graphs
{
	public class LaidOutNode
	{
		public string label;
		/// <summary>Closed outline of the node.</summary>
		public List<Point> outline;
		public Point center;
		public Color fill, border;
		public double borderWidth;
	}

	public class LaidOutEdge
	{
		public string label;
		public List<Point> path;
		/// <summary>Arrowhead is drawn from <see cref="arrowBase"/> to <see cref="arrowTip"/>.</summary>
		public Point arrowBase, arrowTip;
		public Point labelCenter;
		public Color color;
	}

	/// <summary>
	/// A graph with computed positions of all its parts, in screen orientation (y grows downwards).
	/// </summary>
	public class LaidOutGraph
	{
		public string title;
		public int nodesCount, edgesCount;
		public List<LaidOutNode> nodes = new List<LaidOutNode>();
		public List<LaidOutEdge> edges = new List<LaidOutEdge>();
		public Rect bounds;
	}

	/// <summary>
	/// Computes the layout of an MSAGL drawing graph (as created by the PADD code) and converts it to drawable shapes.
	/// The layout algorithm is taken from the graph (<see cref="DrawingGraph.LayoutAlgorithmSettings"/>), layered by default.
	/// </summary>
	public static class GraphLayouter
	{
		const double nodePadding = 8;

		/// <param name="measureText">Returns the size of the given label when drawn.</param>
		public static LaidOutGraph layout(DrawingGraph graph, Func<string, Size> measureText)
		{
			var gg = graph.CreateGeometryGraph();
			foreach (var dn in graph.Nodes)
			{
				var size = measureText(dn.LabelText ?? "");
				double w = size.Width + 2 * nodePadding, h = size.Height + 2 * nodePadding;
				if (dn.Attr.Shape == DrawingShape.Diamond)
				{
					w *= 1.6;   //the label has to fit inside the diamond
					h *= 1.6;
				}
				dn.GeometryNode.BoundaryCurve = Microsoft.Msagl.Drawing.NodeBoundaryCurves.GetNodeBoundaryCurve(dn, w, h);
			}
			foreach (var de in graph.Edges)
			{
				if (de.Label?.GeometryLabel == null || string.IsNullOrEmpty(de.LabelText))
					continue;
				var size = measureText(de.LabelText);
				de.Label.GeometryLabel.Width = size.Width;
				de.Label.GeometryLabel.Height = size.Height;
			}

			Microsoft.Msagl.Core.Layout.LayoutAlgorithmSettings settings;
			if (graph.LayoutAlgorithmSettings is MdsLayoutSettings)
			{
				settings = new MdsLayoutSettings();
				// curved routing around nodes creates bundles of parallel curves in dense graphs
				settings.EdgeRoutingSettings.EdgeRoutingMode = Microsoft.Msagl.Core.Routing.EdgeRoutingMode.StraightLine;
			}
			else
			{
				var sugiyama = new SugiyamaLayoutSettings();
				// with labeled edges, layers going from left to right stack the labels vertically, which is far more readable
				if (graph.Edges.Any(e => !string.IsNullOrEmpty(e.LabelText)))
					sugiyama.Transformation = PlaneTransformation.Rotation(Math.PI / 2);
				settings = sugiyama;
			}
			LayoutHelpers.CalculateLayout(gg, settings, null);

			var result = new LaidOutGraph()
			{
				title = graph.Label?.Text,
				nodesCount = graph.NodeCount,
				edgesCount = graph.EdgeCount
			};
			foreach (var dn in graph.Nodes)
			{
				result.nodes.Add(new LaidOutNode()
				{
					label = dn.LabelText,
					outline = flatten(dn.GeometryNode.BoundaryCurve),
					center = toPoint(dn.GeometryNode.Center),
					// unset fill is transparent in MSAGL; draw it white
					fill = dn.Attr.FillColor.A == 0 ? Colors.White : toColor(dn.Attr.FillColor),
					border = toColor(dn.Attr.Color),
					borderWidth = dn.Attr.Color == DrawingColor.Black ? 1 : 2.5
				});
			}
			foreach (var de in graph.Edges)
			{
				var ge = de.GeometryEdge;
				if (ge?.Curve == null)
					continue;
				var path = flatten(ge.Curve);
				var laidOut = new LaidOutEdge() { label = de.LabelText, path = path, color = toColor(de.Attr.Color) };
				var arrowhead = ge.EdgeGeometry?.TargetArrowhead;
				if (arrowhead != null)
				{
					laidOut.arrowBase = toPoint(ge.Curve.End);
					laidOut.arrowTip = toPoint(arrowhead.TipPosition);
				}
				else
				{
					//no arrowhead space was reserved, so the arrowhead overlaps the end of the curve
					laidOut.arrowTip = path[path.Count - 1];
					laidOut.arrowBase = path.Count > 1 ? path[path.Count - 2] : laidOut.arrowTip;
				}
				if (ge.Label != null)
					laidOut.labelCenter = toPoint(ge.Label.Center);
				result.edges.Add(laidOut);
			}

			var box = gg.BoundingBox;
			result.bounds = new Rect(box.Left, -box.Top, box.Width, box.Height);
			return result;
		}

		static Color toColor(DrawingColor c) => Color.FromArgb(c.A, c.R, c.G, c.B);

		/// <summary>
		/// MSAGL has y-axis pointing up; screen coordinates have it pointing down.
		/// </summary>
		static Point toPoint(MsaglPoint p) => new Point(p.X, -p.Y);

		/// <summary>
		/// Converts a curve to a polyline.
		/// </summary>
		static List<Point> flatten(ICurve curve)
		{
			var result = new List<Point>();
			flatten(curve, result);
			return result;
		}

		static void flatten(ICurve curve, List<Point> result)
		{
			switch (curve)
			{
				case Curve composite:
					foreach (var segment in composite.Segments)
						flatten(segment, result);
					break;
				case LineSegment line:
					addPoint(result, line.Start);
					addPoint(result, line.End);
					break;
				case Polyline polyline:
					foreach (var p in polyline.PolylinePoints)
						addPoint(result, p.Point);
					if (polyline.Closed)
						addPoint(result, polyline.Start);
					break;
				default:
					const int samples = 16;
					for (int i = 0; i <= samples; i++)
						addPoint(result, curve[curve.ParStart + (curve.ParEnd - curve.ParStart) * i / samples]);
					break;
			}
		}

		static void addPoint(List<Point> result, MsaglPoint p)
		{
			var point = toPoint(p);
			if (result.Count == 0 || result[result.Count - 1] != point)
				result.Add(point);
		}
	}
}
