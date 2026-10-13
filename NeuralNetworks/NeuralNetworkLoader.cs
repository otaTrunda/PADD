using System;

namespace NeuralNetworks
{
	/// <summary>
	/// Loads saved networks. The implementation (a neural network library) registers itself by setting <see cref="Load"/>.
	/// </summary>
	public static class NeuralNetworkLoader
	{
		/// <summary>
		/// Function that loads a network from a file. Until a neural network implementation is registered, it throws NotSupportedException.
		/// </summary>
		public static Func<string, INeuralNetwork> Load = filePath =>
			throw new NotSupportedException("No neural network implementation is available yet (BrightWire was removed and its replacement is not added yet).");
	}
}
