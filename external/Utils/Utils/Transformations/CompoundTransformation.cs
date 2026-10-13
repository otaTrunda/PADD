using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;

namespace Utils.Transformations
{
	/// <summary>
	///		Allows to join multiple input transformations to one chain
	/// </summary>
	[Serializable]
	[KnownType(typeof(CompoundTransformation))]
	class CompoundTransformation : IInvertibleTransformation
	{
		private IInvertibleTransformation[] transformations;
		public CompoundTransformation(params IInvertibleTransformation[] transformations)
		{
			this.transformations = transformations;
		}

		public Vector<double> ReverseTransform(Vector<double> image)
		{
			var tmp = image;
			foreach (var transformation in transformations.Reverse())
			{
				tmp = transformation.ReverseTransform(tmp);
			}
			return tmp;
		}

		public Matrix<double> ReverseTransform(Matrix<double> images)
		{
			var tmp = images;
			foreach (var transformation in transformations.Reverse())
			{
				tmp = transformation.ReverseTransform(tmp);
			}
			return tmp;
		}

		public IEnumerable<double[]> Transform(IEnumerable<double[]> originalData)
		{
			var tmp = originalData;
			foreach (var transformation in transformations)
			{
				tmp = transformation.Transform(tmp);
			}
			return tmp;
		}

		public Matrix<double> Transform(Matrix<double> originalMatrix)
		{
			var tmp = originalMatrix;
			foreach (var transformation in transformations)
			{
				tmp = transformation.Transform(tmp);
			}
			return tmp;
		}

		public static CompoundTransformation ReadFromStream(BinaryReader reader, bool typeIsChecked)
		{
			if (!typeIsChecked && reader.ReadString() != typeof(CompoundTransformation).Name)
				throw new ArgumentException();
			int count = reader.ReadInt32();
			return new CompoundTransformation(
				Enumerable.Range(0, count).Select(_ =>
					(IInvertibleTransformation)MachineLearning.DataNormalizer.ReadTransformationFromStream(reader)
				).ToArray()
			);
		}


		public void WriteToStream(BinaryWriter writer)
		{
			writer.Write(this.GetType().Name);
			writer.Write(transformations.Length);
			foreach (var transformation in transformations)
			{
				transformation.WriteToStream(writer);
			}
		}
	}

	/// <summary>
	/// Contains exactly one Functional transfor and exactly one linear transform. Can be exported as params and loaded from params.
	/// </summary>
	[Serializable]
	class TypicalTransform : IInvertibleTransformation
	{
		FunctionalTransformation ft;
		LinearTransformation lt;

		CompoundTransformation compound;

		public TypicalTransform(FunctionalTransformation ft, LinearTransformation lt)
		{
			this.ft = ft;
			this.lt = lt;

			compound = new CompoundTransformation(ft, lt);
		}

		/*public static TypicalTransform LoadFromParams((string Description, double[], List<double[]>) parms)
		{
			FunctionalTransformation ft = new FunctionalTransformation(MachineLearning.TargetTransformationTypeHelper.LoadFromChar(parms.Description[0]));
			LinearTransformation lt = LinearTransformation.LoadParams(parms);
			return new TypicalTransform(ft, lt);
		}

		public (string Description, double[], List<double[]>) ExportAsParams()
		{
			var description = ft.ExportAsParams().Description + "\n" + lt.ExportAsParams().Description;
			var rest = lt.ExportAsParams();
			return ((description, rest.Item2, rest.Item3));
		}*/

		public Vector<double> ReverseTransform(Vector<double> image)
		{
			return compound.ReverseTransform(image);
		}

		public Matrix<double> ReverseTransform(Matrix<double> images)
		{
			return compound.ReverseTransform(images);
		}

		public IEnumerable<double[]> Transform(IEnumerable<double[]> originalData)
		{
			return compound.Transform(originalData);
		}

		public Matrix<double> Transform(Matrix<double> originalMatrix)
		{
			return compound.Transform(originalMatrix);
		}

		public static TypicalTransform ReadFromStream(BinaryReader reader, bool typeIsChecked)
		{
			if (!typeIsChecked && reader.ReadString() != typeof(TypicalTransform).Name)
				throw new ArgumentException();
			return new TypicalTransform(
				FunctionalTransformation.ReadFromStream(reader, typeIsChecked: false),
				LinearTransformation.ReadFromStream(reader, typeIsChecked: false)
			);
		}

		public void WriteToStream(BinaryWriter writer)
		{
			writer.Write(this.GetType().Name);
			ft.WriteToStream(writer);
			lt.WriteToStream(writer);
		}
	}
}
