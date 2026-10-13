using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using Utils.Serialization;
using Utils.ExtensionMethods;
using UtilsNetStandard.ExtensionMethods;
using System.IO;

namespace Utils.Transformations
{
	[Serializable]
	public class LinearTransformation : IInvertibleTransformation
	{
		public string Description { get; set; }
		Vector<double> subtract;
		Matrix<double> multiply;
		Matrix<double> multiplyInverse;
		public LinearTransformation(Vector<double> subtract, Matrix<double> multiply)
		{
			double checkSum = subtract.Sum() + multiply.RowSums().Sum();
			checkSum.ThrowIfInfiniteOrNan();
			this.multiply = multiply;
			this.subtract = subtract;
		}

		/*public double[] Transform(double[] originalVector)
		{
			return 
				(multiply*(CreateVector.DenseOfArray(originalVector)-subtract))
				.ToArray();
		}*/
		/// <summary>
		/// 
		/// </summary>
		/// <param name="X">Matrix nRecords*nFeatures</param>
		/// <returns></returns>
		public Matrix<double> Transform(Matrix<double> X)
		{
			var subtractRepeated = CreateMatrix.Dense(X.RowCount,
				subtract.Count, (r, c) => subtract[c]);
			return (X - subtractRepeated).TransposeAndMultiply(multiply);
		}

		public IEnumerable<double[]> Transform(IEnumerable<double[]> xs)
		{
			foreach (var x in xs)
			{
				var vx = CreateVector.Dense(x);
				yield return multiply.Multiply(vx - subtract).SafeAsArray();
			}
		}

		public Vector<double> ReverseTransform(Vector<double> image)
		{
			if (multiplyInverse == null) multiplyInverse = multiply.Inverse();
			return multiplyInverse.TransposeThisAndMultiply(image) + subtract;
		}

		public double[] ReverseTransform(double[] image)
		{
			return ReverseTransform(CreateVector.Dense(image)).SafeAsArray();
		}

		public Matrix<double> ReverseTransform(Matrix<double> images)
		{
			if (multiplyInverse == null) multiplyInverse = multiply.Inverse();
			var subtractRepeated = CreateMatrix.Dense(images.RowCount,
				subtract.Count, (r, c) => subtract[c]);
			return images.TransposeAndMultiply(multiplyInverse)
				+ subtractRepeated;
		}

		public override string ToString()
		{
			if (Description == "") return "linear transformation";
			return Description;
		}

		public void Store(string fileName)
		{
			(string Description, double[], List<double[]>) allData = (Description, subtract.ToArray(), multiply.EnumerateRows().Select(row => row.ToArray()).ToList());
			Utils.Serialization.BinarySerialization.Serialize(allData, fileName);
		}

		private LinearTransformation()
		{

		}

		public static LinearTransformation LoadParams((string Description, double[], List<double[]>) allData)
		{
			var result = new LinearTransformation
			{
				Description = allData.Description,
				subtract = CreateVector.DenseOfArray(allData.Item2),
				multiply = CreateMatrix.DenseOfRows(allData.Item3)
			};

			return result;
		}

		public static LinearTransformation Load(string file)
		{
			(string Description, double[], List<double[]>) allData = Utils.Serialization.BinarySerialization.Deserialize<(string Description, double[], List<double[]>)>(file);
			return LoadParams(allData);
		}

		public static LinearTransformation ReadFromStream(BinaryReader reader, bool typeIsChecked)
		{
			if (!typeIsChecked && reader.ReadString() != typeof(LinearTransformation).Name)
				throw new ArgumentException();
			return new LinearTransformation(
				reader.ReadVector(),
				reader.ReadMatrix()
			);
		}

		public void WriteToStream(BinaryWriter writer)
		{
			writer.Write(this.GetType().Name);
			writer.Write(subtract);
			writer.Write(multiply);
		}
	}

}
