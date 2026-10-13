using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;

namespace Utils.Transformations
{
	class CompoundTransformationFactory : IInvertibleTransformationFactory
	{
		private readonly IInvertibleTransformationFactory[] transformationFactories;
		public CompoundTransformationFactory(params IInvertibleTransformationFactory[] transformations)
		{
			this.transformationFactories = transformations;
		}
		public IInvertibleTransformation Learn(IEnumerable<double[]> data)
		{
			var transformations = new List<IInvertibleTransformation>();
			foreach (var factory in transformationFactories)
			{
				var tr = factory.Learn(data);
				transformations.Add(tr);
				data = tr.Transform(data);
			}
			return new CompoundTransformation(transformations.ToArray());
		}

		public IInvertibleTransformation Learn(Matrix<double> data)
		{
			var transformations = new List<IInvertibleTransformation>();
			foreach (var factory in transformationFactories)
			{
				var tr = factory.Learn(data);
				transformations.Add(tr);
				data = tr.Transform(data);
			}
			return new CompoundTransformation(transformations.ToArray());
		}

		IVectorTransformation ITransformationFactory.Learn(IEnumerable<double[]> data)
		{
			throw new NotImplementedException();
		}

		IVectorTransformation ITransformationFactory.Learn(Matrix<double> data)
		{
			throw new NotImplementedException();
		}
	}
}
