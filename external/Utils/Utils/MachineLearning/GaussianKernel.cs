using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard;

namespace Utils.MachineLearning
{
	public class GaussianKernel
	{
		double[] center;
		double sigmaSquared;

		public double GetActivation(double[] input)
		{
			return GetActivation(center, input, sigmaSquared);
		}

		public GaussianKernel(double[] center, double sigmaSquared)
		{
			this.center = center;
			this.sigmaSquared = sigmaSquared;
		}

		public static double GetActivation(float[] center, float[] point, double sigmaSquared)
		{
			var distSquared = VectorManipulation.EuclidianDistanceSquared(center, point);
			var res = Math.Exp(-distSquared / sigmaSquared);
			return res;
		}

		public static double GetActivation(double[] center, double[] point, double sigmaSquared)
		{
			var distSquared = VectorManipulation.EuclidianDistanceSquared(center, point);
			return Math.Exp(-distSquared / sigmaSquared);
		}
	}
}
