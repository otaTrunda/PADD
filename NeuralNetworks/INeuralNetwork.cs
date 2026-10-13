namespace NeuralNetworks
{
	/// <summary>
	/// A trained neural network, independent of the library that implements it.
	/// Inputs and outputs are raw values; normalization is done by the caller (see <see cref="NeuralNetTrainer.Network"/>).
	/// </summary>
	public interface INeuralNetwork
	{
		/// <summary>
		/// Computes the network outputs for the given inputs.
		/// </summary>
		double[] Evaluate(double[] inputs);

		/// <summary>
		/// Saves the network to the given file, in the format of the implementing library.
		/// </summary>
		void Save(string filePath);
	}
}
