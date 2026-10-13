using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using DrawingGraph = Microsoft.Msagl.Drawing.Graph;
using PADD.Visualizer.Graphs;

namespace PADD.Visualizer.Controls
{
	/// <summary>
	/// A list of graphs on the left and the selected graph on the right. Graphs are created and laid out in the background.
	/// </summary>
	public class GraphBrowser : DockPanel
	{
		readonly ListBox list;
		readonly GraphView view;
		readonly TextBlock status;
		Func<int, DrawingGraph> graphProvider;
		int requestID = 0;

		public GraphView View => view;

		/// <summary>Raised when a graph has been laid out and shown.</summary>
		public event Action GraphShown;

		public GraphBrowser()
		{
			list = new ListBox() { Width = 200 };
			status = new TextBlock() { Margin = new Thickness(6, 2) };
			view = new GraphView();

			var left = new DockPanel();
			var help = new TextBlock()
			{
				Text = "Wheel: zoom\nDrag: pan\nDouble-click: fit",
				Margin = new Thickness(6),
				Foreground = Avalonia.Media.Brushes.Gray
			};
			DockPanel.SetDock(help, Dock.Bottom);
			left.Children.Add(help);
			left.Children.Add(list);

			DockPanel.SetDock(left, Dock.Left);
			DockPanel.SetDock(status, Dock.Bottom);
			Children.Add(left);
			Children.Add(status);
			Children.Add(new Border() { Child = view, BorderBrush = Avalonia.Media.Brushes.LightGray, BorderThickness = new Thickness(1) });

			list.SelectionChanged += async (s, e) =>
			{
				if (list.SelectedIndex >= 0)
					await showAsync(list.SelectedIndex);
			};
		}

		/// <summary>
		/// Sets the graphs to browse. <paramref name="graphProvider"/> creates the graph with the given index (it is called on a background thread).
		/// </summary>
		public void setGraphs(IList<string> names, Func<int, DrawingGraph> graphProvider)
		{
			this.graphProvider = graphProvider;
			view.Graph = null;
			list.ItemsSource = names.ToList();
			list.SelectedIndex = names.Count > 0 ? 0 : -1;
		}

		public void select(int index)
		{
			if (list.SelectedIndex == index && view.Graph != null)
				GraphShown?.Invoke();	// already shown, selecting it again doesn't raise SelectionChanged
			else
				list.SelectedIndex = index;
		}

		public void clear()
		{
			graphProvider = null;
			list.ItemsSource = null;
			view.Graph = null;
			status.Text = "";
		}

		async Task showAsync(int index)
		{
			int myRequest = ++requestID;
			var provider = graphProvider;
			status.Text = "Creating graph...";
			try
			{
				var sw = Stopwatch.StartNew();
				var graph = await Task.Run(() => provider(index));
				if (myRequest != requestID) return;

				// text measuring needs the UI thread, the layout itself runs in the background
				var sizes = new Dictionary<string, Size>();
				foreach (var label in graph.Nodes.Select(n => n.LabelText).Concat(graph.Edges.Select(e => e.LabelText)))
					if (label != null && !sizes.ContainsKey(label))
						sizes[label] = GraphView.measureText(label);

				status.Text = $"Laying out {graph.NodeCount} nodes and {graph.EdgeCount} edges...";
				var laidOut = await Task.Run(() => GraphLayouter.layout(graph, l => sizes.TryGetValue(l, out var s) ? s : default));
				if (myRequest != requestID) return;

				view.Graph = laidOut;
				var title = string.IsNullOrEmpty(graph.Label?.Text) ? list.SelectedItem as string : graph.Label.Text;
				status.Text = $"{title}: {graph.NodeCount} nodes, {graph.EdgeCount} edges (layout {sw.Elapsed.TotalSeconds:F1} s)";
				GraphShown?.Invoke();
			}
			catch (Exception ex)
			{
				if (myRequest == requestID)
					status.Text = "Error: " + ex.Message;
			}
		}
	}
}
