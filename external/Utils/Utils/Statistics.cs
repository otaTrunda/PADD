using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;
using MathNet.Numerics.Statistics;
using Utils.ExtensionMethods;

namespace Utils
{
	/// <summary>
	///		This stores sufficient statistics of numbers added by Add method.
	///		And can return statistics as Average or Standard deviation at any time.
	/// </summary>
	public class Statistics
	{
		int countNaN;
		int nMax;
		int nMin;
		public double min = double.PositiveInfinity;
		public double max = double.NegativeInfinity;
		public int Count = 0;
		public double Sum = 0;
		double sumOfSquares = 0;
		public void Add(double value)
		{
			if (double.IsNaN(value)) countNaN++;
			else
			{
				Sum += value;
				sumOfSquares += value * value;
				if (value > max)
				{
					max = value;
					nMax = 1;
				}
				else if (value == max)
					nMax++;
				if (value < min)
				{
					min = value;
					nMin = 1;
				}
				else if (value == min)
					nMin++;
				Count++;
			}
		}

		public double Average => Sum / Count;
		public double PopulationVariance => sumOfSquares / Count - Average * Average;
		public double SampleVariance => (PopulationVariance * Count)/(Count-1);
		public double PopulationStdDev => Math.Sqrt(PopulationVariance);

		public override string ToString() => 
			(countNaN != 0 ? $"NaN x{countNaN}| " : "") +
			$"{nMin}x{min} - {nMax}x{max}: {Count}*({Average} +- {PopulationStdDev}) = {Sum}".Replace("∞","inf");

		public static double estimateSlope(IList<double> data)
		{
			if (data.Count < 2) return 1;
			double avg = data.Average();
			double centerX = (data.Count - 1) / 2.0;
			var res = data.Map((y, i) => (y - avg) * (i - centerX)).Average() /
					Enumerable.Range(0, data.Count).Select(x => Math.Pow(x - centerX, 2)).Average();
			return res;					
		}

		public static double estimateNextPointByLinRes(IList<double> data)
		{
			var slope = estimateSlope(data);
			var avg = data.Average();
			var abs = avg - slope * Enumerable.Range(0, data.Count).Average();
			return slope * data.Count + abs;
		}

	}

	public static class StatisticalUtils
	{
		/// <summary>
		/// Computes correlation between set of pairs of values of two variables.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static double ComputeCorrelation(IList<(double, double)> data)
		{
			return Correlation.Pearson(data.Select(x => x.Item1), data.Select(x => x.Item2));
		}

		/// <summary>
		/// Computes correlation between set of pairs of values of two variables.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static double ComputeCorrelation(IList<double> data1, IList<double> data2)
		{
			return Correlation.Pearson(data1, data2);
		}
	}

}
