using System;
using System.IO;

namespace RegressionModels
{
	/// <summary>
	/// Loads saved models. By default, ONNX models (.onnx files) are loaded by <see cref="Onnx.OnnxModel"/>; other formats
	/// can be supported by replacing <see cref="Load"/>.
	/// </summary>
	public static class RegressionModelLoader
	{
		/// <summary>
		/// Function that loads a model from a file.
		/// </summary>
		public static Func<string, IRegressionModel> Load = loadDefault;

		static IRegressionModel loadDefault(string filePath)
		{
			if (string.Equals(Path.GetExtension(filePath), ".onnx", StringComparison.OrdinalIgnoreCase))
				return new Onnx.OnnxModel(filePath);
			throw new NotSupportedException($"Unsupported model file '{filePath}': only ONNX models (.onnx) are supported.");
		}
	}
}
