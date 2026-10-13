using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using System.IO;

namespace Utils.ExtensionMethods
{
	public static class StreamWriterExtensions
	{
		/// <summary>
		/// Writes the given array with some writter. Writes element one-by-one using ToString() on them, separates them by given string. The separator is not written after the last element.
		/// This is faster than string.Join()
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="writter"></param>
		/// <param name="data"></param>
		/// <param name="delimiter"></param>
		public static void WriteData<T>(this System.IO.StreamWriter writter, T[] data, string delimiter)
		{
			if (data == null || data.Length == 0)
				return;
			for (int i = 0; i < data.Length - 1; i++)
			{
				writter.Write(data[i].ToString());
				writter.Write(delimiter);
			}
			writter.Write(data[data.Length - 1].ToString());
		}

		/// <summary>
		///		Reads vector from BinaryReader.
		/// </summary>
		/// <param name="reader"></param>
		/// <returns></returns>
		public static Vector<double> ReadVector(this BinaryReader reader)
		{
			int count = reader.ReadInt32();
			return CreateVector.DenseOfEnumerable(
				count.Range().Select(_ => reader.ReadDouble())
			);
		}

		/// <summary>
		///		Writes vector to BinaryWriter
		/// </summary>
		/// <param name="writer"></param>
		/// <param name="vector"></param>
		public static void Write(this BinaryWriter writer, Vector<double> vector)
		{
			writer.Write(vector.Count);
			foreach (double d in vector)
			{
				writer.Write(d);
			}
		}

		/// <summary>
		///		Reads matrix from BinaryReader
		/// </summary>
		/// <param name="reader"></param>
		/// <returns></returns>
		public static Matrix<double> ReadMatrix(this BinaryReader reader)
		{
			int rowCount = reader.ReadInt32();
			int columnCount = reader.ReadInt32();
			return CreateMatrix.DenseOfRows<double>(
				Enumerable.Range(0,rowCount).Select(_ =>
					columnCount.Range().Select(__ => reader.ReadDouble())
				)
			);
		}

		/// <summary>
		///		Writes matrix to BinaryWriter
		/// </summary>
		/// <param name="writer"></param>
		/// <param name="matrix"></param>
		public static void Write(this BinaryWriter writer, Matrix<double> matrix)
		{
			writer.Write(matrix.RowCount);
			writer.Write(matrix.ColumnCount);
			foreach (double d in matrix.ToRowMajorArray())
			{
				writer.Write(d);
			}
		}

		/// <summary>
		///		Reads list of ints from BinaryReader.
		/// </summary>
		/// <param name="reader"></param>
		/// <returns></returns>
		public static List<int> ReadIntList(this BinaryReader reader)
		{
			int count = reader.ReadInt32();
			return Enumerable.Range(0, count).Select(_ =>
				reader.ReadInt32()
			).ToList();
		}

		/// <summary>
		///		Writes list of ints to BinaryWriter
		/// </summary>
		/// <param name="writer"></param>
		/// <param name="data"></param>
		public static void Write(this BinaryWriter writer, List<int> data)
		{
			writer.Write(data.Count);
			foreach (var item in data)
			{
				writer.Write(item);
			}
		}
	}
}
