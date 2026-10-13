using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;
using Utils.ExtensionMethods;

namespace Utils.MachineLearning
{
	/// <summary>
	/// Can be used to add new calculated features to trainig samples
	/// </summary>
	public abstract class FeaturesKernel
	{
		public abstract double[] Apply(double[] input, bool includeOriginalInput = true);

		public static Lazy<FeaturesKernel> StandardKernel = new Lazy<FeaturesKernel>(() => new CompositeKernel(new List<FeaturesKernel>() { new ProductKernel(), new LogKernel(), new SqrtKernel() }));
	}

	class CompositeKernel : FeaturesKernel
	{
		List<FeaturesKernel> kernels;

		public override double[] Apply(double[] input, bool includeOriginalInput)
		{
			/*
			 * this applies the kernels recursively.. there could be an implementation that does this but its not CompositeKernel
			var res = input;
			foreach (var item in kernels)
			{
				res = item.Apply(res);
			}
			return res;
			*/
			var newVals = kernels.SelectMany(k => k.Apply(input, includeOriginalInput: false));
			if (includeOriginalInput)
				return input.Concat(kernels.SelectMany(k => k.Apply(input, includeOriginalInput: false))).ToArray();
			else return newVals.ToArray();
		}

		public CompositeKernel(List<FeaturesKernel> kernels)
		{
			this.kernels = kernels;
		}
	}

	abstract class UnaryFunctionKernel : FeaturesKernel
	{
		protected abstract double ApplySingle(double val);

		public override double[] Apply(double[] input, bool includeOriginalInput)
		{
			return input.Concat(input.Select(q => ApplySingle(q))).ToArray();
		}
	}

	class LogKernel : UnaryFunctionKernel
	{
		protected override double ApplySingle(double val)
		{
			if (val > 0)
				return Math.Log(val);
			return 0;
		}
	}

	class SqrtKernel : UnaryFunctionKernel
	{
		protected override double ApplySingle(double val)
		{
			if (val > 0)
				return Math.Sqrt(val);
			return 0;
		}
	}

	class SqrKernel : UnaryFunctionKernel
	{
		protected override double ApplySingle(double val)
		{
			return val * val;
		}
	}

	abstract class SymmetricBinaryFunctionKernel : FeaturesKernel
	{
		protected abstract double ApplySingle(double val1, double val2);

		public override double[] Apply(double[] input, bool includeOriginalInputs)
		{
			var newVals = input.EnumerateAllPairs(ignoreDiagonal: false).Select(q => ApplySingle(q.Item1, q.Item2));
			if (includeOriginalInputs)
				return input.Concat(newVals).ToArray();
			else return newVals.ToArray();
		}
	}

	class ProductKernel : SymmetricBinaryFunctionKernel
	{
		protected override double ApplySingle(double val1, double val2)
		{
			return val1 * val2;
		}
	}

}
