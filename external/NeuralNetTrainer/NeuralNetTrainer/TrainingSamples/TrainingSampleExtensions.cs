using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BrightWire.Models;
using Utils.Transformations;
using Utils.ExtensionMethods;
using Utils.MachineLearning;

namespace NeuralNetTrainer
{
	static class TrainingSampleExtensions
	{
		/// <summary>
		/// Returns this sample as a tuple - the first part is a 2D matrix of floats that is created by reshaping the inputs to a specified width, the second part is the targets vector.
		/// This representation is used by convolutional networks.
		/// </summary>
		/// <param name="newWidth"></param>
		/// <returns></returns>
		public static (BrightWire.Models.FloatTensor Tensor, FloatVector Label) Reshape(this TrainingSample sample, int newWidth, int newHeight)
		{
			if (sample.originalWidth == -1)   //the sample is flat
				return (
					toTensor(sample.inputs.ToFloats(), newWidth, newHeight),
					new FloatVector() { Data = sample.targets.ToFloats() }
				);
			else    //the sample has some shape on its own. In this case, the shape is preserved and each line is either padded with zeros (if new width is larget than the original) or truncated (otherwise)
			{
				return (
					toTensorWithShape(sample.inputs, newWidth, newHeight, sample.originalWidth, sample.originalHeight),
					new FloatVector() { Data = sample.targets.ToFloats() }
				);
			}

		}

		public static FloatTensor toTensor(float[] data, int width, int height)
		{
			var rows = new List<FloatVector>();
			for (var y = 0; y < height; y++)
			{
				var row = new float[width];
				for (var x = 0; x < width; x++)
					row[x] = data.Length > (y * width) + x ? data[(y * width) + x] : 0;
				rows.Add(new FloatVector { Data = row });
			}
			var tensor = new FloatTensor
			{
				Matrix = new[] { FloatMatrix.Create(rows.ToArray()) }
			};
			return tensor;
		}

		public static FloatTensor toTensorWithShape(double[] data, int newWidth, int newHeight, int originalWidth, int originalHeight)
		{
			float[,] shapedData = data.ToFloats().Reshape(originalWidth);
			if (shapedData.GetLength(0) != originalHeight)
				throw new ArgumentException();

			var rows = new List<FloatVector>();
			for (var y = 0; y < newHeight; y++)
			{
				var row = new float[newWidth];
				for (var x = 0; x < newWidth; x++)
					row[x] = (x < originalWidth && y < originalHeight) ? shapedData[y, x] : 0f;
				rows.Add(new FloatVector { Data = row });
			}
			var tensor = new FloatTensor
			{
				Matrix = new[] { FloatMatrix.Create(rows.ToArray()) }
			};
			return tensor;
		}
	}
}
