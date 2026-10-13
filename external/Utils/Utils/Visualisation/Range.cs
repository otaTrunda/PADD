using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils.Visualisation
{
	public class Range
	{
		public double Min { get; protected set; }
		public double Max { get; protected set; }
		public static Range Empty = new Range(double.PositiveInfinity, double.NegativeInfinity);

		public static Range Union(IList<Range> ranges)
			=> new Range(
				ranges.Select(range => range.Min).InfOrMin(),
				ranges.Select(range => range.Max).InfOrMax()
			);

		public static Range FromSequence(IList<double> numbers)
		=> new Range(numbers.InfOrMin(), numbers.InfOrMax());

		public bool Intersects(Range other)
		{
			if ((other.Max > this.Min) && (other.Min < this.Max)) return true;
			else return false;
		}

		public Range(double min, double max)
		{
			this.Min = min;
			this.Max = max;
		}
		public double Length => Max - Min;
		public double Middle => (Max + Min) / 2;

		public virtual double NicePoint()
		{
			double length = Length;
			double x = 1;
			while (x < length) x *= 10;
			while (x > length) x /= 10;
			// x is now biggest power of 10 which is smaler than length
			if (Math.Ceiling(Min / x / 10) * x * 10 < Max)
				x *= 10;
			return Math.Ceiling(Min / x) * x;
		}

		public virtual List<double> NicePoints()
		{
			double length = Length;
			double x = 1;
			while (x < length) x *= 10;
			while (x > length) x /= 10;
			int nFits = (int)Math.Floor(length / x);
			if (nFits == 1) x /= 4/*5*/;
			if (nFits == 2) x /= 2;
			if (nFits >= 6) x *= 2;
			var res = new List<double>();
			for (int i = 0; true; i++)
			{
				double tmp = (Math.Ceiling(Min / x) + i) * x;
				if (tmp <= Max) res.Add(tmp);
				else break;
			}
			return res;
		}

		public virtual List<double> MoreNicePoints()
		{
			double length = Length;
			double x = 1;
			while (x < length) x *= 10;
			while (x > length) x /= 10;
			int nFits = (int)Math.Floor(length / x);
			if (nFits == 1) x /= 20;
			else if (nFits == 2) x /= 10;
			else if (nFits >= 6) x /= 2;
			else x /= 4;
			var res = new List<double>();
			for (int i = 0; true; i++)
			{
				double tmp = (Math.Ceiling(Min / x) + i) * x;
				if (tmp <= Max) res.Add(tmp);
				else break;
			}
			return res;
		}
		public virtual string PointToString(double x)
		{
			return x.ToString();
		}

		public double FromPixel(float pixel, int count)
		=>
			Min + Length * pixel / (count - 1.0);

		public int ToPixel(double x, int count)
		=> (int)Math.Round((x - Min) / Length * (count - 1.0), 0);

		private int lastPixelCount = 0;
		private double[] lastPixelization;
		public double[] Pixelize(int count)
		{
			if (count != lastPixelCount)
			{
				lastPixelCount = count;
				lastPixelization = Create.Array(count, i => FromPixel(i, count));
			}
			return lastPixelization;
		}

		public Range Multiply(double quotioent)
		=> 
			this.Length <= 0 ? this :
			new Range(
				Middle - quotioent * Length / 2,
				Middle + quotioent * Length / 2
			);

		public bool Contains(double x)
		=> Min <= x && x <= Max;
	}
}
