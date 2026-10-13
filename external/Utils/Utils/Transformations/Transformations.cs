using System;
using System.Collections.Generic;
using MathNet.Numerics.LinearAlgebra;
using System.IO;

namespace Utils.Transformations
{
	public interface IVectorTransformation
	{
		IEnumerable<double[]> Transform(IEnumerable<double[]> originalData);
		Matrix<double> Transform(Matrix<double> originalMatrix);
		void WriteToStream(BinaryWriter writer);
	}

	public interface IInvertibleTransformation : IVectorTransformation
	{
		Vector<double> ReverseTransform(Vector<double> image);
		Matrix<double> ReverseTransform(Matrix<double> images);
	}

	public interface ITransformationFactory
	{
		IVectorTransformation Learn(IEnumerable<double[]> data);
		IVectorTransformation Learn(Matrix<double> data);
	}

	public interface IInvertibleTransformationFactory : ITransformationFactory
	{
		new IInvertibleTransformation Learn(IEnumerable<double[]> data);
		new IInvertibleTransformation Learn(Matrix<double> data);
	}
}