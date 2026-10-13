using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using PADD.DomainDependentSolvers.Zenotravel;
using PADD.Visualizer.Controls;

namespace PADD.Visualizer.Views
{
	/// <summary>
	/// Delivery graph of a Zenotravel problem for each plane: edges are the travels persons want, labeled by the number of persons;
	/// the plane's own destination is blue.
	/// </summary>
	public class ZenotravelTab : DockPanel, IProblemTab
	{
		readonly FileBar fileBar;
		readonly GraphBrowser browser;

		public event Action Shown;

		public ZenotravelTab()
		{
			fileBar = new FileBar("Zenotravel problem in SAS+ (.sas)", ".sas");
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
			fileBar.setStatus("Loading the problem...");
			browser.clear();
			try
			{
				var problem = await Task.Run(() => ZenoTravelProblem.loadFromSAS(new PAD.Planner.SAS.Problem(path, false)));
				var planes = problem.planesByIDs.Values.OrderBy(p => p.ID).ToList();
				var persons = problem.personsByIDs.Values.ToList();
				var names = planes.Select(p => $"Plane {p.ID} (at {p.location}" + (p.isDestinationSet ? $", goal {p.destination})" : ")")).ToList();

				fileBar.setStatus($"{Path.GetFileName(path)}: {planes.Count} planes, {persons.Count} persons to deliver (persons with the same route are merged)");
				browser.setGraphs(names, i => new ZenotravelSingleGreedySolver().getDeliveryGraph(persons, planes[i]));
			}
			catch (Exception ex)
			{
				fileBar.setStatus("Error (is this a Zenotravel problem?): " + ex.Message);
			}
		}
	}
}
