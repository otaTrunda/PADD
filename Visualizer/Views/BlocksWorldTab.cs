using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using PADD.DomainDependentSolvers.BlocksWorld;
using PADD.Visualizer.Controls;
using PADD.Visualizer.Domains;

namespace PADD.Visualizer.Views
{
	/// <summary>
	/// Runs the domain-dependent blocks-world solver and shows the states it goes through.
	/// </summary>
	public class BlocksWorldTab : DockPanel, IProblemTab
	{
		readonly FileBar fileBar;
		readonly StepperBar stepper;
		readonly BlocksWorldView view;
		List<BlocksWorldSnapshot> states;

		public event Action Shown;

		public BlocksWorldTab()
		{
			fileBar = new FileBar("Blocksworld problem in SAS+ (.sas)", ".sas");
			stepper = new StepperBar(TimeSpan.FromMilliseconds(500));
			view = new BlocksWorldView();
			var legend = new TextBlock()
			{
				Text = "Green = block is correctly placed, red = not.  Block label: name(ID) and [ID of the block that should be below it in the goal].",
				Margin = new Avalonia.Thickness(6, 0),
				Foreground = Avalonia.Media.Brushes.Gray
			};
			DockPanel.SetDock(fileBar, Dock.Top);
			DockPanel.SetDock(stepper, Dock.Bottom);
			DockPanel.SetDock(legend, Dock.Bottom);
			Children.Add(fileBar);
			Children.Add(stepper);
			Children.Add(legend);
			Children.Add(view);

			fileBar.LoadRequested += loadAsync;
			stepper.StepChanged += i => view.Snapshot = states?[i];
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
				var (recordedStates, planLength) = await Task.Run(() =>
				{
					var solver = new BlocksWorldSolver() { recordStates = true };
					solver.SetProblem(new PAD.Planner.SAS.Problem(path, false));
					var length = solver.Search(quiet: true);
					return (solver.recordedStates, length);
				});

				states = recordedStates;
				view.setSceneSize(states.Max(s => s.towers.Count), states.Max(s => s.towers.Select(t => t.Count).DefaultIfEmpty(0).Max()));
				stepper.describeStep = i => $"actions so far: {states[i].actionsCount}";
				stepper.reset(states.Count);
				fileBar.setStatus($"{Path.GetFileName(path)}: plan length {planLength}, {states.Count} recorded states");
				Shown?.Invoke();
			}
			catch (Exception ex)
			{
				fileBar.setStatus("Error (is this a Blocksworld problem?): " + ex.Message);
			}
		}
	}
}
