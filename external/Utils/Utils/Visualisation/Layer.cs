using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace Utils.Visualisation
{
	/// <summary>
	///		A layer is a set of drawables sharing Y axe
	///		User zooming in davaVisualiser selects range on X axe.
	/// </summary>
	public class Layer
	{
		internal List<Drawable> drawables = new List<Drawable>();
		private static Range defaultYRange = new Range(-10, 10);
		private YAxe yAxe = new YAxe();
		public YAxe YAxe => yAxe;
		internal DataVisualiser dataVisualiser;

		public Layer(DataVisualiser dataVisualiser, params Drawable[] drawables)
		{
			this.dataVisualiser = dataVisualiser;
			foreach (var drawable in drawables)
			{
				Add(drawable);
			}
		}

		public Range YRange = defaultYRange;

		public void estimateYRange(Image image)
		{
			YRange = Range.Union((
				from dr in drawables
				where dr.Visible
				select dr.GetYRange(dataVisualiser.ShownXRange, image.Width)
			).ToList());
			if (YRange.Length <= 0) YRange = defaultYRange;
		}

		public PointF GetPixel(PointD p1)
		=> p1.ToPoint(dataVisualiser.ShownXRange, YRange, dataVisualiser.Size);

		public PointD PixelToData(PointF p)
		{
			return new PointD(
				dataVisualiser.ShownXRange.FromPixel(p.X, dataVisualiser.Size.Width),
				YRange.FromPixel(dataVisualiser.Size.Height - 1 - p.Y, dataVisualiser.Size.Height)
			//YRange.Max - ((double)p.Y / (Size.Height-1))*YRange.Length
			);
		}

		public void DrawLine(PointD p1, PointD p2, Pen pen)
		{
			// TODO skip drawing if line doesn't cross the shown area.
			dataVisualiser.g.DrawLine(pen, p1.ToPoint(dataVisualiser.ShownXRange, YRange, dataVisualiser.Size), p2.ToPoint(dataVisualiser.ShownXRange, YRange, dataVisualiser.Size));
		}

		public void DrawRectangle(PointD p1, PointD p2, Brush brush)
		{
			Point topLeft = p1.ToPoint(dataVisualiser.ShownXRange, YRange, dataVisualiser.Size);
			Point bottomRight = p2.ToPoint(dataVisualiser.ShownXRange, YRange, dataVisualiser.Size);
			dataVisualiser.g.FillRectangle(brush, topLeft.X, topLeft.Y, bottomRight.X - topLeft.X + 1, bottomRight.Y - topLeft.Y + 1);
		}

		public void DrawPoint(PointD point, Pen pen, float dataPointsDiameter = 5)
		{
			PointF coordinate = GetPixel(point);
			dataVisualiser.g.DrawEllipse(pen,
				coordinate.X - dataPointsDiameter / 2,
				coordinate.Y - dataPointsDiameter / 2,
				dataPointsDiameter,
				dataPointsDiameter
			);
		}

		public void Add(Drawable drawable)
		{
			dataVisualiser.drawableAdded = true;
			this.drawables.Add(drawable);
			drawable.RangeChangedEvent += Drawable_RangeChangedEvent;
			dataVisualiser.XRange = Range.Union(new[] { dataVisualiser.XRange, drawable.GetRange() });
		}

		private void Drawable_RangeChangedEvent()
		{
			dataVisualiser.drawableChanged = true;
		}

		public bool IsSomethingVisible()
		{
			return !drawables.All(dr => !dr.Visible || dr == yAxe);
		}
	}
}
