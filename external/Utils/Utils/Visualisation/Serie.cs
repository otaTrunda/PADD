using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace Utils.Visualisation
{
	public class Serie : Drawable
	{
		IList<double> data;
		public IList<double> Data
		{
			get => data;
			set
			{
				data = value;
				end = start + (data.Count - 1) * step;
				RangeChanged();
			}
		}
		private readonly double start, step;
		private double end;
		public Serie(IList<double> data, Color color, double start = double.NaN, double step = double.NaN, double end = double.NaN)
			: base(color)
		{
			// if all is specified
			if (!double.IsNaN(start) && !double.IsNaN(end) && !double.IsNaN(step))
			{
				if (end != start + step * (data.Count - 1))
					throw new ArgumentException();
			}
			else // if something is not specified
			{
				// two or three parameters unspecified, filling default
				if (double.IsNaN(start) && double.IsNaN(end) && !double.IsNaN(step))
					start = 0;
				else if (double.IsNaN(start) && !double.IsNaN(end) && double.IsNaN(step))
					step = 1;
				else if (!double.IsNaN(start) && double.IsNaN(end) && double.IsNaN(step))
					step = 1;
				else if (double.IsNaN(start) && double.IsNaN(end) && double.IsNaN(step))
				{
					start = 0;
					step = 1;
					end = data.Count - 1;
				}
				// one parameter unspecified, computing the third
				if (double.IsNaN(end)) end = start + step * (data.Count - 1);
				if (double.IsNaN(start)) start = end - step * (data.Count - 1);
				if (double.IsNaN(step))
				{
					if (data.Count > 1) step = (end - start) / (data.Count - 1);
					else step = 1;
				}
			}
			this.start = start;
			this.step = step;
			this.end = end;
			this.data = data;
		}

		public override void Draw(Layer layer)
		{
			Pen pen = new Pen(Color);
			for (int i = 0; i < Data.Count - 1; i++)
			{
				if (!double.IsNaN(Data[i]) && !double.IsNaN(Data[i + 1]))
					layer.DrawLine(
						new PointD(start + i * step, Data[i]),
						new PointD(start + (i + 1) * step, Data[i + 1]),
						pen
					);
			}
		}

		public override Range GetRange()
		{
			return new Range(start, end);
		}

		public override Range GetYRange(Range xRange)
		{
			// This scales the image with regards to fit first and last unseen point.
			// This can be seen when serie is extremely zoomed showing 0 or 1 data points
			// then the shown line does not leave the image in the corner but somewhere in the middle.
			// This method could be changed to linearly aproximate the serie
			// between datapoint so that y range is exactly showing only line
			// between points
			int startIndex = (int)Math.Floor((xRange.Min - start) / step);
			int endIndex = Data.Count - 1 - (int)Math.Floor((end - xRange.Max) / step);
			if (startIndex < 0) startIndex = 0;
			if (endIndex > Data.Count - 1) endIndex = Data.Count - 1;
			int count = endIndex - startIndex + 1;
			if ((startIndex >= Data.Count) || (endIndex < 0)) count = 0;
			return Range.FromSequence(
				Enumerable.Range(startIndex, count)
				.Select(i => Data[i])
				.ToList()
			);
		}
	}
}
