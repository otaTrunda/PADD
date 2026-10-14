using System.Collections.Generic;
using Utils.MachineLearning;

namespace RegressionModels
{
	/// <summary>
	/// Trains a regression model on samples. The model type (e.g. network architecture) and training parameters are given to the implementation
	/// (e.g. in its constructor), as they depend on the library.
	/// </summary>
	public interface IRegressionModelTrainer
	{
		/// <summary>
		/// Trains a model on the training samples; the validation samples are used to select the best model (e.g. for early stopping).
		/// </summary>
		IRegressionModel Train(IReadOnlyList<TrainingSample> trainingSamples, IReadOnlyList<TrainingSample> validationSamples);
	}
}
