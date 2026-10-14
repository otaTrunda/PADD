using System.Collections.Generic;
using System.Linq;

namespace RegressionModels
{
	/// <summary>
	/// A trained model (a neural network, or any other regression model, e.g. a tree ensemble), independent of the library
	/// that implements it.
	/// Inputs and outputs are raw values; normalization is done either inside the model, or by the caller
	/// (see <see cref="NormalizedRegressionModel"/>).
	/// </summary>
	public interface IRegressionModel
	{
		/// <summary>
		/// Computes the model outputs for the given inputs.
		/// </summary>
		double[] Evaluate(double[] inputs);

		/// <summary>
		/// Computes the model outputs for several inputs at once (e.g. all successors of a search node), which can be
		/// considerably faster than evaluating them one by one.
		/// </summary>
		IReadOnlyList<double[]> EvaluateBatch(IReadOnlyList<double[]> inputs)
		{
			return inputs.Select(Evaluate).ToList();
		}

		/// <summary>
		/// Saves the model to the given file, in the format of the implementing library.
		/// </summary>
		void Save(string filePath);
	}
}
