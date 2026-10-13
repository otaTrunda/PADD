using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.MachineLearning
{
	public abstract class ErrorMetric
	{
		public abstract double Compute(double[] targets, double[] outputs);
	}

	public class MSE : ErrorMetric
	{
		public override double Compute(double[] targets, double[] outputs)
		{
			var diffsSquared = targets.Zip(outputs, (a, b) => (a - b) * (a - b));
			return diffsSquared.Average();
		}
	}

	public class LinearError : ErrorMetric
	{
		public override double Compute(double[] targets, double[] outputs)
		{
			var absDiffs = targets.Zip(outputs, (a, b) => Math.Abs(a - b));
			return absDiffs.Average();
		}
	}
}
