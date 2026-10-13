using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace Utils.Visualisation
{
	public class HighlightedRange : Drawable
	{
		Range leftRight;
		public Range Range
		{
			get => leftRight;
			set {
				leftRight = value;
				RangeChanged();
			}
		}
		public HighlightedRange(double left, double right, Color color)
			:base(color)
		{
			this.leftRight = new Range(left, right);
		}

		public override void Draw(Layer layer)
		{
			if (leftRight.Length > 0)
				layer.DrawRectangle(
					new PointD(leftRight.Min, layer.YRange.Max),
					new PointD(leftRight.Max, layer.YRange.Min),
					new SolidBrush(Color)
				);
		}

		public override Range GetRange() => leftRight;

		public override Range GetYRange(Range xRange) => Range.Empty;
	}
}
