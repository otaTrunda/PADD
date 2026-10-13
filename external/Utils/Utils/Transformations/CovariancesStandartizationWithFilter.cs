using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using Utils.Transformations;

namespace Utils.Transformations
{
	public class CovariancesStandartizationWithFilter : IInvertibleTransformationFactory, ITransformationFactory
	{
		private CovariancesStandartizationWithFilter() { }
		public static CovariancesStandartizationWithFilter Singleton = new CovariancesStandartizationWithFilter();
		IInvertibleTransformation IInvertibleTransformationFactory.Learn(Matrix<double> inputsMatrix)
		{
			ITransformationFactory normalizer = UnitCovarianceStandardization.Singleton;
			ColumnFilter inputFilter = new ColumnFilter(new List<int>());
			inputFilter = new ColumnFilterFactoryLinRes().Learn(inputsMatrix) as ColumnFilter;
			var filteredInputs = inputFilter.Transform(inputsMatrix);
			var inputsTransformation = normalizer.Learn(filteredInputs) as LinearTransformation;
			return new CompoundTransformation(inputFilter, inputsTransformation);
		}

		public IVectorTransformation Learn(Matrix<double> data)
		{
			return ((IInvertibleTransformationFactory)this).Learn(data);
		}

		public IInvertibleTransformation Learn(IEnumerable<double[]> data)
		{
			var inputsMatrix = CreateMatrix.DenseOfRowArrays(data);
			return (IInvertibleTransformation)Learn(inputsMatrix);
		}

		IVectorTransformation ITransformationFactory.Learn(IEnumerable<double[]> data)
		{
			return Learn(data);
		}
	}
}
