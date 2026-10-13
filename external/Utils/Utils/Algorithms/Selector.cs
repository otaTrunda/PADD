using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils.Algorithms
{
	/// <summary>
	/// Performs randomized selection based on fitness
	/// </summary>
	public static class Selector
	{
		/// <summary>
		/// Fitness may be arbitrary, higher means better
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="candidates"></param>
		/// <returns></returns>
		public static T TournamentSelection<T>(List<T> candidates, Func<T, double> fitnessCriterion, Random r, int tournamentSize = 5)
		{
			var element = candidates.RandomElement(r);
			(T item, double fitness) bestElement = (element, fitnessCriterion(element));
			for (int i = 1; i < tournamentSize; i++)
			{
				element = candidates.RandomElement(r);
				var fitness = fitnessCriterion(element);
				if (fitness > bestElement.fitness)
					bestElement = (element, fitness);
			}
			return bestElement.item;
		}

		/// <summary>
		/// Fitness must be non-negative, higher means better
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="candidates"></param>
		/// <returns></returns>
		public static T RouletteWheelSelection<T>(List<T> candidates, Func<T, double> fitnessCriterion, Random r)
		{
			double fitnessSum = candidates.Sum(q => fitnessCriterion(q));
			double rand = r.NextDouble() * fitnessSum;
			double cumullativeFitness = 0d;
			foreach (var item in candidates)
			{
				cumullativeFitness += fitnessCriterion(item);
				if (rand <= cumullativeFitness)
					return item;
			}
			throw new Exception();
		}

		/// <summary>
		/// Fitness must be non-negative, higher means better
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="candidates"></param>
		/// <returns></returns>
		public static T RouletteWheelSelection<T>(List<T> candidates, Func<T, double> fitnessCriterion, Random r, double fitnessSum)
		{
			double rand = r.NextDouble() * fitnessSum;
			double cumullativeFitness = 0d;
			foreach (var item in candidates)
			{
				cumullativeFitness += fitnessCriterion(item);
				if (rand <= cumullativeFitness)
					return item;
			}
			throw new Exception();
		}

	}
}
