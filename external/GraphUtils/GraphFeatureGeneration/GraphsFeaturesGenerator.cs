using System;
using System.Collections.Generic;
using GraphUtils.Graphs;

namespace GraphUtils.GraphFeatureGeneration
{
	/// <summary>
	/// Can generate features for given graph. Features are in a form of double[]. The generator has to be first trained on some set of samples (similarly to BagOfWords)
	/// </summary>
	/// 
	[Serializable]
	public abstract class GraphsFeaturesGenerator<G, N, T> where N : GenericNode<T>, new() where G : GenericLabeledGraph<N, T>
	{
		public abstract void train(IEnumerable<G> graphs, int maxSubgraphSize);
		public abstract double[] getFeatures(G g);
		public abstract int vectorSize();

		public abstract void VisualizeSelectedSubgraphs();

		public abstract void save(string file, bool useJson);

		/// <summary>
		/// Saves the generator in the binary format (the original signature, used by the thesis code).
		/// </summary>
		public void save(string file)
		{
			save(file, useJson: false);
		}
	}
}
