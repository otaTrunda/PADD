using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;

namespace Utils.Transformations
{
	class IdentityTransformationFactory : IInvertibleTransformationFactory, ITransformationFactory
	{
		private IdentityTransformationFactory() { }
		public static IdentityTransformationFactory Singleton = new IdentityTransformationFactory();

		public IInvertibleTransformation Learn(IEnumerable<double[]> vs)
		{
			return new IdentityTransformation(vs.First().Length);
		}

		public IVectorTransformation Learn(Matrix<double> data)
		{
			return new IdentityTransformation(data.ColumnCount);
			//return new LinearTransformation(CreateVector.Dense<double>(data.ColumnCount, 0), CreateMatrix.DenseDiagonal<double>(data.ColumnCount, 1));
		}

		IInvertibleTransformation IInvertibleTransformationFactory.Learn(Matrix<double> data)
		{
			return new IdentityTransformation(data.ColumnCount);
			//return new LinearTransformation(CreateVector.Dense<double>(data.ColumnCount, 0), CreateMatrix.DenseDiagonal<double>(data.ColumnCount, 1));
		}

		IVectorTransformation ITransformationFactory.Learn(IEnumerable<double[]> data)
		{
			return new IdentityTransformation(data.First().Length);
		}
	}
}
