using System.Collections.Generic;
using Utils.MachineLearning;

namespace NeuralNetworks
{
	/// <summary>
	/// Trains a regression model on samples. The model type (e.g. network architecture) and training parameters are given to the implementation
	/// (e.g. in its constructor), as they depend on the library.
	/// </summary>
	public interface INetworkTrainer
	{
		/// <summary>
		/// Trains a model on the training samples; the validation samples are used to select the best model (e.g. for early stopping).
		/// </summary>
		INeuralNetwork Train(IReadOnlyList<TrainingSample> trainingSamples, IReadOnlyList<TrainingSample> validationSamples);
	}
}
