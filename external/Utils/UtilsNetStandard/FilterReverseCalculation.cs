using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using UtilsNetStandard.ExtensionMethods;

namespace UtilsNetStandard
{
	/// <summary>
	/// Allows to calculate values of the time series given filters and their activations
	/// </summary>
	public class FilterReverseCalculation
	{
		public double maxChange = 0.1, step = 0.01;

		public List<Dictionary<int, int>> Calculate(Filter f, double activationMin, double activationMax, double initialTSValue, DistanceMeasure d, 
			VectorNormalizationType inputNormalization, VectorNormalizationType filterNormalization)
		{
			var allCandidates = getAllSequences(new List<double>() { initialTSValue }, f.filterSize - 1, this.maxChange, this.step).ToList();

			var candidatesWithActivations = allCandidates.Select(q => (q, f.computeActivitySingle(q, 1, FilterMode.forwards, inputNormalization, filterNormalization, d))).ToList();
			var range = candidatesWithActivations.GetMinMax(q => q.Item2);

			var validCandidates = allCandidates.Where(q =>
			{
				var activation = f.computeActivitySingle(q, 1, FilterMode.forwards, inputNormalization, filterNormalization, d);
				return activationMin <= activation && activation <= activationMax;
			});

			double stepSize = this.step * initialTSValue;
			List<Dictionary<int, int>> res = Enumerable.Range(0, f.filterSize).Select(q => new Dictionary<int, int>()).ToList();
			foreach (var item in validCandidates)
			{
				for (int i = 0; i < f.filterSize; i++)
				{
					var category = getCategoryByValue(initialTSValue, item[i], stepSize);
					res[i].AddModify(category, 1, (a, b) => a + b);
				}
			}
			return res;
		}

		/// <summary>
		/// Should be faster that "Calculate"
		/// </summary>
		/// <param name="f"></param>
		/// <param name="activation"></param>
		/// <param name="initialTSValue"></param>
		/// <param name="d"></param>
		/// <param name="inputNormalization"></param>
		/// <param name="filterNormalization"></param>
		/// <returns></returns>
		public List<Dictionary<int, int>> CalculateIteratively(Filter f, double activation, double initialTSValue, DistanceMeasure d, VectorNormalizationType inputNormalization, VectorNormalizationType filterNormalization)
		{
			var ranges = new HashSet<int>() { 0, }.Yield().Concat(Enumerable.Range(0, f.filterSize).Select(q => new HashSet<int>() { -1, 0, 1 })).ToList();
			Dictionary<List<int>, double> evaluatedSequences = new Dictionary<List<int>, double>(ListInt_EqualityComparer.singleton.Value);
			int maxRange = 5;
			while (true)
			{
				bool rangeChanged = false;

				var allCandidates = getAllSequencesDiscretized(new List<int>() { 0 }, ranges, f.filterSize - 1).ToList();
				var candidatesWithActivations = allCandidates.Select(q => (q, evaluateSequence(q, f, initialTSValue, step, evaluatedSequences, d, inputNormalization, filterNormalization))).ToList();
				var bestCandidates = candidatesWithActivations.OrderByDescending(q => q.Item2).Take(100).ToList();

				for (int i = 1; i < f.filterSize; i++)
				{
					var allVals = bestCandidates.Select(q => q.q[i]).HistogramOfValues();
					var withNeighbouringVals = fillInNeighbouringValues(allVals.OrderByDescending(q => q.Value).Take(maxRange).Select(q => q.Key).ToList());
					if (ranges[i].Count < withNeighbouringVals.Count || withNeighbouringVals.Any(v => !ranges[i].Contains(v)))
						rangeChanged = true;
					ranges[i] = withNeighbouringVals;
				}
				if (!rangeChanged)
				{
					List<Dictionary<int, int>> res = Enumerable.Range(0, f.filterSize).Select(q => new Dictionary<int, int>()).ToList();
					foreach (var item in bestCandidates)
					{
						for (int i = 0; i < f.filterSize; i++)
						{
							var category = item.q[i];
							res[i].AddModify(category, 1, (a, b) => a + b);
						}
					}
					return res;
				}
			}
		}

		//public List<Dictionary<int, int>> CalculateGA(Filter f, double activation, double initialTSValue, DistanceMeasure d, VectorNormalizationType inputNormalization, VectorNormalizationType filterNormalization)
		//{
		//	var stepsPerDay = (int)Math.Round(maxChange / step);
		//	var ranges = new List<(int, int)>() { (0, 0), (-stepsPerDay, stepsPerDay), (-2 * stepsPerDay, 2 * stepsPerDay), }.Concat(Enumerable.Repeat((-3 * stepsPerDay, 3 * stepsPerDay), f.filterSize - 3)).ToList();
		//	GAOptimizer.OptimizerDiscrete opt = new GAOptimizer.OptimizerDiscrete(q => Math.Abs(evaluateSequence(q, f, initialTSValue, step, null, d, inputNormalization, filterNormalization) - activation),
		//		100, ranges, new Random(), maxGenerationsWithoutImprovement: 10, announceImprovement: q => Console.WriteLine("Solution improved."));
		//	opt.selectionMethod = GAF.ParentSelectionMethod.TournamentSelection;

		//	List<Dictionary<int, int>> res = Enumerable.Range(0, f.filterSize).Select(q => new Dictionary<int, int>()).ToList();
		//	for (int iteration = 0; iteration < 10; iteration++)
		//	{
		//		opt.run(2);
		//		var candidates = opt.GetCurrentPopulation();

		//		foreach (var item in candidates)
		//		{
		//			for (int i = 0; i < f.filterSize; i++)
		//			{
		//				var category = item[i];
		//				res[i].AddModify(category, 1, (a, b) => a + b);
		//			}
		//		}
		//	}
		//	return res;
		//}


		public FilterReverseCalculation(double maxChange, double step)
		{
			this.maxChange = maxChange;
			this.step = step;
		}

		private static int getCategoryByValue(double initialVal, double curentVal, double stepSize)
		{
			return (int)Math.Round((curentVal - initialVal) / stepSize);
		}

		private static double getValueByCategory(int category, double previousVal, double stepSize)
		{
			return category * stepSize + previousVal;
		}

		private static IEnumerable<List<double>> getAllSequences(List<double> currentBuffer, int remainingValuesToAdd, double maxChange, double step)
		{
			if (remainingValuesToAdd == 0)
				yield return currentBuffer.ToList();
			else
			{
				var min = currentBuffer.Last() * (1 - maxChange);
				var max = currentBuffer.Last() * (1 + maxChange);
				var stepSize = currentBuffer.Last() * step;
				currentBuffer.Add(0);
				for (double i = min; i <= max; i += stepSize)
				{
					currentBuffer[currentBuffer.Count - 1] = i;
					foreach (var item in getAllSequences(currentBuffer, remainingValuesToAdd - 1, maxChange, step))
					{
						yield return item;
					}
				}
				currentBuffer.RemoveAt(currentBuffer.Count - 1);
			}
		}

		private static IEnumerable<List<int>> getAllSequencesDiscretized(List<int> currentBuffer, List<HashSet<int>> allowedVals, int remainingValuesToAdd)
		{
			if (remainingValuesToAdd == 0)
				yield return currentBuffer.ToList();
			else
			{
				currentBuffer.Add(0);
				foreach (var item in allowedVals[currentBuffer.Count - 1])
				{
					currentBuffer[currentBuffer.Count - 1] = item;
					foreach (var res in getAllSequencesDiscretized(currentBuffer, allowedVals, remainingValuesToAdd - 1))
					{
						yield return res;
					}
				}
				currentBuffer.RemoveAt(currentBuffer.Count - 1);
			}
		}

		private static List<double> transformDiscretizedSequenceToReal(List<int> selectedCategories, double initialVal, double step)
		{
			return selectedCategories.Select(c => getValueByCategory(c, initialVal, step * initialVal)).ToList();
		}

		/// <summary>
		/// Takes a list of values X and returns a set of values Y such that y \in Y iff \exists x \in X, |x-y| <= 1
		/// </summary>
		/// <param name="vals"></param>
		/// <returns></returns>
		private static HashSet<int> fillInNeighbouringValues(IEnumerable<int> vals)
		{
			HashSet<int> result = new HashSet<int>();
			foreach (var item in vals)
			{
				result.Add(item - 1);
				result.Add(item);
				result.Add(item + 1);
			}
			return result;
		}

		private static double evaluateSequence(List<int> sequence, Filter f, double initialTSValue, double step, Dictionary<List<int>, double> cache,
			DistanceMeasure d, VectorNormalizationType inputNormalization, VectorNormalizationType filterNormalization)
		{
			if (cache != null && cache.ContainsKey(sequence))
				return cache[sequence];
			var evaluation = f.computeActivitySingle(transformDiscretizedSequenceToReal(sequence, initialTSValue, step), 1, FilterMode.forwards, inputNormalization, filterNormalization, d);
			cache?.Add(sequence, evaluation);
			return evaluation;
		}
	}
}
