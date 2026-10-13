using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;

namespace Utils.Transformations
{
	public class FeatureScale01 : IInvertibleTransformationFactory, ITransformationFactory
	{
		public IInvertibleTransformation Learn(Matrix<double> X)
		{
			int n = X.RowCount;
			int d = X.ColumnCount;
			var columns = X.ToColumnArrays();
			var center = CreateVector.DenseOfEnumerable
				(columns.Select(col => col.Min()));
			var scales = CreateVector.DenseOfEnumerable
				(columns.Select(col => 1/(col.Max() - col.Min())));
			var centers = CreateMatrix.Dense(X.RowCount, X.ColumnCount,
				(r, c) => center[c]);

			var res = new LinearTransformation(center,
				CreateMatrix.Diagonal(scales.ToArray())
			)
			{
				Description = "standardization to [0,1]"
			};
			return res;
		}

		public IInvertibleTransformation Learn(IEnumerable<double[]> data)
		{
			return Learn(CreateMatrix.DenseOfRowArrays(data));
		}

		public override string ToString()
		{
			return "Std01";
		}

		IVectorTransformation ITransformationFactory.Learn(Matrix<double> data)
		{
			return Learn(data);
		}

		IVectorTransformation ITransformationFactory.Learn(IEnumerable<double[]> data)
		{
			return Learn(data);
		}
	}
}
