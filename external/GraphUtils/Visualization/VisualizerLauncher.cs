using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Msagl.Drawing;

namespace GraphUtils.Visualization
{
	/// <summary>
	/// Shows data in the PADD visualizer (an Avalonia application) running as a separate process, so that any code
	/// (including console experiments) can display graphs without depending on a GUI library.
	/// The visualizer is found by the environment variable PADD_VISUALIZER (path to PADD.Visualizer.dll), or in the build
	/// output of the Visualizer project in the repository.
	/// </summary>
	public static class VisualizerLauncher
	{
		/// <summary>
		/// Shows the graphs in the visualizer (a list of graphs on the left, the selected graph on the right).
		/// </summary>
		/// <param name="graphs">Graphs to show, with their names.</param>
		/// <param name="waitForClose">If true, waits until the visualizer window is closed (like a modal dialog).</param>
		public static void ShowGraphs(IEnumerable<(string name, Graph graph)> graphs, bool waitForClose = true)
		{
			var folder = Path.Combine(Path.GetTempPath(), "PADD.Visualizer", Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(folder);
			var lines = new List<string>();
			int i = 0;
			foreach (var (name, graph) in graphs)
			{
				var file = Path.Combine(folder, (i++).ToString());
				graph.Write(file);  // MSAGL appends the ".msagl" extension
				lines.Add(sanitize(name) + "\t" + file + ".msagl");
			}
			var listFile = Path.Combine(folder, "graphs.tsv");
			File.WriteAllLines(listFile, lines);
			Start(waitForClose, "graphs", listFile);
		}

		/// <summary>
		/// Shows a single graph in the visualizer.
		/// </summary>
		public static void ShowGraph(string name, Graph graph, bool waitForClose = true)
		{
			ShowGraphs(new[] { (name, graph) }, waitForClose);
		}

		/// <summary>
		/// Starts the visualizer with the given command-line arguments. If the visualizer can't be found, prints a message and returns.
		/// </summary>
		public static void Start(bool waitForClose, params string[] arguments)
		{
			var visualizer = findVisualizer();
			if (visualizer == null)
			{
				Console.Error.WriteLine("PADD visualizer not found: build the Visualizer project or set PADD_VISUALIZER to the path of PADD.Visualizer.dll.");
				return;
			}
			var startInfo = new ProcessStartInfo("dotnet") { UseShellExecute = false };
			startInfo.ArgumentList.Add(visualizer);
			foreach (var argument in arguments)
				startInfo.ArgumentList.Add(argument);
			var process = Process.Start(startInfo);
			if (waitForClose)
				process?.WaitForExit();
		}

		private static string sanitize(string name)
		{
			return (name ?? "graph").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
		}

		private static string findVisualizer()
		{
			var fromEnvironment = Environment.GetEnvironmentVariable("PADD_VISUALIZER");
			if (!string.IsNullOrWhiteSpace(fromEnvironment) && File.Exists(fromEnvironment))
				return fromEnvironment;

			for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
			{
				var binFolder = Path.Combine(dir.FullName, "Visualizer", "bin");
				if (!Directory.Exists(binFolder))
					continue;
				// prefer the most recently built configuration
				return Directory.EnumerateFiles(binFolder, "PADD.Visualizer.dll", SearchOption.AllDirectories)
					.OrderByDescending(File.GetLastWriteTimeUtc)
					.FirstOrDefault();
			}
			return null;
		}
	}
}
