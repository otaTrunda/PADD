using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;

namespace Utils.Visualisation
{
	/// <summary>
	///		A drawable can be drawn on a layer.
	/// </summary>
	public abstract class Drawable
	{
		private Color color;
		public Color Color {
			get => color;
			set {
				color = value;
				RangeChanged();
			}
		}

		private bool visible = true;
		public bool Visible
		{
			get => visible;
			set {
				visible = value;
				RangeChanged();
			}
		}

		public delegate void VoidMetod();
		public event VoidMetod RangeChangedEvent = delegate { };

		public abstract void Draw(Layer layer);
		public abstract Range GetRange();
		public abstract Range GetYRange(Range xRange);
		public virtual Range GetYRange(Range xRange, int width) => GetYRange(xRange);

		public Drawable(Color color)
		{
			this.Color = color;
		}

		protected void RangeChanged()
		{
			RangeChangedEvent();
		}
	}
}
