using System;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using UtilsNetStandard.ExtensionMethods;
using System.Linq;

namespace UtilsNetStandard
{
	public class FilterReverseDrawer
	{
		readonly Graphics g;

		readonly Color emptyColor = Color.WhiteSmoke, fullColor = Color.Black;

		int maxCategories, seriesCount;

		readonly int width, height;
		float tileSize;

		public FilterReverseDrawer(Bitmap image)
		{
			this.g = Graphics.FromImage(image);

			this.width = image.Width;
			this.height = image.Height;
		}

		public void Draw(List<Dictionary<int, int>> result, double initialVal, double stepSize)
		{
			var minmax = result.GetMinMax(q => q.Keys.Min(), q => q.Keys.Max());
			this.maxCategories = Math.Max(Math.Abs(minmax.min), Math.Abs(minmax.max));
			this.tileSize = Math.Min(this.width / (float)result.Count, (float)this.height / (maxCategories * 2 + 1));
			this.seriesCount = result[0].Values.Sum();

			g.Clear(emptyColor);
			for (int i = 0; i < result.Count; i++)
			{
				foreach (var item in result[i].Keys)
				{
					var color = DrawingUtils.ShiftColor(emptyColor, fullColor, 0d, seriesCount, result[i][item]);
					g.FillRectangle(new SolidBrush(color), i * tileSize, (maxCategories - item) * tileSize, tileSize - 1, tileSize - 1);
				}
			}
		}
	}
}
