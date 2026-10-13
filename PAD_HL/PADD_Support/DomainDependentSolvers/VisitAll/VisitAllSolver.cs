using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TSP;
using PAD.Planner.SAS;

namespace PADD.DomainDependentSolvers.VisitAll
{
	public class VisitAllSolver : DomainDependentSolver
	{
		protected VisitAllDomain dom;
		public VisitAllDomain domain => dom;

		/// <summary>
		/// States along the plan found by the last <see cref="Search"/> call (for visualization).
		/// </summary>
		public List<VisitAllState> getPlanStates()
		{
			return plan?.Select(s => new VisitAllState(s, dom)).ToList();
		}
		double previousBest = double.MaxValue;
		int withoutImprovement = 0;
		bool drawNonimproving = false;
		bool drawTSPPlan = false;
		protected List<IState> plan;

		public override double Search(bool quiet = false)
		{
			TSPSolver solver = new GreedyImprovedSolver();
			var tspinp = new VisitAllState((IState)this.sasProblem.GetInitialState(), dom).toTSP();
			var solution = solver.solveStartPoint(tspinp.input, tspinp.position);
			plan = dom.transformToPlan((TSPSolutionPath)solution);
			if (drawTSPPlan)
			{
				drawPlan(plan);
			}

			VisitAllGoalDistanceCalculator c = new VisitAllGoalDistanceCalculator();
			var state = new VisitAllState((IState)this.sasProblem.GetInitialState(), dom);
			double dist = c.computeDistance(state);

			if (dist < previousBest)
			{
				previousBest = dist;
				withoutImprovement = 0;
			}
			else withoutImprovement++;

			if (drawNonimproving && withoutImprovement >= 8)
			{
				drawPlan(new List<IState>() { (IState)this.sasProblem.GetInitialState() });
			}
			return plan.Count() - 1;
			return c.computeDistance(state);
		}

		protected override void init()
		{
			previousBest = int.MaxValue;
			withoutImprovement = 0;
			VisitAllNode.resetIDCounter();

			dom = new VisitAllDomain(this, sasProblem);
			//vis.draw(new VisitAllState((IState)sasProblem.GetInitialState(), dom));
		}

		/// <summary>
		/// Shows the states in the PADD visualizer (as an animation on the grid) and waits until its window is closed.
		/// </summary>
		public void drawPlan(List<IState> states)
		{
			var statesFile = System.IO.Path.GetTempFileName();
			System.IO.File.WriteAllLines(statesFile, states.Select(state => string.Join(" ", ((IState)state).GetAllValues())));
			GraphUtils.Visualization.VisualizerLauncher.Start(true, "visitall", sasProblem.GetInputFilePath(), "--states", statesFile);
		}

		public override List<string> getPDDLPlan()
		{
			List<string> result = new List<string>();
			int previousPos = new VisitAllState(plan[0], dom).position;
			for (int i = 1; i < plan.Count; i++)
			{
				var currentState = new VisitAllState(plan[i], dom);
				var pos = currentState.position;
				result.Add("(move " + dom.nodes[previousPos].originalName + " " + dom.nodes[pos].originalName + ")");
				previousPos = pos;
			}
			return result;
		}
	}
}
