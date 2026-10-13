using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using Utils.Transformations;

namespace Utils.Transformations
{
	/// <summary>
	///		Thic class allows to learn a transformation which
	///		multiplies the input vector by a matrix such that
	///		transformed input vectors have unit covariance matrix.
	/// </summary>
	public class UnitCovarianceStandardization : IInvertibleTransformationFactory, ITransformationFactory
	{
		private UnitCovarianceStandardization() { }
		public static UnitCovarianceStandardization Singleton = new UnitCovarianceStandardization();
		private static (Vector<double>, Matrix<double>) centerAndCovariance(Matrix<double> X)
		{
			int n = X.RowCount;
			var center = X.ColumnSums() / X.RowCount;
			var centers = CreateMatrix.Dense(X.RowCount, X.ColumnCount,
				(r, c) => center[c]);
			var centeredX = X - centers;

			var Q = centeredX.TransposeThisAndMultiply(centeredX);
			var sampleCovariance = Q / (n - 1);
			return (center, sampleCovariance);
		}

		public IInvertibleTransformation Learn(Matrix<double> X)
		{
			var (center, sampleCovariance) = centerAndCovariance(X);

			var choleskyDecomposition = sampleCovariance.Cholesky();
			var LInversed = choleskyDecomposition.Factor.Inverse();

			var res = new LinearTransformation(center, LInversed)
			{
				Description = "UnitCov"
			};
			return res;
		}

		public override string ToString()
		{
			return "UnitCov";
		}

		IVectorTransformation ITransformationFactory.Learn(Matrix<double> data)
		{
			return Learn(data);
		}

		public IInvertibleTransformation Learn(IEnumerable<double[]> data)
		{
			return Learn(CreateMatrix.DenseOfRowArrays(data));
		}

		IVectorTransformation ITransformationFactory.Learn(IEnumerable<double[]> data)
		{
			return Learn(CreateMatrix.DenseOfRowArrays(data));
		}
	}
}
