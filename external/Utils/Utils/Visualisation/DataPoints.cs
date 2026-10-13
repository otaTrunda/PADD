using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace Utils.Visualisation
{
	/// <summary>
	///		A drawable representing a set of points.
	/// </summary>
	public class DataPoints : Drawable
	{
		IList<PointD> data;
		public IList<PointD> Data
		{
			get => data;
			set
			{
				data = value;
				RangeChanged();
			}
		}

		public DataPoints(IList<PointD> data, Color color)
			: base(color)
		{
			this.data = data;
		}

		public override void Draw(Layer layer)
		{
			var pen = new Pen(Color);
			foreach (var point in data)
			{
				layer.DrawPoint(point, pen);
			}
		}

		public override Range GetRange()
		=> Range.FromSequence(data.Select(point => point.X).ToList());

		public override Range GetYRange(Range xRange)
		=> Range.FromSequence(
			data.Where(point => xRange.Contains(point.X))
			.Select(point => point.Y)
			.ToArray()
		);
	}
}
