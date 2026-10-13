using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using PADD.DomainDependentSolvers.VisitAll;
using PADD.Visualizer.Controls;
using PADD.Visualizer.Domains;

namespace PADD.Visualizer.Views
{
	/// <summary>
	/// Runs the TSP-based VisitAll solver and animates the plan it found, or animates given states (<see cref="statesFile"/>).
	/// </summary>
	public class VisitAllTab : DockPanel, IProblemTab
	{
		readonly FileBar fileBar;
		readonly StepperBar stepper;
		readonly VisitAllView view;
		List<VisitAllState> states;

		/// <summary>
		/// If set, the next loaded problem is not solved; the states in this file are shown instead (one state per line, its SAS+ values
		/// separated by spaces; written by VisitAllSolver.drawPlan).
		/// </summary>
		public string statesFile;

		public event Action Shown;

		public VisitAllTab()
		{
			fileBar = new FileBar("VisitAll problem in SAS+ (.sas)", ".sas");
			stepper = new StepperBar(TimeSpan.FromMilliseconds(100));
			view = new VisitAllView();
			DockPanel.SetDock(fileBar, Dock.Top);
			DockPanel.SetDock(stepper, Dock.Bottom);
			Children.Add(fileBar);
			Children.Add(stepper);
			Children.Add(view);

			fileBar.LoadRequested += loadAsync;
			stepper.StepChanged += i => view.State = states?[i];
		}

		public void selectItem(int index)
		{
			stepper.select(index);
			Shown?.Invoke();
		}

		public async Task loadAsync(string path)
		{
			fileBar.Path = path;
			fileBar.setStatus("Solving...");
			try
			{
				var solver = new VisitAllSolver();
				var givenStates = statesFile;
				statesFile = null;
				var planStates = await Task.Run(() =>
				{
					solver.SetProblem(new PAD.Planner.SAS.Problem(path, false));
					if (givenStates != null)
						return File.ReadAllLines(givenStates).Where(line => !string.IsNullOrWhiteSpace(line))
							.Select(line => new VisitAllState(new PAD.Planner.SAS.State(line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse)), solver.domain))
							.ToList();
					solver.Search(quiet: true);
					return solver.getPlanStates();
				});

				states = planStates;
				view.Domain = solver.domain;
				int cells = solver.domain.nodes.Count;
				stepper.describeStep = i => $"visited {states[i].visited.Count(v => v)} / {cells} cells";
				stepper.reset(states.Count);
				fileBar.setStatus(givenStates != null ? $"{Path.GetFileName(path)}: {states.Count} given states" : $"{Path.GetFileName(path)}: plan length {states.Count - 1}");
				Shown?.Invoke();
			}
			catch (Exception ex)
			{
				fileBar.setStatus("Error (is this a VisitAll problem?): " + ex.Message);
			}
		}
	}
}
