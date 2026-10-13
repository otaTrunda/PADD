using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using System.Drawing;
using UtilsNetStandard;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.Visualisation
{
	public class Func : Drawable
	{
		private Func<double, double> innerFunc;
		private Range lastRange;
		private int lastWidth;
		private double[] valuesCache;

		public Func(Func<double, double> innerFunc, Color color)
			: base(color)
		{
			this.innerFunc = innerFunc;
		}

		private bool isValidDouble(double x)
		{
			return !double.IsNaN(x) && !double.IsInfinity(x);
		}

		public override void Draw(Layer layer)
		{
			double[] xs = layer.dataVisualiser.ShownXRange.Pixelize(layer.dataVisualiser.Size.Width);
			double[] ys = evaluate(layer.dataVisualiser.ShownXRange, layer.dataVisualiser.Size.Width);
			var points = xs.Zip(ys, (x, y) => new PointD(x, y)).ToArray();
			Pen pen = new Pen(Color);
			for (int i = 0; i < layer.dataVisualiser.Size.Width - 1; i++)
			{
				if (isValidDouble(ys[i]) && isValidDouble(ys[i+1]))
					layer.DrawLine(points[i], points[i + 1], pen);
			}
		}

		public override Range GetRange()
		{
			return Range.Empty;
		}
		private double[] evaluate(Range xRange, int width)
		{
			if (!((xRange == lastRange) && (width == lastWidth)))
			{
				lastRange = xRange;
				lastWidth = width;
				valuesCache = xRange.Pixelize(width).Map(innerFunc);
			}
			return valuesCache;
		}
		public override Range GetYRange(Range xRange, int width)
		{
			List<double> values = new List<double>(evaluate(xRange, width).Where(x=>!double.IsNaN(x)));
			if (values.Count <= 1) return Range.Empty;
			values.Sort();
			double min10 = values[(int)(values.Count * 0.1)];
			double max90 = values[(int)(values.Count * 0.9)];
			double range80 = max90 - min10;
			double newMin = Math.Max(values[0], min10 - 0.5 * range80);
			double newMax = Math.Min(values[values.Count - 1], max90 + 0.5 * range80);
			return new Range(newMin, newMax);
		}

		public override Range GetYRange(Range xRange)
		{
			// call GetYRange(Range xRange, int width) instead
			throw new NotImplementedException("This is not suposed to be implemented.");
		}
	}
}
