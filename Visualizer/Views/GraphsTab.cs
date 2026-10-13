using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using PADD.Visualizer.Controls;
using DrawingGraph = Microsoft.Msagl.Drawing.Graph;

namespace PADD.Visualizer.Views
{
	/// <summary>
	/// Shows graphs saved by other programs (GraphUtils.Visualization.VisualizerLauncher): the loaded file lists the graphs,
	/// one per line as "name TAB path of the .msagl file". A single .msagl file can be loaded as well.
	/// </summary>
	public class GraphsTab : DockPanel, IProblemTab
	{
		readonly FileBar fileBar;
		readonly GraphBrowser browser;

		public event Action Shown;

		public GraphsTab()
		{
			fileBar = new FileBar("List of graphs (.tsv) or a graph file (.msagl)", ".tsv", ".msagl");
			browser = new GraphBrowser();
			DockPanel.SetDock(fileBar, Dock.Top);
			Children.Add(fileBar);
			Children.Add(browser);

			fileBar.LoadRequested += loadAsync;
			browser.GraphShown += () => Shown?.Invoke();
		}

		public void selectItem(int index) => browser.select(index);

		public async Task loadAsync(string path)
		{
			fileBar.Path = path;
			browser.clear();
			try
			{
				var entries = Path.GetExtension(path) == ".msagl"
					? new[] { (name: Path.GetFileNameWithoutExtension(path), file: path) }
					: File.ReadAllLines(path).Where(line => line.Contains('\t'))
						.Select(line => (name: line.Substring(0, line.IndexOf('\t')), file: line.Substring(line.IndexOf('\t') + 1)))
						.ToArray();
				fileBar.setStatus($"{entries.Length} graph(s)");
				browser.setGraphs(entries.Select(e => e.name).ToList(), i => DrawingGraph.Read(entries[i].file));
			}
			catch (Exception ex)
			{
				fileBar.setStatus("Error: " + ex.Message);
			}
			await Task.CompletedTask;
		}
	}
}
