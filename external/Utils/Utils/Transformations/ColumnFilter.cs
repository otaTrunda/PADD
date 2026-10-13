using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using System.IO;
using Utils.ExtensionMethods;

namespace Utils.Transformations
{
	/// <summary>
	///		VectorTransformation for removing specified features. It removes features that are iether constant or linearly-dependent on others.
	/// </summary>
	[Serializable]
	public class ColumnFilter : IInvertibleTransformation
	{
		readonly List<int> toBeDeleted;
		/// <summary>
		///		Creates instance of ColumnFilter for filtering columns of data matrix
		/// </summary>
		/// <param name="sortedIndexes">Indexes of columns to be removed sorted from biggest to smallest.</param>
		public ColumnFilter(List<int> toBeDeleted)
		{
			this.toBeDeleted = toBeDeleted;
		}

		private double[] Transform1(double[] originalData)
		{
			var tmp = originalData.ToList();
			foreach (int index in toBeDeleted)
			{
				tmp.RemoveAt(index);
			}
			return tmp.ToArray();
		}

		public IEnumerable<double[]> Transform(IEnumerable<double[]> originalDataSet)
		{
			if (toBeDeleted.Count == 0)
				foreach (var originalData in originalDataSet)
				{
					yield return originalData;
				}
			else	
				foreach (var originalData in originalDataSet)
				{
					yield return Transform1(originalData);
				}
		}

		public Matrix<double> Transform(Matrix<double> originalMatrix)
		{
			var tmp = originalMatrix;
			foreach (int index in toBeDeleted)
			{
				tmp = tmp.RemoveColumn(index);
			}
			return tmp;
		}

		public List<int> ExportAsParams()
		{
			return this.toBeDeleted;
		}

		public Vector<double> ReverseTransform(Vector<double> image)
		{
			throw new NotSupportedException("Column filter cannot have reverse transformation.");
		}

		public Matrix<double> ReverseTransform(Matrix<double> images)
		{
			throw new NotImplementedException();
		}

		public static ColumnFilter ReadFromStream(BinaryReader reader, bool typeIsChecked)
		{
			if (!typeIsChecked && reader.ReadString() != typeof(ColumnFilter).Name)
				throw new ArgumentException();
			return new ColumnFilter(reader.ReadIntList());
		}

		public void WriteToStream(BinaryWriter writer)
		{
			writer.Write(this.GetType().Name);
			writer.Write(toBeDeleted);
		}
	}
}
