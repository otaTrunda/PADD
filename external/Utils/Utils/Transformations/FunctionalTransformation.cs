using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using Utils;
using Utils.MachineLearning;

namespace Utils.Transformations
{
	[Serializable]
	[KnownType(typeof(FunctionalTransformation))]
	
	class FunctionalTransformation : IInvertibleTransformation
	{
		TargetTransformationType targetTransformationType;
		public FunctionalTransformation(TargetTransformationType targetTransformationType)
		{
			this.targetTransformationType = targetTransformationType;
		}

		public Vector<double> ReverseTransform(Vector<double> image)
		{
			return CreateVector.DenseOfArray(
				TargetTransformationTypeHelper.ReverseTransform(image.AsArray(), targetTransformationType)
			);
		}

		public Matrix<double> ReverseTransform(Matrix<double> images)
		{
			var rows = new List<Vector<double>>();
			for (int i = 0; i < images.RowCount; i++)
			{
				rows.Add(ReverseTransform(images.Row(i)));
			}
			return CreateMatrix.DenseOfRowVectors(rows);
		}

		public IEnumerable<double[]> Transform(IEnumerable<double[]> originalData)
		{
			foreach (var targets in originalData)
			{
				yield return TargetTransformationTypeHelper.Transform(targets, targetTransformationType);
			}
		}

		public Matrix<double> Transform(Matrix<double> originalMatrix)
		{
			return CreateMatrix.DenseOfRowArrays(Transform(originalMatrix.ToRowArrays()));
		}

		public static FunctionalTransformation ReadFromStream(BinaryReader reader, bool typeIsChecked)
		{
			if (!typeIsChecked && reader.ReadString() != typeof(CompoundTransformation).Name)
				throw new ArgumentException();
			return new FunctionalTransformation(
				TargetTransformationTypeHelper.LoadFromChar(reader.ReadChar())
			);
		}


		public void WriteToStream(BinaryWriter writer)
		{
			writer.Write(this.GetType().Name);
			writer.Write(
				TargetTransformationTypeHelper.ToChar(targetTransformationType)
			);
		}
	}

	class FunctionalTransformationFactory : IInvertibleTransformationFactory
	{
		TargetTransformationType targetTransformationType;
		public FunctionalTransformationFactory(TargetTransformationType targetTransformationType)
		{
			this.targetTransformationType = targetTransformationType;
		}

		public IInvertibleTransformation Learn(Matrix<double> data)
		{
			return new FunctionalTransformation(this.targetTransformationType);
		}

		public IInvertibleTransformation Learn(IEnumerable<double[]> data)
		{
			return new FunctionalTransformation(this.targetTransformationType);
		}

		IVectorTransformation ITransformationFactory.Learn(Matrix<double> data)
		{
			return new FunctionalTransformation(this.targetTransformationType);
		}

		IVectorTransformation ITransformationFactory.Learn(IEnumerable<double[]> data)
		{
			return new FunctionalTransformation(this.targetTransformationType);
		}
	}
}
