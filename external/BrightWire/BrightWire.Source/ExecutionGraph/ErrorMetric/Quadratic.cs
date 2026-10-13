using BrightWire.LinearAlgebra.Helper;
using BrightWire.Models;
using System;
using System.Linq;

namespace BrightWire.ExecutionGraph.ErrorMetric
{
    /// <summary>
    /// Quadratic error
    /// https://en.wikipedia.org/wiki/Mean_squared_error#Loss_function
    /// </summary>
    class Quadratic : IErrorMetric
    {
        public IMatrix CalculateGradient(IContext context, IMatrix output, IMatrix targetOutput)
        {
            return targetOutput.Subtract(output);
        }

        public float Compute(FloatVector output, FloatVector targetOutput)
        {
            var diff = output.Data.Zip(targetOutput.Data, (x1, x2) => Math.Pow(x1 - x2, 2)).Sum();

#warning Why is the result multiplied by 0.5 here?? This way the training and test errors are uncomparable
			//return BoundMath.Constrain(Convert.ToSingle(0.5 * diff));
			return BoundMath.Constrain(Convert.ToSingle(diff));
		}

		public double ComputeAsDouble(FloatVector output, FloatVector targetOutput)
		{
			return output.Data.Zip(targetOutput.Data, (x1, x2) => Math.Pow(x1 - x2, 2)).Sum();
		}

		public bool DisplayAsPercentage => false;
    }
}
