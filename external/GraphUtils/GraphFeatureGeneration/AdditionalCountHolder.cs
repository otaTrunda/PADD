using GraphUtils.Graphs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GraphUtils.GraphFeatureGeneration
{
	[Serializable]
	class AdditionalCountHolder
	{
		int additionalCount;

		public int getAdditionalCountAndReset()
		{
			int res = additionalCount;
			this.additionalCount = 0;
			return res;
		}

		public int getAdditionalCount()
		{
			return this.additionalCount;
		}

		public void increment()
		{
			this.additionalCount++;
		}

		public AdditionalCountHolder()
		{
			this.additionalCount = 0;
		}
	}

	[Serializable]
	class AdditionalScoreHolder
	{
		double additionalScore;

		public double getAdditionalScoreAndReset()
		{
			double res = additionalScore;
			this.additionalScore = 0d;
			return res;
		}

		public double getAdditionalScore()
		{
			return this.additionalScore;
		}

		public void IncreaseScore(double increment)
		{
			this.additionalScore += increment;
		}

		public AdditionalScoreHolder()
		{
			this.additionalScore = 0;
		}
	}

	[Serializable]
	class ReferencesHolder<G, N, T> where G : GenericLabeledGraph<N, T> where N : GenericNode<T>, new()
	{
		int additionalCount;
		List<List<(int vertexID, int positionInTemplate)>> info;
		G template;

		public (int additionalCount, List<List<(int vertexID, int positionInTemplate)>>) GetAdditionalInfoAndReset()
		{
			var res = info;
			this.info = new List<List<(int vertexID, int positionInTemplate)>>();
			var count = this.additionalCount;
			this.additionalCount = 0;
			return (count, res);
		}

		public int getAdditionalCount()
		{
			return this.additionalCount;
		}

		public void UpdateInfo(G subgraph, Dictionary<int, int> OrigIDByNewID, List<(int, int)> automorphism)
		{
			increment();
			List<(int vertexID, int positionInTemplate)> newOccurence = new List<(int vertexID, int positionInTemplate)>();
			foreach (var item in subgraph.Vertices)
			{
				var origVertexID = OrigIDByNewID[item.ID];
				var matchedVertex = automorphism.Where(q => q.Item1 == item.ID).Single().Item2;
				var vertexOrder = template.GetOrderOfVertex(matchedVertex);
				newOccurence.Add((origVertexID, vertexOrder));
			}
			this.info.Add(newOccurence);
		}

		private void increment()
		{
			this.additionalCount++;
		}

		public ReferencesHolder(G template)
		{
			this.additionalCount = 0;
			this.template = template;
			this.info = new List<List<(int vertexID, int positionInTemplate)>>();
		}
	}

}
