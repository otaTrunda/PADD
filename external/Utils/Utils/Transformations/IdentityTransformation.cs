using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using UtilsNetStandard.ExtensionMethods;
using System.IO;
using System.Runtime.Serialization;

namespace Utils.Transformations
{
	[Serializable]
	[KnownType(typeof(IdentityTransformation))]
	class IdentityTransformation : IInvertibleTransformation, IVectorTransformation
	{
		private int dim;
		public IdentityTransformation(int dim)
		{
			this.dim = dim;
		}
		public IEnumerable<double[]> Transform(IEnumerable<double[]> originalData)
		{
			foreach (var record in originalData)
				yield return record.ToArray();
		}
		public Vector<double> ReverseTransform(Vector<double> image)
		{
			return image;
		}

		public Matrix<double> ReverseTransform(Matrix<double> images)
		{
			return images;
		}

		public Matrix<double> Transform(Matrix<double> originalMatrix)
		{
			return originalMatrix;
		}

		public static IdentityTransformation ReadFromStream(BinaryReader reader, bool typeIsChecked)
		{
			if (!typeIsChecked && reader.ReadString() != typeof(IdentityTransformation).Name)
				throw new ArgumentException();
			return new IdentityTransformation(
				reader.ReadInt32()
			);
		}
		public void WriteToStream(BinaryWriter writer)
		{
			writer.Write(this.GetType().Name);
			writer.Write(dim);
		}
	}
}
