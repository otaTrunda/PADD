using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.Transformations
{
	public class UnitVariancesStandardization : IInvertibleTransformationFactory, ITransformationFactory
	{
		private UnitVariancesStandardization() { }
		public static UnitVariancesStandardization Singleton = new UnitVariancesStandardization();

		public IInvertibleTransformation Learn(IEnumerable<double[]> X)
		{
			double[] sums = null;
			double[] sumSq = null;
			int count = 0;
			foreach (var row in X)
			{
				if (sums == null)
				{
					sums = row.ToArray();
					sumSq = row.Select(x => x * x).ToArray();
				}
				else
				{
					for (int i = 0; i < row.Length; i++)
					{
						sums[i] += row[i];
						sumSq[i] += row[i] * row[i];
					}
				}
				count++;
			}
			var averages = sums.Select(x => x / count).ToArray();
			var sqOfAvgs = averages.Select(x => x * x);
			var avgSquares = sumSq.Select(x => x / count);
			double toSampleRatio = count / (count - 1.0);
			var reciprocalStdDeviations = avgSquares.Zip(sqOfAvgs, (avgSq, sqOfAvg) => {
				double variance = avgSq - sqOfAvg;
				variance.ThrowIfInfiniteOrNan();
				if (Math.Abs(avgSq / sqOfAvg - 1) < 1e-6)
					variance = 1;
				double sampleVariance = toSampleRatio * variance;
				return Math.Pow(sampleVariance, -1d / 2);
			}).ToArray();

			var res = new LinearTransformation(
				CreateVector.DenseOfArray(averages),
				CreateMatrix.Diagonal(reciprocalStdDeviations)
			)
			{
				Description = "standardization"
			};
			return res;
		}

		public IInvertibleTransformation Learn(Matrix<double> X)
		{
			int n = X.RowCount;
			int d = X.ColumnCount;
			var center = X.ColumnSums() / X.RowCount;
			var centers = CreateMatrix.Dense(X.RowCount, X.ColumnCount,
				(r, c) => center[c]);
			var centeredX = X - centers;

			var variances = centeredX.PointwisePower(2).ColumnSums() / (n - 1);
			variances = CreateVector.DenseOfEnumerable(variances.Select(x => Math.Abs(x) < 1e-6 ? 1 : x));

			var reciprocalStdDeviation = variances.PointwisePower(-1d / 2);
			(reciprocalStdDeviation.Sum() + center.Sum()).ThrowIfInfiniteOrNan();
			var res = new LinearTransformation(center,
				CreateMatrix.Diagonal(d, d,
					i => reciprocalStdDeviation[i]
				)
			)
			{
				Description = "standardization"
			};
			return res;
		}

		public override string ToString()
		{
			return "Std";
		}

		IVectorTransformation ITransformationFactory.Learn(Matrix<double> data)
		{
			return Learn(data);
		}

		IVectorTransformation ITransformationFactory.Learn(IEnumerable<double[]> data)
		{
			return Learn(CreateMatrix.DenseOfRowArrays(data));
		}
	}
}
