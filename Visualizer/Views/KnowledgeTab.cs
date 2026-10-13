using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using PADD.Visualizer.Controls;
using PADD_Support.KnowledgeExtraction;

namespace PADD.Visualizer.Views
{
	/// <summary>
	/// Causal graph and domain transition graphs of a SAS+ problem, or the object graph of a PDDL problem.
	/// </summary>
	public class KnowledgeTab : DockPanel, IProblemTab
	{
		readonly FileBar fileBar;
		readonly GraphBrowser browser;

		public event Action Shown;

		public KnowledgeTab()
		{
			fileBar = new FileBar("SAS+ (.sas) or PDDL problem file (domain.pddl must be in the same folder)", ".sas", ".pddl");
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
			fileBar.setStatus("Loading and analysing the problem...");
			browser.clear();
			try
			{
				var holder = await Task.Run(() =>
				{
					if (Path.GetExtension(path) == ".sas")
						return KnowledgeHolder.compute(new PAD.Planner.SAS.Problem(path, false));

					var domain = Path.Combine(Path.GetDirectoryName(path), "domain.pddl");
					if (!File.Exists(domain))
						throw new FileNotFoundException("domain.pddl not found next to the problem file.", domain);
					return KnowledgeHolder.create(new PAD.Planner.PDDL.Problem(domain, path));
				});
				fileBar.setStatus(Path.GetFileName(path));
				browser.setGraphs(holder.getGraphNames(), i => holder.getGraph(i));
			}
			catch (Exception ex)
			{
				fileBar.setStatus("Error: " + ex.Message);
			}
		}
	}
}
