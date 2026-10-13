using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils.LocalSearchSupport
{
	public class HillClimbingSolver<T, P> where T : CandidateSolution<P> where P : LocalSearchProblem
	{
		protected Random r;
		protected T current;
		protected bool stop;
		protected int steps, stepsWithoutImprovement;
		protected double currentBestVal, currentVal;
		protected bool useFirstChoice = false;

		protected LSNullaryOperator<T, P> initializationOperator;
		protected LSUnaryOperator<T, P> modificationOperator;

		double minImprovingStep = 1d;

		public T Solve(P input, Action<T, int> onImprovementCallback = null, bool useFirstChoice = false, double minImprovingStep = 1d)
		{
			this.useFirstChoice = useFirstChoice;
			this.minImprovingStep = minImprovingStep;
			reset();
			current = initialize(input);
			currentVal = current.Evaluate();

			while (!stop)
			{
				steps++;
				goOneStep();
				currentVal = current.Evaluate();
				if (currentBestVal - currentVal > minImprovingStep)
				{
					onImprovementCallback?.Invoke(current, steps);
					currentBestVal = currentVal;
				}
			}
			//Console.WriteLine("hill climbing steps: " + steps);
			return current;
		}

		protected virtual void goOneStep()
		{
			if (!useFirstChoice)
			{
				var best = modificationOperator.GenerateNeighbourhood(this.current).Select(c => (sol: c, evaluation: c.Evaluate())).ArgMin(q => q.evaluation);
				if (currentVal - best.evaluation > minImprovingStep)
				{
					current = best.sol;
					currentVal = best.evaluation;
				}
				else
					stop = true;
			}
			else
			{
				foreach (var item in modificationOperator.GenerateNeighbourhood(this.current).Select(c => (sol: c, evaluation: c.Evaluate())))
				{
					if (currentVal - item.evaluation > 1)
					{
						current = item.sol;
						currentVal = item.evaluation;
						return;
					}
				}
				stop = true;
			}
		}

		protected virtual T initialize(P input)
		{
			return initializationOperator.Apply(input);
		}

		protected virtual void reset()
		{
			stop = false;
			steps = 0;
			stepsWithoutImprovement = 0;
			currentBestVal = double.MaxValue;
		}

		public HillClimbingSolver(Random r, LSNullaryOperator<T, P> initializationOperator, LSUnaryOperator<T, P> modificationOperator)
		{
			this.r = r;
			this.initializationOperator = initializationOperator;
			this.modificationOperator = modificationOperator;
		}

	}
}
