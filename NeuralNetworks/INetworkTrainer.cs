using System.Collections.Generic;
using Utils.MachineLearning;

namespace NeuralNetworks
{
	/// <summary>
	/// Trains a neural network on samples. The network architecture and training parameters are given to the implementation
	/// (e.g. in its constructor), as they depend on the library.
	/// </summary>
	public interface INetworkTrainer
	{
		/// <summary>
		/// Trains a network on the training samples; the validation samples are used to select the best network (e.g. for early stopping).
		/// </summary>
		INeuralNetwork Train(IReadOnlyList<TrainingSample> trainingSamples, IReadOnlyList<TrainingSample> validationSamples);
	}
}
