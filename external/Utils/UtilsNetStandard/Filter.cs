using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using System.Linq;
using UtilsNetStandard.ExtensionMethods;

namespace UtilsNetStandard
{
	[Serializable]
	public enum FilterMode
	{
		backwards,
		middle,
		forwards
	}

	[Serializable]
	public class Filter
	{
		public IList<double> filterValues;
		[JsonIgnore]
		public int filterSize => filterValues.Count;

		private double[] MyToArray(IList<double> list)
		{
			// this method ensures that the same object is the output of ToArray method.
			// Theoreticaly saves a litle bit of computing time and memory. So it should not do any harm.

			// I though that I will need the same instance for adaptive VectorTransform to work.
			// Now it is not neccecary anymore.
			// This method can be replaced by list.ToArray() without any harm.

			var array = list as double[];
			if (array == null)
				array = list.ToArray();
			return array;
		}

		public double computeActivitySingle(IList<double> input, VectorNormalizationType inputNormalization, VectorNormalizationType filterNormalization, DistanceMeasure dist)
		{
			var normalizedInput = VectorManipulation.TransformVector(MyToArray(input), inputNormalization);
			var normalizedFilter = VectorManipulation.TransformVector(filterValues.ToArray(), filterNormalization);

			var res = VectorManipulation.GetDistance(normalizedInput, normalizedFilter, dist);
			if (double.IsNaN(res))
				res = 0d;
			return res;
		}

		/// <summary>
		/// Returns activation of the filter with given inflation on a specific interval of the serie. The interval is given by an index <paramref name="index"/> and
		/// boolean argument <paramref name="usePrevious"/>. If <paramref name="usePrevious"/> is set to true, then <paramref name="index"/> will be the LAST point of the interval,
		/// otherwise it will be the FIRST point. The size of the interval is determined by the size and inflation of the filter.
		/// </summary>
		/// <param name="target"></param>
		/// <param name="index"></param>
		/// <param name="usePrevious"></param>
		/// <param name="filterInflation"></param>
		/// <returns></returns>
		public double computeActivitySingle(IList<double> target, int index, FilterMode usage, VectorNormalizationType inputNormalization, 
			VectorNormalizationType filterNormalization, DistanceMeasure dist, double filterInflation = 1d)
		{
			double startingPos = index;
			if (usage == FilterMode.backwards)
				startingPos -= filterSize * filterInflation;
			if (usage == FilterMode.middle)
				startingPos -= (filterSize * filterInflation) / 2;
			var input = getTarget(target, (int)startingPos, filterInflation);

			return computeActivitySingle(input, inputNormalization, filterNormalization, dist);
		}

		public List<double> WhatInputWouldFilterUse(IList<double> target, int index, FilterMode usage, double filterInflation)
		{
			double startingPos = index;
			if (usage == FilterMode.backwards)
				startingPos -= filterSize * filterInflation;
			if (usage == FilterMode.middle)
				startingPos -= (filterSize * filterInflation) / 2;
			return getTarget(target, (int)startingPos, filterInflation);
		}

		[Obsolete]
		/// <summary>
		/// Returns activation of the filter with given inflation on a specific interval of the serie. The interval is given by an index <paramref name="index"/> and
		/// boolean argument <paramref name="usePrevious"/>. If <paramref name="usePrevious"/> is set to true, then <paramref name="index"/> will be the LAST point of the interval,
		/// otherwise it will be the FIRST point. The size of the interval is determined by the size and inflation of the filter.
		/// This also normalizes the input serie so that the activation of the filter can be directly compared to two different series (possible in different magnitudes)
		/// </summary>
		/// <param name="target"></param>
		/// <param name="index"></param>
		/// <param name="usePrevious"></param>
		/// <param name="filterInflation"></param>
		/// <returns></returns>
		public double computeActivitySingleNormalized(IList<double> target, int index, FilterMode usage, double filterInflation = 1d)
		{
			double startingPos = index;
			if (usage == FilterMode.backwards)
				startingPos -= filterSize * filterInflation;
			if (usage == FilterMode.middle)
				startingPos -= (filterSize * filterInflation) / 2;

			List<double> serieValues = getTarget(target, index, filterInflation).NormalizeToUnit();

			double activation = 0;
			for (int j = 0; j < filterSize; j++)
			{
				activation += serieValues[j] * filterValues[j];
			}
			return activation;
		}

		private List<double> getTarget(IList<double> input, int index, double inflation)
		{
			List<double> res = new List<double>();

			for (int j = 0; j < filterSize; j++)
			{
				double pos = index + inflation * j;
				double val = getValue(input, pos);
				res.Add(val);
			}
			return res;
		}

		public List<double> ComputeActivity(IList<double> target, double filterInflation = 1d,
			VectorNormalizationType inputNormalization = VectorNormalizationType.none,
			VectorNormalizationType filterNormalization = VectorNormalizationType.none,
			DistanceMeasure dist = DistanceMeasure.Cosine,
			FilterMode usage = FilterMode.middle)
		{
			List<double> result = new List<double>();
			for (int i = 0; i < target.Count; i++)
			{
				double startingPos = -1;
				if (usage == FilterMode.backwards)
					startingPos = i - filterSize * filterInflation;
				if (usage == FilterMode.middle)
					startingPos = i - filterSize * filterInflation / 2;
				if (usage == FilterMode.forwards)
					startingPos = i;

				List<double> input = new List<double>();

				for (int j = 0; j < filterSize; j++)
				{
					double pos = startingPos + filterInflation * j;
					double val = getValue(target, pos);
					input.Add(val);
				}

				var activation = computeActivitySingle(input, inputNormalization, filterNormalization, dist);
				result.Add(activation);
			}
			return result;
		}

		public List<(double pos, double val)> getActivityPoints(List<double> target, int startPoint, double filterInflation = 1d)
		{
			List<(double pos, double val)> result = new List<(double pos, double val)>();

			double startingPos = startPoint;
			for (int j = 0; j < filterSize; j++)
			{
				double pos = startingPos + filterInflation * j;
				double val = getValue(target, pos);
				result.Add((pos, val));
			}
			return result;
		}

		protected double getValue(IList<double> target, double position)
		{
			int transofmedPos = (int)Math.Round(position + 0.0001d);    //to prevent rounding down numbers that end with .5 (?!)

			if (transofmedPos < 0) return target[0];
			if (transofmedPos >= target.Count) return target[target.Count - 1];
			return target[transofmedPos];
		}

		public Filter(IList<double> filterValues, bool normalize = false)
		{
			this.filterValues = filterValues;
			if (normalize)
				normalizeFilter();
		}

		public Filter(List<int> filterValues, bool normalize = false)
		{
			this.filterValues = filterValues.Select(t => (double)t).ToList();
			if (normalize)
				normalizeFilter();
		}

		/// <summary>
		/// Adjusts values of the filter such that their average is zero and standard deviation is one.
		/// </summary>
		protected void normalizeFilter()
		{
			this.filterValues = filterValues.Normalize();
		}

		public void save(string filePath)
		{
			System.IO.File.WriteAllLines(filePath, filterValues.Select(v => v.ToString()));
		}

		public static Filter load(string filePath, bool normalize = false)
		{
			Filter f = new Filter(System.IO.File.ReadAllLines(filePath).Select(ff => double.Parse(ff)).ToList());
			if (normalize)
				f.normalizeFilter();
			return f;
		}

		/// <summary>
		/// Loads the filter data from a file and adjusts them such that their average is zero and standard deviation is one.
		/// </summary>
		/// <param name="filePath"></param>
		/// <returns></returns>
		public static Filter loadAndAdjust(string filePath)
		{
			return load(filePath, true);
		}

		// override object.Equals
		public override bool Equals(object obj)
		{
			//       
			// See the full list of guidelines at
			//   http://go.microsoft.com/fwlink/?LinkID=85237  
			// and also the guidance for operator== at
			//   http://go.microsoft.com/fwlink/?LinkId=85238
			//

			if (obj == null || GetType() != obj.GetType())
			{
				return false;
			}

			Filter other = (Filter)obj;
			if (this.filterSize != other.filterSize)
				return false;
			for (int i = 0; i < this.filterSize; i++)
			{
				if (this.filterValues[i] != other.filterValues[i])
					return false;
			}
			return true;
		}

		// override object.GetHashCode
		public override int GetHashCode()
		{
			int result = 0;
			unchecked
			{
				int seed = 12345677;
				int step = 3571591;
				int multiplier = -1;
				for (int i = 0; i < this.filterValues.Count; i++)
				{
					result += (int)Math.Round(filterValues[i] * seed);
					seed = (seed + step) * multiplier;
				}
			}
			return result;
		}

		public override string ToString()
		{
			return string.Join(" ", this.filterValues.Select(s => s.ToString("0.00")));
		}

		public List<(double activation, List<double> followingVals)> CalculateBackwardSimilarity(List<double> target, double filterInflation, int endIndex, int followingValsCount,
			VectorNormalizationType inputNormalization, VectorNormalizationType filterNormalization, DistanceMeasure dist)
		{
			List<(double activation, List<double> vals)> res = new List<(double activation, List<double> vals)>();

			var activation = ComputeActivity(target, filterInflation, inputNormalization, filterNormalization, dist, FilterMode.backwards);
			for (int i = 0; i < endIndex; i++)
			{
				var followingValues = new List<double>();
				for (int j = 0; j < followingValsCount; j++)
				{
					double pos = i + j;
					double val = getValue(target, pos);
					followingValues.Add(val);
				}
				res.Add((activation[i], followingValues));
			}
			return res;
		}
	}
}
