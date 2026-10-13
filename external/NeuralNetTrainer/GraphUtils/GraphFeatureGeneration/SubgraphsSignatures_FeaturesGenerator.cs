using GraphUtils.Graphs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils;
using Utils.Datastructures;
using Utils.ExtensionMethods;
using Utils.MachineLearning;
using Utils.Serialization;

namespace GraphUtils.GraphFeatureGeneration
{
	/// <summary>
	/// Uses signatures of subgraphs to assing features to graphs
	/// </summary>
	public class SubgraphsSignatures_FeaturesGenerator<N, T> : GraphsFeaturesGenerator<GenericLabeledGraph<N,T>, N, T> where N : GenericNode<T>	{
		public Trie<T, int> selectedBag;
		bool isTrained = false;
		int maxSubgraphSize;
		public string workingDir, generatorPrefix = "graphFeaturesGen";

		/// <summary>
		/// Contains list of indexes on which subsets of given set can be found. E.g. if on index 1 (in selected bag) is a set "1 2", on index 2 is "1" and on index 3 is "2", then indexesOfSubsets[1] = { 1, 2, 3 } 
		/// (meaning that on indices 1, 2 and 3 in the selected bag you can find subsets of the set that is on index 1).
		/// </summary>
		public List<List<int>> indexesOfSubsets;

		public override int vectorSize()
		{
			return bagSize;
		}

		private void computeIndexesOfSubsets()
		{
			indexesOfSubsets = selectedBag.Count.ForAll(x => new List<int>()).ToList();
			foreach (var item in selectedBag.EnumerateAllValues())
			{
				var subsets = Combinatorics.GetAllSubsets(item.key, includeEmptySet: false);
				var indexes = new List<int>();
				foreach (var subs in subsets)
				{
					int index = -1;
					if (selectedBag.TryGetValue(subs, out index))
					{
						if (!indexes.Contains(index))
						{
							indexes.Add(index);
						}
					}
				}
				indexesOfSubsets[item.value] = indexes;
			}
		}

		public int bagSize => isTrained ? selectedBag.Count : -1;

		public override void train(IEnumerable<GenericLabeledGraph<N, T>> graphs, int maxSubgraphSize)
		{
			Console.WriteLine("training graphFeatureGenerator started at " + DateTime.Now.ToString());
			this.selectedBag = determineSubgraphBag(graphs, maxSubgraphSize);
			computeIndexesOfSubsets();
			isTrained = true;
			this.maxSubgraphSize = maxSubgraphSize;
			Console.WriteLine("training ended at " + DateTime.Now.ToString());
		}

		public SubgraphsSignatures_FeaturesGenerator(string workingDir = ".")
		{
			this.workingDir = workingDir;
		}

		/// <summary>
		/// Folder should contain file "samples.tsv" and a folder "graphs" that contains a single ".bin" file for every sample.
		/// </summary>
		/// <param name="folder"></param>
		/// <param name="maxSubgraphSize"></param>
		public List<TrainingSample> generateSamples(string folder, int maxSubgraphSize)
		{
			string samplesFileName = System.IO.Path.Combine(workingDir, generatorPrefix + "_Samples.bin");
			string samplesAsTsvFileName = System.IO.Path.Combine(workingDir, generatorPrefix + "_Samples.tsv");
			if (System.IO.File.Exists(samplesFileName))
			{
				Console.WriteLine("using data from file " + samplesFileName);
				var loadedSamples = BinarySerialization.Deserialize<List<TrainingSample>>(samplesFileName);
				if (!System.IO.File.Exists(samplesAsTsvFileName))
					using (var writter = new System.IO.StreamWriter(samplesAsTsvFileName))
					{
						foreach (var item in loadedSamples)
						{
							writter.WriteLine(string.Join("\t", item.inputs) + "\t" + string.Join("\t", item.targets));
						}
					}
				/*
				var sampleLines = System.IO.File.ReadLines(System.IO.Path.Combine(workingDir, "samples.tsv")).ToList();

				for (int i = 0; i < loadedSamples.Count; i++)
				{
					var splitted = sampleLines[i + 1].Split('\t');
					loadedSamples[i].userData += "_" + splitted[2];
				}

				Utils.Serialization.Serialize(loadedSamples, samplesFileName + "new");
				*/


				return loadedSamples;
			}

			string graphFolder = System.IO.Path.Combine(folder, "graphs");
			string samplesPath = System.IO.Path.Combine(folder, "samples.tsv");

			var graphs = GraphUtils.UtilsMethods.parseMSAGLGraphs(samplesPath, graphFolder);

			this.train(graphs.Select(g => g.graph), maxSubgraphSize);

			Console.WriteLine("generating features for samples from file " + samplesPath + " started at " + DateTime.Now.ToString());
			var samples = graphs.Select(g => { var sample = new TrainingSample(this.getFeatures(g.graph), g.target.ToDoubles()); sample.userData = g.userData; return sample; }).ToList();
			Console.WriteLine("generating features ended at " + DateTime.Now.ToString());

			Console.WriteLine("serializing samples into " + samplesFileName + " started at " + DateTime.Now.ToString());
			BinarySerialization.Serialize(samples, samplesFileName);
			Console.WriteLine("serialization ended at " + DateTime.Now.ToString());

			string generatorFileName = System.IO.Path.Combine(workingDir, generatorPrefix + "_Generator.bin");
			Console.WriteLine("serializing generator into " + generatorFileName);
			this.save(generatorFileName);
			Console.WriteLine("serialization ended at " + DateTime.Now.ToString());

			return samples;
		}

		public override double[] getFeatures(GenericLabeledGraph<N, T> g)
		{
			if (!isTrained)
				throw new ArgumentException();

			double[] result = new double[selectedBag.Count];

			var subgraphs = GenericLabeledGraph<N, T>.getSubgraphsDistribution(g, maxSubgraphSize);
			foreach (var subgraph in subgraphs)
			{
				int pos = -1;
				if (selectedBag.TryGetValue(subgraph.types, out pos))
				{
					result[pos] = subgraph.count;
				}
			}

			return result;
		}

		private static Trie<T, int> determineSubgraphBag(IEnumerable<GenericLabeledGraph<N, T>> graphs, int maxSubgraphSize)
		{
			Trie<T, bool> nonRigidSubgraphs = new Trie<T, bool>();
			Trie<T, int> countOfSubgraphsInSamples = new Trie<T, int>();
			int finished = 0;
			foreach (var item in graphs)
			{
				if (finished % 10 != 0)
				{
					finished++;
					continue;
				}
				var subgraphs = GenericLabeledGraph<N, T>.getSubgraphsDistribution(item, maxSubgraphSize);
				foreach (var subgraph in subgraphs.OrderBy(x => x.types.Count))
				{
					int previousCount = -1;
					if (countOfSubgraphsInSamples.TryGetValue(subgraph.types, out previousCount))
					{
						if (previousCount != subgraph.count)    //adding to non-rigid subgraph (number of occurences is not constant in all samples)
							nonRigidSubgraphs.Add(subgraph.types, true);
					}
					countOfSubgraphsInSamples.Add(subgraph.types, subgraph.count);
				}
				finished++;
			}
			int ID = 0;

			Trie<T, int> result = new Trie<T, int>();
			foreach (var item in nonRigidSubgraphs.EnumerateAllValues().OrderBy(t => t.key.Count))
			{
				result.Add(item.key, ID++);
			}
			return result;
		}

		public void save(string file)
		{
			var items = selectedBag.EnumerateAllValues().ToList();
			var dataToStore = (items, isTrained, maxSubgraphSize, workingDir, generatorPrefix);

			BinarySerialization.Serialize(dataToStore, file);
		}

		public static SubgraphsSignatures_FeaturesGenerator<N, T> load(string file)
		{
			var data =
				BinarySerialization.Deserialize<(List<(List<T> key, int value)> items, bool isTrained, int maxSubgraphSize, string workingDir, string generatorPrefix)>(file);

			if (data.workingDir == null) return null;
			SubgraphsSignatures_FeaturesGenerator<N, T> gen = new SubgraphsSignatures_FeaturesGenerator<N, T>(data.workingDir);
			gen.selectedBag = new Trie<T, int>();
			foreach (var item in data.items)
			{
				gen.selectedBag.Add(item.key, item.value);
			}
			gen.isTrained = data.isTrained;
			gen.generatorPrefix = data.generatorPrefix;
			gen.maxSubgraphSize = data.maxSubgraphSize;
			gen.computeIndexesOfSubsets();
			return gen;
		}

	}

}
