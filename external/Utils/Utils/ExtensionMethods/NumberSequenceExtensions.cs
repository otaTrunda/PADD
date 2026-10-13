using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Numerics;
using MathNet.Numerics;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.ExtensionMethods
{
	public static class NumberSequenceExtensions
	{
		public static double LogOfSumOfExps(this IEnumerable<double> values)
		{
			double max = values.Max();
			return max + Math.Log(values.Select(v => Math.Exp(v - max)).Sum());
		}

		public static double[] Magnitudes(this Complex[] data)
			=> data.Map(c => c.Magnitude);

		public static float[] Magnitudes(this Complex32[] data)
			=> data.Map(c => c.Magnitude);

		public static Complex32[] ToComplex32(this float[] data)
			=> data.Map(x => new Complex32(x, 0));

		public static Complex[] ToComplex(this double[] data)
			=> data.Map(x => new Complex(x, 0));

		public static int[] Range(this int count)
			=> Enumerable.Range(0, count).ToArray();

		public static double[] ToDoubles(this IList<float> data)
			=> data.Map(x => (double)x);

		public static float[] ToFloats(this IList<double> data)
			=> data.Map(x => (float)x);

		public static float[] ToFloats(this IList<int> data)
			=> data.Map(x => (float)x);

		public static double[] ToDoubles(this IList<int> data)
			=> data.Map(x => (double)x);

		public static int[] ToInts(this IList<double> data)
			=> data.Map(x => (int)x);

		public static double InfOrMin(this IEnumerable<double> numbers)
		{
			double min = double.PositiveInfinity;
			foreach (var number in numbers)
			{
				if (number < min) min = number;
			}
			return min;
		}
		public static double InfOrMax(this IEnumerable<double> numbers)
		{
			double max = double.NegativeInfinity;
			foreach (var number in numbers)
			{
				if (number > max) max = number;
			}
			return max;
		}
	}

	public static class Create
	{
		public static T[] Array<T>(this int count, Func<int, T> generator)
		{
			var res = new T[count];
			for (int i = 0; i < count; i++)
				res[i] = generator(i);
			return res;
		}
	}
}
