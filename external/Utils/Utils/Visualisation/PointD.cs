using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace Utils.Visualisation
{
	/// <summary>
	/// Similar to PointF but uses doubles.
	/// </summary>
	public struct PointD
	{
		public readonly double X;
		public readonly double Y;

		public PointD(double X, double Y)
		{
			this.X = X;
			this.Y = Y;
		}

		public PointD(double[] features)
			:this(features[0], features[1])
		{
		}

		public Point ToPoint(Range xRange, Range yRange, Size size)
		=> new Point(xRange.ToPixel(X, size.Width), size.Height - 1 - yRange.ToPixel(Y, size.Height));

		public double[] ToFeatureArray()
		=> new double[] { X, Y };
	}
}
