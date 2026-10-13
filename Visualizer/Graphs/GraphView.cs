using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace PADD.Visualizer.Graphs
{
	/// <summary>
	/// Draws a <see cref="LaidOutGraph"/>. Mouse wheel zooms, dragging pans, double-click fits the graph to the view.
	/// </summary>
	public class GraphView : Control
	{
		public const double FontSize = 12;
		static readonly Typeface typeface = Typeface.Default;
		static readonly IBrush background = Brushes.WhiteSmoke;

		LaidOutGraph graph;
		// cached drawing objects, created on the first render of a graph
		List<(Geometry outline, IBrush fill, IPen pen, FormattedText label, Point center)> nodeVisuals;
		List<(Geometry path, Geometry arrow, IPen pen, IBrush arrowBrush, FormattedText label, Point labelCenter)> edgeVisuals;

		double zoom = 1;
		Vector offset;
		bool fitPending;
		Point? dragStart;

		public LaidOutGraph Graph
		{
			get => graph;
			set
			{
				graph = value;
				nodeVisuals = null;
				edgeVisuals = null;
				fitPending = true;
				InvalidateVisual();
			}
		}

		public GraphView()
		{
			ClipToBounds = true;
			Focusable = true;
		}

		public static FormattedText createText(string text, IBrush brush = null)
		{
			var result = new FormattedText(text ?? "", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, brush ?? Brushes.Black);
			// centering of multi-line text only works within a given width
			result.MaxTextWidth = Math.Ceiling(result.WidthIncludingTrailingWhitespace) + 1;
			result.TextAlignment = TextAlignment.Center;
			return result;
		}

		/// <summary>Measures a label the same way it will be drawn. Must be called on the UI thread.</summary>
		public static Size measureText(string text)
		{
			var t = createText(text);
			return new Size(t.Width, t.Height);
		}

		public void fitToView()
		{
			computeFit();
			InvalidateVisual();
		}

		/// <summary>Sets zoom and offset so that the whole graph is visible (doesn't request a redraw).</summary>
		void computeFit()
		{
			if (graph == null || Bounds.Width <= 0 || Bounds.Height <= 0)
				return;
			const double margin = 20;
			var b = graph.bounds;
			zoom = Math.Min((Bounds.Width - 2 * margin) / Math.Max(b.Width, 1), (Bounds.Height - 2 * margin) / Math.Max(b.Height, 1));
			zoom = Math.Min(zoom, 2);
			offset = new Vector(Bounds.Width / 2 - (b.X + b.Width / 2) * zoom, Bounds.Height / 2 - (b.Y + b.Height / 2) * zoom);
			fitPending = false;
		}

		static Geometry polyline(IList<Point> points, bool closed)
		{
			if (points.Count == 0)
				return null;
			var geometry = new StreamGeometry();
			using (var ctx = geometry.Open())
			{
				ctx.BeginFigure(points[0], closed);
				for (int i = 1; i < points.Count; i++)
					ctx.LineTo(points[i]);
				ctx.EndFigure(closed);
			}
			return geometry;
		}

		static Geometry arrowhead(Point from, Point tip)
		{
			var dir = tip - from;
			double length = Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y);
			if (length < 1e-6)
				return null;
			dir /= length;
			if (length < 6)	//arrowhead space was not reserved by the layout, use a fixed size
			{
				length = 8;
				from = tip - dir * length;
			}
			var normal = new Vector(-dir.Y, dir.X) * (length * 0.4);
			return polyline(new[] { tip, from + normal, from - normal }, true);
		}

		void createVisuals()
		{
			nodeVisuals = new List<(Geometry, IBrush, IPen, FormattedText, Point)>();
			foreach (var n in graph.nodes)
			{
				var pen = new Pen(new SolidColorBrush(n.border), n.borderWidth);
				// dark fills (e.g. the red and green nodes of the object graph) get a white label
				double luminance = (0.299 * n.fill.R + 0.587 * n.fill.G + 0.114 * n.fill.B) / 255;
				var textBrush = luminance < 0.5 ? Brushes.White : Brushes.Black;
				nodeVisuals.Add((polyline(n.outline, true), new SolidColorBrush(n.fill), pen, createText(n.label, textBrush), n.center));
			}
			edgeVisuals = new List<(Geometry, Geometry, IPen, IBrush, FormattedText, Point)>();
			foreach (var e in graph.edges)
			{
				var brush = new SolidColorBrush(e.color);
				var label = string.IsNullOrEmpty(e.label) ? null : createText(e.label, brush);
				edgeVisuals.Add((polyline(e.path, false), arrowhead(e.arrowBase, e.arrowTip), new Pen(brush, 1), brush, label, e.labelCenter));
			}
		}

		public override void Render(DrawingContext context)
		{
			context.FillRectangle(background, new Rect(Bounds.Size));
			if (graph == null)
				return;
			if (fitPending)
				computeFit();
			if (nodeVisuals == null)
				createVisuals();

			using (context.PushTransform(Matrix.CreateScale(zoom, zoom) * Matrix.CreateTranslation(offset)))
			{
				foreach (var e in edgeVisuals)
				{
					if (e.path != null)
						context.DrawGeometry(null, e.pen, e.path);
					if (e.arrow != null)
						context.DrawGeometry(e.arrowBrush, null, e.arrow);
					if (e.label != null)
						context.DrawText(e.label, e.labelCenter - new Vector(e.label.Width / 2, e.label.Height / 2));
				}
				foreach (var n in nodeVisuals)
				{
					if (n.outline != null)
						context.DrawGeometry(n.fill, n.pen, n.outline);
					context.DrawText(n.label, n.center - new Vector(n.label.Width / 2, n.label.Height / 2));
				}
			}
		}

		protected override void OnSizeChanged(SizeChangedEventArgs e)
		{
			base.OnSizeChanged(e);
			if (fitPending)
				InvalidateVisual();
		}

		protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
		{
			base.OnPointerWheelChanged(e);
			var mouse = e.GetPosition(this);
			double factor = Math.Pow(1.15, e.Delta.Y);
			// keep the point under the cursor in place
			offset = (Vector)mouse - ((Vector)mouse - offset) * factor;
			zoom *= factor;
			InvalidateVisual();
			e.Handled = true;
		}

		protected override void OnPointerPressed(PointerPressedEventArgs e)
		{
			base.OnPointerPressed(e);
			if (e.ClickCount == 2)
			{
				fitToView();
				return;
			}
			dragStart = e.GetPosition(this);
			e.Pointer.Capture(this);
		}

		protected override void OnPointerMoved(PointerEventArgs e)
		{
			base.OnPointerMoved(e);
			if (dragStart == null)
				return;
			var pos = e.GetPosition(this);
			offset += pos - dragStart.Value;
			dragStart = pos;
			InvalidateVisual();
		}

		protected override void OnPointerReleased(PointerReleasedEventArgs e)
		{
			base.OnPointerReleased(e);
			dragStart = null;
			e.Pointer.Capture(null);
		}
	}
}
