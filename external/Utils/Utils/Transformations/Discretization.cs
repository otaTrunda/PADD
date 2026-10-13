using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Transformations
{
	public abstract class Discretization
	{
		protected double minVal, maxVal;
		protected int intervalsCount;

		protected Discretization(double minVal, double maxVal, int intervalsCount)
		{
			this.minVal = minVal;
			this.maxVal = maxVal;
			this.intervalsCount = intervalsCount;
		}

		public abstract int GetInterval(double val);
	}

	public class LinearDiscretization : Discretization
	{
		List<double> intervalLimits;

		public LinearDiscretization(double minVal, double maxVal, int intervalsCount)
			: base(minVal, maxVal, intervalsCount)
		{
			double intervalSize = (maxVal - minVal) / (intervalsCount - 1);
			intervalLimits = new List<double>();
			for (int i = 0; i < intervalsCount - 1; i++)
			{
				intervalLimits.Add(minVal + i * intervalSize);
			}
		}

		public override int GetInterval(double val)
		{
			for (int i = 0; i < intervalLimits.Count; i++)
			{
				if (val < intervalLimits[i])
					return i;
			}
			return intervalLimits.Count;
		}
	}

	public class QuadraticDiscretization : Discretization
	{
		List<double> intervalLimits;

		public QuadraticDiscretization(double minVal, double maxVal, int intervalsCount)
			: base(minVal, maxVal, intervalsCount)
		{
			var range = (maxVal - minVal) / 2;
			int intervalsHalf = intervalsCount / 2;
			var sum = intervalsHalf * (intervalsHalf + 1) * (2 * intervalsHalf + 1) / 6d;
			var factor = range / sum;
			intervalLimits = new List<double>();
			double sumRes = 0d;
			for (int i = 1; i <= intervalsHalf; i++)
			{
				sumRes += i * i * factor;
				intervalLimits.Add(sumRes);
				intervalLimits.Add(-sumRes);
			}
			intervalLimits = intervalLimits.OrderBy(q => q).ToList();
		}

		public override int GetInterval(double val)
		{
			for (int i = 0; i < intervalLimits.Count; i++)
			{
				if (val < intervalLimits[i])
					return i;
			}
			return intervalLimits.Count;
		}
	}

}
