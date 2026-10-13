using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using MathNet.Numerics.LinearAlgebra;
using Accord.Collections;
using UtilsNetStandard.ExtensionMethods;

namespace Utils
{
	/// <summary>
	///		Multidimensional clustering algorithm
	/// </summary>
	public class MultiDimensionalCluster
	{
		private static readonly double coef = -0.5 * Math.Log(2 * Math.PI);
		private static double logDensityNormalDist(Vector<double> mean, Matrix<double> precision, double logVar, Vector<double> point)
		{
			Vector<double> x = mean - point;
			return -x * precision * x / 2 + coef * mean.Count - logVar / 2;
		}
		private static double pointLogLikelihood(MultiDimensionalCluster[] clusters, Matrix<double> precision, double logVar, Vector<double> point)
		{
			return clusters.Select(c => logDensityNormalDist(c.center, precision, logVar, point)).ToArray().LogOfSumOfExps()
				- Math.Log(clusters.Length);
		}
		private static double logLikelihood(MultiDimensionalCluster[] clusters, Vector<double>[] data, double logVar, Matrix<double> precision)
		{
			return data.Select(x => pointLogLikelihood(clusters, precision, logVar, x)).Sum();
		}
		private static (MultiDimensionalCluster, MultiDimensionalCluster) nearestClusters(KDTree<MultiDimensionalCluster> tree)
		{
			double minDistance = double.PositiveInfinity;
			(MultiDimensionalCluster, MultiDimensionalCluster) res = (null, null);
			foreach (var cluster in tree)
			{
				var neighbours = tree.Nearest(cluster.Position, 2);

				foreach (var neighbour in neighbours)
				{
					if (neighbour.Node.Value != cluster.Value)
					{
						if (neighbour.Distance < minDistance)
						{
							res = (cluster.Value, neighbour.Node.Value);
						}
					}
				}
			}
			return res;
		}
		private static KDTree<MultiDimensionalCluster> constructTree(IEnumerable<MultiDimensionalCluster> clusters, int dim)
		{
			var tree = new KDTree<MultiDimensionalCluster>(dim);
			foreach (var cluster in clusters)
				tree.Add(cluster.center.AsArray(), cluster);
			return tree;
		}
		public static List<Vector<double>> CreateClusterAnalysis(Vector<double>[] data, double expectedNClusters)
		{
			var clusters = data.Map(x => new MultiDimensionalCluster(x));
			int dim = data[0].Count;
			var tree = constructTree(clusters, dim);

			Vector<double> avg = data.Average();
			Matrix<double> clusterVariance = data.Select(x => x.OuterProduct(x)).Average() - avg.OuterProduct(avg);
			clusterVariance /= expectedNClusters * expectedNClusters;
			var precision = clusterVariance.Inverse();
			double logVar = Math.Log(clusterVariance.Determinant());

			MultiDimensionalCluster[] bestClustering = null;
			double bestPenalizedLL = double.PositiveInfinity;

			while (clusters.Length > 1)
			{
				var (c1, c2) = nearestClusters(tree);
				var newCluster = new MultiDimensionalCluster(c1, c2);
				throw new NotImplementedException();
				/*clusters = constructTree(
					dim
				);*/
				double ll = logLikelihood(clusters, data, logVar, precision);
				string llStr = ll.ToString("0.0000").PadLeft(6);
				double penalizedLL = Math.Log(data.Length) * (clusters.Length) - 2 * ll;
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


		readonly Vector<double> center;
		readonly int size;
		readonly Matrix<double> sumSq;
		public Matrix<double> CovarianceMatrix
		{
			get => sumSq / size - center.OuterProduct(center);
		}
		public MultiDimensionalCluster(Vector<double> x)
		{
			this.center = x;
			this.size = 1;
			this.sumSq = x.OuterProduct(x);
		}
		public MultiDimensionalCluster(MultiDimensionalCluster c1, MultiDimensionalCluster c2)
		{
			this.size = c1.size + c2.size;
			this.center = (c1.center * c1.size + c2.center * c2.size) / size;
			this.sumSq = c1.sumSq + c2.sumSq;
		}
	}
}
