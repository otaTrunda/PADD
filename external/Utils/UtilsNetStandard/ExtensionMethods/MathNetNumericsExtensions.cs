using System;
using System.Collections.Generic;
using System.Text;
using MathNet.Numerics.LinearAlgebra;

namespace UtilsNetStandard.ExtensionMethods
{
	public static class MathNetNumericsExtensions
	{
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
