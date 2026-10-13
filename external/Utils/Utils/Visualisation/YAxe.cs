using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Visualisation
{
	public class YAxe : Drawable
	{
		public YAxe(Color? color = null) : base(color.HasValue ? color.Value : Color.Black) { }

		private double computeAxesLocation(Range xRange, int index, int count)
		{
			if (index == 0) return xRange.Min;
			else if (index == 1) return xRange.Max;
			else return xRange.Min + (index-1) * xRange.Length / (count - 1);
		}

		public override void Draw(Layer layer)
		{
			Range shownXRange;
			Pen pen = new Pen(Color);
			Brush brush = new SolidBrush(Color);
			shownXRange = layer.dataVisualiser.ShownXRange;
			var shownYRange = layer.YRange;
			var image = layer.dataVisualiser.Size;
			var g = layer.dataVisualiser.g;

			double niceX = computeAxesLocation(shownXRange, layer.dataVisualiser.layerIndex, layer.dataVisualiser.layersCount);
			double niceY = shownYRange.Min;
			float distFromLeft = layer.GetPixel(new PointD(niceX, 0)).X;
			var font = new Font("Consolas", 10, FontStyle.Bold);

			g.DrawLine(pen, distFromLeft, 0, distFromLeft, image.Height);

			int shiftLeft = 0;
			if (distFromLeft + 40 > image.Width) shiftLeft = 50;

			// draw Y axes
			foreach (var y in shownYRange.NicePoints())
			{
				float yPixel = layer.GetPixel(new PointD(0, y)).Y;
				g.DrawLine(pen, distFromLeft - 10, yPixel, distFromLeft + 10, yPixel);
				g.DrawString(y.ToString(), font, brush, distFromLeft + 7 - shiftLeft, yPixel - 7);
			}
			foreach (var y in shownYRange.MoreNicePoints())
			{
				float yPixel = layer.GetPixel(new PointD(0, y)).Y;
				g.DrawLine(pen, distFromLeft - 5, yPixel, distFromLeft + 5, yPixel);
			}
		}

		public override Range GetRange()
		{
			return Range.Empty;
		}

		public override Range GetYRange(Range xRange)
		{
			return Range.Empty;
		}
	}
}
