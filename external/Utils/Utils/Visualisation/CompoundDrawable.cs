using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.Visualisation
{
	/// <summary>
	///		CompoundDrawable is a Drawable which consist from several inner drawable.
	///		Its ranges are union of inner drawable ranges.
	/// </summary>
	class CompoundDrawable : Drawable
	{
		Drawable[] drawables;
		public CompoundDrawable(params Drawable[] drawables)
			: base(System.Drawing.Color.Red)
		{
			this.drawables = drawables;
		}

		public override void Draw(Layer layer)
		{
			foreach (var drawable in drawables)
			{
				drawable.Draw(layer);
			}
		}

		public override Range GetRange()
		{
			return Range.Union(drawables.Map(dr => dr.GetRange()));
		}

		public override Range GetYRange(Range xRange)
		{
			return Range.Union(drawables.Map(dr => dr.GetYRange(xRange)));
		}
	}
}
