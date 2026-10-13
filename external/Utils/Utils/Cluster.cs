using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;
using Utils.ExtensionMethods;

namespace Utils
{
	class Cluster
	{
		private static readonly double coef = -0.5 * Math.Log(2 * Math.PI);
		private static double logDensityNormalDist(double mean, double variance, double logVar, double point)
		{
			double x = mean - point;
			return -x * x / 2 / variance + coef - logVar / 2;
		}
		private static double pointLogLikelihood(List<Cluster> clusters, double variance, double logVar, double point)
		{
			return clusters.Select(c => logDensityNormalDist(c.center, variance, logVar, point)).ToArray().LogOfSumOfExps()
				- Math.Log(clusters.Count);
		}
		private static double logLikelihood(List<Cluster> clusters, double[] data, double variance)
		{
			double logVar = Math.Log(variance);
			return data.Select(x => pointLogLikelihood(clusters, variance, logVar, x)).Sum();
		}

		private static int nearestClusters(List<Cluster> clusters)
		=>
			clusters
			.Zip(clusters.Skip(1), (c1, c2) => c2.center - c1.center)
			.IndexOfMin();
		public static List<double> CreateClusterAnalysis(double[] data, double expectedNClusters)
		{
			var clusters =
				data
				.Select(x => new Cluster(x))
				.OrderBy(cluster => cluster.center)
				.ToList();

			double avg = data.Average();
			double clusterVariance = data.Select(x => x * x).Average() - avg * avg;
			clusterVariance /= expectedNClusters * expectedNClusters;
			//variance /=  clusters.Count * clusters.Count;

			List<Cluster> bestClustering = null;
			double bestPenalizedLL = double.PositiveInfinity;

			while (clusters.Count > 1)
			{
				int joinIndex = nearestClusters(clusters);
				var newCluster = new Cluster(clusters[joinIndex], clusters[joinIndex + 1]);
				clusters = clusters
					.Take(joinIndex)
					.Append(newCluster)
					.Concat(clusters.Skip(joinIndex + 2))
					.ToList();
				double ll = logLikelihood(clusters, data, clusterVariance);
				string llStr = ll.ToString("0.0000").PadLeft(6);
				double penalizedLL = Math.Log(data.Length) * (clusters.Count) - 2 * ll;
				if (penalizedLL < bestPenalizedLL)
				{
					bestPenalizedLL = penalizedLL;
					bestClustering = clusters;
				}
				string penalizedLLStr = penalizedLL.ToString("0.0000").PadLeft(6);
				Console.WriteLine(llStr + " " + penalizedLLStr + "    " + string.Join(" ", clusters.Select(c => c.center.ToString("0.000"))));
			}

			return bestClustering.Select(cl => cl.center).ToList();
		}

		readonly double center;
		readonly int size;
		readonly double sumSq;
		public double Variance
		{
			get => sumSq / size - center * center;
		}
		public Cluster(double x)
		{
			this.center = x;
			this.size = 1;
			this.sumSq = x * x;
		}
		public Cluster(Cluster c1, Cluster c2)
		{
			this.size = c1.size + c2.size;
			this.center = (c1.center * c1.size + c2.center * c2.size) / size;
			this.sumSq = c1.sumSq + c2.sumSq;
		}
	}
}
