using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;
using MathNet.Numerics;
using MathNet.Numerics.LinearAlgebra;

namespace UtilsNetStandard
{
	public enum VectorNormalizationType
	{
		none,
		zeroMean,
		multiplicative,
		multiplicative_ZeroMean,
		unitDeviationFromZero,
		adaptive
	}

	public enum DistanceMeasure
	{
		MAE,
		Manhattan,
		MSE,
		Pearson,
		SAD,
		SSD,
		Canberra,
		Chebyshev,
		Cosine,
		Euclidean,
		Jaccard,
		DotProduct,
		Combined,
		Fake
	}

	public static class VectorManipulation
	{
		/// <summary>
		/// Computes Euclid distance between two points in d-dimensional space.
		/// </summary>
		/// <param name="point1"></param>
		/// <param name="point2"></param>
		/// <returns></returns>
		public static double EuclidianDistance(double[] point1, double[] point2)
		{
			return Math.Sqrt(EuclidianDistanceSquared(point1, point2));
		}

		/// <summary>
		/// Computes Euclid distance between two points in d-dimensional space. Returns square of the distance.
		/// </summary>
		/// <param name="point1"></param>
		/// <param name="point2"></param>
		/// <returns></returns>
		public static double EuclidianDistanceSquared(double[] point1, double[] point2)
		{
			double sumOfSquares = 0;
			for (int i = 0; i < point1.Length; i++)
			{
				double diference = point1[i] - point2[i];
				sumOfSquares += diference * diference;
			}
			return sumOfSquares;
		}

		/// <summary>
		/// Computes Euclid distance between two points in d-dimensional space.
		/// </summary>
		/// <param name="point1"></param>
		/// <param name="point2"></param>
		/// <returns></returns>
		public static double EuclidianDistance(float[] point1, float[] point2)
		{
			return Math.Sqrt(EuclidianDistanceSquared(point1, point2));
		}

		/// <summary>
		/// Computes Euclid distance between two points in d-dimensional space. Returns square of the distance.
		/// </summary>
		/// <param name="point1"></param>
		/// <param name="point2"></param>
		/// <returns></returns>
		public static float EuclidianDistanceSquared(float[] point1, float[] point2)
		{
			float sumOfSquares = 0;
			for (int i = 0; i < point1.Length; i++)
			{
				float diference = point1[i] - point2[i];
				sumOfSquares += diference * diference;
			}
			return sumOfSquares;
		}

		public static double[] Average(List<double[]> vectors)
		{
			var sum = vectors.Aggregate((x, y) => Sum(x, y));
			return sum.Select(x => x / vectors.Count).ToArray();
		}

		/// <summary>
		/// Calculates weighted average of several vectors with the same length. Size of the <paramref name="weights"/> must be the same as the number of vectors in <paramref name="vectors"/>.
		/// </summary>
		/// <param name="vectors"></param>
		/// <param name="weights"></param>
		/// <returns></returns>
		public static double[] WeightedAverage(List<double[]> vectors, List<double> weights)
		{
			var weightsSum = weights.Sum();
			var zipped = vectors.Zip(weights);

			double[] res = new double[vectors.First().Length];

			Parallel.For(0, res.Length, i =>
			{
				res[i] = zipped.Select(q => q.Item1[i] * q.Item2).Sum() / weightsSum;
			});
			return res;
		}


		/// <summary>
		/// Returns the cosine similarity of given two vectors. It is always in [-1, 1], higher number means better similarity.
		/// </summary>
		/// <param name="vec1"></param>
		/// <param name="vec2"></param>
		/// <returns></returns>
		public static double CosineSimilarity(double[] vec1, double[] vec2)
		{
			double sumVec1Squares = 0,
				sumVec2Squares = 0,
				sumProducts = 0;

			Parallel.For(0, vec1.Length, i =>
			{
				sumVec1Squares += vec1[i] * vec1[i];
				sumVec2Squares += vec2[i] * vec2[i];
				sumProducts += vec1[i] * vec2[i];
			});

			/*
			for (int i = 0; i < vec1.Length; i++)
			{
				sumVec1Squares += vec1[i] * vec1[i];
				sumVec2Squares += vec2[i] * vec2[i];
				sumProducts += vec1[i] * vec2[i];
			}
			*/
			if (sumVec1Squares == 0 || sumVec2Squares == 0)
				return 0;
			var res = sumProducts / Math.Sqrt(sumVec1Squares * sumVec2Squares);
			return res;
		}

		/// <summary>
		/// Returns the cosine similarity of given two vectors. It is always in [-1, 1], higher number means better similarity.
		/// </summary>
		/// <param name="vec1"></param>
		/// <param name="vec2"></param>
		/// <returns></returns>
		public static double CosineSimilarity(float[] vec1, float[] vec2)
		{
			double sumVec1Squares = 0,
				sumVec2Squares = 0,
				sumProducts = 0;

			Parallel.For(0, vec1.Length, i =>
			{
				sumVec1Squares += vec1[i] * vec1[i];
				sumVec2Squares += vec2[i] * vec2[i];
				sumProducts += vec1[i] * vec2[i];
			});

			/*
			for (int i = 0; i < vec1.Length; i++)
			{
				sumVec1Squares += vec1[i] * vec1[i];
				sumVec2Squares += vec2[i] * vec2[i];
				sumProducts += vec1[i] * vec2[i];
			}
			*/
			if (sumVec1Squares == 0 && sumVec2Squares == 0 && sumProducts == 0)
				return 1;   //both vectors are zero vectors - identical
			if (sumVec1Squares == 0 || sumVec2Squares == 0)
				return 0;
			return sumProducts / Math.Sqrt(sumVec1Squares * sumVec2Squares);
		}

		static bool warningShown = false;
		public static double Scaling = double.NaN;
		private static double CompanyStdDeviation(/*Company*/object c, int nDays)
		{
			if (!warningShown)
			{
				warningShown = true;
				Console.WriteLine("I am not sure if the constant should differ between companies. I did only simple experiment which did not show anything. This should be researched more");
				// I tried scaling by 2/3, 4/9, 1, 3/2, 9/4 with no difference in quality of reconstructed series.
			}
			return Scaling;
			// Lepsi odhad jsem udelal v excelu jako prumer vzdy deset dni po adaptaci ze smerodatnych odchylek
			//return 0.16151; // Takto bude smerodatna odchylka vracenych vektoru prumerne 1.


			double pfizerScaling =
				0.016 // Denni smerodatna odhylka. Odhadnuta jako prumer (pres 20 let) z rocnich dat dennich pomeru cen.
				* Math.Sqrt(10) // U normalnich dat roste smerodatna odchylka s poctem dni
				/ 1.24787; // Simulacemi jsem zjistil, ze 10 dni dlouha normalni nahodna prochazka ma tuto smerodatnou odchylku po smichani dni.
			return pfizerScaling;
		}

		public static double[] AdaptiveNormalization(double[] input, double prevPrice, /*Company*/object company)
		{
			return input.Map(x => (x / prevPrice - 1) / CompanyStdDeviation(company, input.Length));
		}

		public static double[] AdaptiveDenormalization(double[] output, double prevPrice, /*Company*/object company)
		{
			return output.Map(y => (1 + y * CompanyStdDeviation(company, output.Length)) * prevPrice);
		}

		private static double factorial(int n)
		{
			if (n == 1 || n == 0) return 1;
			return n * factorial(n - 1);
		}

		private static double CombinedDistance(double[] vec1, double[] vec2)
		{
			int n = vec1.Length;
			double weight1 = Math.Sqrt(n) / factorial(n-1) * Math.Pow(2, n); // odmocnit
			double weight2 = 2 * Math.Pow(Math.PI, n / 2.0) / MathNet.Numerics.SpecialFunctions.Gamma(n / 2.0);
			double weight3 = Math.Pow(2, n) * n;
			weight1 = Math.Pow(weight1, 1.0 / (n - 1));
			weight2 = Math.Pow(weight2, 1.0 / (n - 1));
			weight3 = Math.Pow(weight3, 1.0 / (n - 1));
			return (GetDistance(vec1, vec2, DistanceMeasure.SAD) * weight1 + GetDistance(vec1, vec2, DistanceMeasure.Euclidean) * weight2 + GetDistance(vec1, vec2, DistanceMeasure.Chebyshev) * weight3) / 3;
			//return (GetDistance(vec1, vec2, DistanceMeasure.SAD) * 0.591945714043335 + GetDistance(vec1, vec2, DistanceMeasure.Euclidean) * 1.43313 + GetDistance(vec1, vec2, DistanceMeasure.Chebyshev) * 2.7899015879248417) / 3;
		}

		public static double GetDistance(double[] vec1, double[] vec2, DistanceMeasure dist)
		{
			switch (dist)
			{
				case DistanceMeasure.MAE:
					return MathNet.Numerics.Distance.MAE(vec1, vec2);
				case DistanceMeasure.Manhattan:
					return MathNet.Numerics.Distance.Manhattan(vec1, vec2);
				case DistanceMeasure.MSE:
					return MathNet.Numerics.Distance.MSE(vec1, vec2);
				case DistanceMeasure.Pearson:
					return MathNet.Numerics.Distance.Pearson(vec1, vec2);
				case DistanceMeasure.SAD:
					return MathNet.Numerics.Distance.SAD(vec1, vec2);
				case DistanceMeasure.SSD:
					return MathNet.Numerics.Distance.SSD(vec1, vec2);
				case DistanceMeasure.Canberra:
					return MathNet.Numerics.Distance.Canberra(vec1, vec2);
				case DistanceMeasure.Chebyshev:
					return MathNet.Numerics.Distance.Chebyshev(vec1, vec2);
				case DistanceMeasure.Cosine:
					/* Just experiment if this returns equivalent result:
					 * 
					 * Vector<double> v1 = MathNet.Numerics.LinearAlgebra.CreateVector.Dense<double>(vec1);
					Vector<double> v2 = MathNet.Numerics.LinearAlgebra.CreateVector.Dense<double>(vec2);
					double v1Length = Math.Sqrt(v1.DotProduct(v1));
					double v2Length = Math.Sqrt(v2.DotProduct(v2));
					double cos = v1.DotProduct(v2) / v1Length / v2Length;
					double res = 1 - cos;
					*/
					return MathNet.Numerics.Distance.Cosine(vec1, vec2);
				case DistanceMeasure.Euclidean:
					return MathNet.Numerics.Distance.Euclidean(vec1, vec2);
				case DistanceMeasure.Jaccard:
					return MathNet.Numerics.Distance.Jaccard(vec1, vec2);
				case DistanceMeasure.DotProduct:
					// CreateVector exists with different meaning?
					return MathNet.Numerics.LinearAlgebra.CreateVector.Dense<double>(vec1).DotProduct(MathNet.Numerics.LinearAlgebra.CreateVector.Dense<double>(vec2));
				case DistanceMeasure.Combined:
					return CombinedDistance(vec1, vec2);
				default:
					throw new NotImplementedException();
			}
		}

		/*private static Dictionary<double[], (double shift, double range)> hack = new System.Collections.Generic.Dictionary<double[], (double shift, double range)>();

		public static void AddNormalization(double[] vec, (double shift, double range) normalization)
		{
			lock (hack)
			{
				hack[vec] = normalization;
			}
		}
		public static void RemoveNormalization(double[] vec)
		{
			hack.Remove(vec);
		}*/

		public static double[] TransformVectorIgnoreAdaptive(double[] vec1, VectorNormalizationType type/*, double prevPrice*/)
		{
			if (type == VectorNormalizationType.adaptive)
				return vec1;// AdaptiveNormalization(vec1, prevPrice, null);
			else
				return
					TransformVector(vec1, type);
		}

		public static double[] TransformVector(double[] vec1, VectorNormalizationType type)
		{
			switch (type)
			{
				case VectorNormalizationType.zeroMean:
					{
						var mean = vec1.Average();
						var res = vec1.Select(q => q - mean).ToArray();
						return res;
					}
				case VectorNormalizationType.multiplicative:
					{
						var scale = Math.Sqrt(vec1.Select(x => x * x).Average());
						var res = vec1.Select(q => q / scale).ToArray();
						return res;
					}
				case VectorNormalizationType.multiplicative_ZeroMean:
					{
						var tmp = vec1.Select(q => q / vec1[0]).ToArray();
						var mean = tmp.Average();
						var res = tmp.Select(q => q - mean).ToArray();
						return res;
					}
				case VectorNormalizationType.none:
					{
						return vec1;
					}
				case VectorNormalizationType.unitDeviationFromZero:
					{
						var mean = vec1.Average();
						var stdDev = Math.Sqrt(vec1.Select(x => (x - mean) * (x - mean)).Average());
						return vec1.Select(x => (x - mean) / stdDev).ToArray();
					}
				case VectorNormalizationType.adaptive:
					throw new NotImplementedException("Adaptive normalization is special one. It uses previous data and should be done before this method is called.");
				default:
					throw new NotImplementedException();
			}
		}

		/// <summary>
		/// Returns vec1 + vec2
		/// </summary>
		/// <param name="vec1"></param>
		/// <param name="vec2"></param>
		/// <returns></returns>
		public static double[] Sum(double[] vec1, double[] vec2)
		{
			double[] result = new double[vec1.Length];
			Parallel.For(0, vec1.Length, i => result[i] = vec1[i] + vec2[i]);
			return result;
		}

		/// <summary>
		/// Returns vec1 - vec2
		/// </summary>
		/// <param name="vec1"></param>
		/// <param name="vec2"></param>
		/// <returns></returns>
		public static double[] Subtraction(double[] vec1, double[] vec2)
		{
			double[] result = new double[vec1.Length];
			Parallel.For(0, vec1.Length, i => result[i] = vec1[i] - vec2[i]);
			return result;
		}

		/// <summary>
		/// Returns vecA + vecB - vecC
		/// </summary>
		/// <param name="vecA"></param>
		/// <param name="vecB"></param>
		/// <param name="vecC"></param>
		/// <returns></returns>
		public static double[] A_plus_B_minus_C(double[] vecA, double[] vecB, double[] vecC)
		{
			double[] result = new double[vecA.Length];
			Parallel.For(0, vecA.Length, i => result[i] = vecA[i] + vecB[i] - vecC[i]);
			return result;
		}

		/// <summary>
		/// Joins the elements of the array with given delimiter ("\t" by default) and returns the resulting string.
		/// </summary>
		/// <param name="array"></param>
		/// <returns></returns>
		public static string ArrayToString(double[] array, string delimiter = "\t")
		{
			return string.Join(delimiter, array);
		}

		/// <summary>
		/// Creates new arrray of given length containing the specified value on all positions.
		/// </summary>
		/// <param name="length"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		public static double[] CreateVector(int length, double value = 0)
		{
			if (value == 0) return new double[length];
			return Enumerable.Range(0, length).Select(r => value).ToArray();
		}

		public static double[] getZeroVector(int dimension)
		{
			return new double[dimension];
		}

		/// <summary>
		/// Returns vector of length <paramref name="dimension"/> that contains all zeros but a single "one" at index <paramref name="unitPosition"/>
		/// </summary>
		/// <param name="dimension"></param>
		/// <param name="unitPosition"></param>
		/// <returns></returns>
		public static double[] GetUnitVector(int dimension, int unitPosition)
		{
			var res = new double[dimension];
			res[unitPosition] = 1;
			return res;
		}

		public static double[] SmoothAndLeaveOnlyLocalExtremes(double[] vec, int smoothingNeighbourhoodRadius = 5)
		{
			double[] res = new double[vec.Length];
			Parallel.For(0, vec.Length, i =>
			{
				var suroundingMax = getSuroundingValues(vec, i, smoothingNeighbourhoodRadius).Max();
				var suroundingMin = getSuroundingValues(vec, i, smoothingNeighbourhoodRadius).Min();

				if (vec[i] != suroundingMax && vec[i] != suroundingMin)
					res[i] = 0;
				else
					res[i] = vec[i];
			});
			return res;
		}

		private static IEnumerable<double> getSuroundingValues(double[] vec, int index, int suroundingRadius)
		{
			for (int i = suroundingRadius; i <= suroundingRadius; i++)
			{
				if (index + i >= 0 && index + i < vec.Length)
					yield return vec[index + i];
			}
		}
	}
}
