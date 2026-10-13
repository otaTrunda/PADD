using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Visualisation
{
	public class XAxe : Drawable
	{
		private DateTime? date0;

		public XAxe(Color? color = null) : base(color.HasValue ? color.Value : Color.Black) { }

		public void ShowAsDate(DateTime startDate)
		{
			this.date0 = startDate;
		}

		public override void Draw(Layer layer)
		{
			Range shownXRange;
			Pen pen = new Pen(Color);
			Brush brush = new SolidBrush(Color);
			if (!date0.HasValue) shownXRange = layer.dataVisualiser.ShownXRange;
			else shownXRange = new DateRange(layer.dataVisualiser.ShownXRange, date0.Value);
			var shownYRange = layer.YRange;
			var image = layer.dataVisualiser.Size;
			var g = layer.dataVisualiser.g;

			double niceX = shownXRange.Min;
			double niceY = shownYRange.Min;

			float distFromLeft = layer.GetPixel(new PointD(niceX, 0)).X;
			float distFromTop = layer.GetPixel(new PointD(0, niceY)).Y;
			var font = new Font("Consolas", 10, FontStyle.Bold);
			g.DrawLine(pen, 0, distFromTop, image.Width, distFromTop);
			g.DrawLine(pen, distFromLeft, 0, distFromLeft, image.Height);

			// draw X axes
			foreach (var x in shownXRange.NicePoints())
			{
				float xPixel = layer.GetPixel(new PointD(x, 0)).X;
				g.DrawLine(new Pen(Color.Black), xPixel, distFromTop - 10, xPixel, distFromTop + 10);
				int shiftUp = 0;
				if (distFromTop + 10 > image.Height) shiftUp = 15;
				g.DrawString(shownXRange.PointToString(x), font, brush, xPixel, distFromTop - shiftUp);
			}
			foreach (var x in shownXRange.MoreNicePoints())
			{
				float xPixel = layer.GetPixel(new PointD(x, 0)).X;
				g.DrawLine(pen, xPixel, distFromTop - 5, xPixel, distFromTop + 5);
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
