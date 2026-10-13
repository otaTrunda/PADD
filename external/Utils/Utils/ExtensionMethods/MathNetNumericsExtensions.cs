using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using Utils;

namespace Utils.ExtensionMethods
{
	public static class MathNetNumericsExtensions
	{
		/// <summary>
		/// Transforms the matrix into a form such that you can "AddWatch" on this and copy it to excel easilly.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static List<string> ToStringRows<T>(this Matrix<T> source)
			where T : struct, IFormattable, IEquatable<T>
		{
			return Enumerable.Range(0, source.RowCount).Select(i => string.Join(" ", source.Row(i))).ToList();
		}

		/// <summary>
		///		
		/// </summary>
		/// <param name="vec"></param>
		/// <returns></returns>
		public static double Std(this Vector<double> vec)
		{
			var centered = vec - vec.Average();
			return Math.Sqrt((centered * centered) / centered.Count);
		}

		public static Vector<double> StandardizeIfPossible(this Vector<double> vec)
		{
			var centered = vec - vec.Average();
			double sumSq = centered * centered;
			if (sumSq == 0) return centered;
			return centered / Math.Sqrt(sumSq / centered.Count);
		}

		/// <summary>
		///		Returns array containing the contents of vector.
		///		If the vector is internaly represented as array it returns the array if not, new array is created.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="vector"></param>
		/// <returns></returns>
		public static T[] SafeAsArray<T>(this Vector<T> vector)
			where T : struct, IFormattable, IEquatable<T>
		{
			T[] array = vector.AsArray();
			if (array == null)
				array = vector.ToArray();
			return array;
		}

		/// <summary>
		///		Computes average of specified vectors.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static Vector<double> Average(this IEnumerable<Vector<double>> data)
		{
			Vector<double> sum = null;
			int count = 0;
			foreach (var item in data)
			{
				if (sum == null) sum = item;
				else sum += item;
				count++;
			}
			return sum / count;
		}
		/// <summary>
		///		Computes average of specified matrices.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static Matrix<double> Average(this IEnumerable<Matrix<double>> data)
		{
			Matrix<double> sum = null;
			int count = 0;
			foreach (var item in data)
			{
				if (sum == null) sum = item;
				else sum += item;
				count++;
			}
			return sum / count;
		}
	
	}
}
