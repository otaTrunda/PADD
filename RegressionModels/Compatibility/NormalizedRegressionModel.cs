using System.Collections.Generic;
using System.IO;
using Utils.MachineLearning;
using Utils.Serialization;

namespace RegressionModels
{
	/// <summary>
	/// A regression model together with the normalization of its inputs and outputs: the API used by the thesis code
	/// (originally the class Network of the BrightWire-based NeuralNetTrainer project).
	/// It wraps an <see cref="IRegressionModel"/> and a <see cref="DataNormalizer"/>.
	/// </summary>
	public class NormalizedRegressionModel
	{
		/// <summary>
		/// The model itself.
		/// </summary>
		public IRegressionModel model { get; protected set; }

		/// <summary>
		/// Normalizes the inputs and de-normalizes the outputs; null if no normalization is used.
		/// </summary>
		public DataNormalizer normalizer;

		public NormalizedRegressionModel(IRegressionModel model, DataNormalizer normalizer = null)
		{
			this.model = model;
			this.normalizer = normalizer;
		}

		/// <summary>
		/// Computes the model output. If <paramref name="useNormalization"/> is set and there is a normalizer, the inputs are
		/// normalized and the outputs de-normalized (the same as the original implementation).
		/// </summary>
		public double[] evaluate(double[] inputs, bool useNormalization = true)
		{
			if (useNormalization && normalizer != null)
				inputs = normalizer.Transform(inputs, isInputData: true);
			var outputs = model.Evaluate(inputs);
			if (useNormalization && normalizer != null)
				outputs = normalizer.ReverseTransform(outputs, isInputData: false);
			return outputs;
		}

		/// <summary>
		/// Saves the model and, next to it (file with <see cref="FileNames.MetaExtension"/>), the normalizer.
		/// </summary>
		public void save(string filePath)
		{
			model.Save(filePath);
			BinarySerialization.Serialize((new Dictionary<string, string>(), normalizer?.ToByteArray()), filePath + FileNames.MetaExtension);
		}

		/// <summary>
		/// Loads a model saved by <see cref="save"/> (or any model file supported by <see cref="RegressionModelLoader"/>, e.g. an ONNX model).
		/// </summary>
		public static NormalizedRegressionModel load(string filePath)
		{
			var model = RegressionModelLoader.Load(filePath);
			DataNormalizer normalizer = null;
			var metaFile = filePath + FileNames.MetaExtension;
			if (File.Exists(metaFile))
			{
				var meta = BinarySerialization.Deserialize<(Dictionary<string, string>, byte[])>(metaFile);
				if (meta.Item2 != null)
					normalizer = DataNormalizer.LoadFromBytes(meta.Item2);
			}
			return new NormalizedRegressionModel(model, normalizer);
		}

		/// <summary>
		/// Loads the parameters of a feed-forward network (weights and biases of the layers, and the serialized normalizer), as saved by
		/// the original NeuralNetTrainer's saveAsParams (BinarySerialization of the tuple). Kept for the thesis code.
		/// </summary>
		/// <remarks>
		/// For an ONNX model (.onnx), there are no such parameters (the model, including its normalization, is in the ONNX file),
		/// so <c>default</c> is returned; the thesis code then uses no normalizer and no output transformation.
		/// </remarks>
		public static (List<(float[,] weights, float[] biases)>, byte[]) loadParams(string filePath)
		{
			if (string.Equals(Path.GetExtension(filePath), ".onnx", System.StringComparison.OrdinalIgnoreCase))
				return default;
			return BinarySerialization.Deserialize<(List<(float[,] weights, float[] biases)>, byte[])>(filePath);
		}
	}
}
