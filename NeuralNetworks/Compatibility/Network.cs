using System.Collections.Generic;
using System.IO;
using NeuralNetworks;
using Utils.MachineLearning;
using Utils.Serialization;

namespace NeuralNetTrainer
{
	/// <summary>
	/// The network API used by the thesis code (originally from the BrightWire-based NeuralNetTrainer project).
	/// It wraps an <see cref="INeuralNetwork"/> of the current neural network library and a <see cref="DataNormalizer"/>.
	/// </summary>
	public class Network
	{
		/// <summary>
		/// The network itself.
		/// </summary>
		public INeuralNetwork model { get; protected set; }

		/// <summary>
		/// Normalizes the inputs and de-normalizes the outputs; null if no normalization is used.
		/// </summary>
		public DataNormalizer normalizer;

		public Network(INeuralNetwork model, DataNormalizer normalizer = null)
		{
			this.model = model;
			this.normalizer = normalizer;
		}

		/// <summary>
		/// Computes the network output. If <paramref name="useNormalization"/> is set and the network has a normalizer, the inputs are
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
		/// Saves the network and, next to it (file with <see cref="FileNames.MetaExtension"/>), the normalizer.
		/// </summary>
		public void save(string filePath)
		{
			model.Save(filePath);
			BinarySerialization.Serialize((new Dictionary<string, string>(), normalizer?.ToByteArray()), filePath + FileNames.MetaExtension);
		}

		/// <summary>
		/// Loads a network saved by <see cref="save"/>. The network is loaded by the registered neural network library (<see cref="NeuralNetworkLoader"/>).
		/// </summary>
		public static Network load(string filePath)
		{
			var model = NeuralNetworkLoader.Load(filePath);
			DataNormalizer normalizer = null;
			var metaFile = filePath + FileNames.MetaExtension;
			if (File.Exists(metaFile))
			{
				var meta = BinarySerialization.Deserialize<(Dictionary<string, string>, byte[])>(metaFile);
				if (meta.Item2 != null)
					normalizer = DataNormalizer.LoadFromBytes(meta.Item2);
			}
			return new Network(model, normalizer);
		}

		/// <summary>
		/// Loads the parameters of a feed-forward network (weights and biases of the layers, and the serialized normalizer), as saved by
		/// the original NeuralNetTrainer's saveAsParams (BinarySerialization of the tuple). Kept for the thesis code.
		/// </summary>
		public static (List<(float[,] weights, float[] biases)>, byte[]) loadParams(string filePath)
		{
			return BinarySerialization.Deserialize<(List<(float[,] weights, float[] biases)>, byte[])>(filePath);
		}
	}
}
