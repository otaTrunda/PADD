using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using UtilsNetStandard.ExtensionMethods;

namespace UtilsNetStandard
{
	public static class DrawingUtils
	{
		public static Color ShiftColor(Color minC, Color neutralC, Color maxC, float minVal, float neutralVal, float maxVal, float currentVal)
		{
			if (currentVal < neutralVal)
				return ShiftColor(minC, neutralC, minVal, neutralVal, currentVal);
			if (currentVal == neutralVal)
				return neutralC;
			else return ShiftColor(neutralC, maxC, neutralVal, maxVal, currentVal);
		}

		public static Color ShiftColor(Color minC, Color neutralC, Color maxC, double minVal, double neutralVal, double maxVal, double currentVal)
		{
			if (currentVal < neutralVal)
				return ShiftColor(minC, neutralC, minVal, neutralVal, currentVal);
			if (currentVal == neutralVal)
				return neutralC;
			else return ShiftColor(neutralC, maxC, neutralVal, maxVal, currentVal);
		}

		public static Color ShiftColor(Color minColor, Color maxColor, float minVal, float maxVal, float currentVal)
		{
			if (minVal >= maxVal)
				return minColor;

			if (currentVal < minVal)
				currentVal = minVal;
			if (currentVal > maxVal)
				currentVal = maxVal;

			float firstWeigth = (maxVal - currentVal) / (maxVal - minVal);
			float secondWeigth = (currentVal - minVal) / (maxVal - minVal);
			Color intermediate = Color.FromArgb((int)(minColor.R * firstWeigth + maxColor.R * secondWeigth),
				(int)(minColor.G * firstWeigth + maxColor.G * secondWeigth),
				(int)(minColor.B * firstWeigth + maxColor.B * secondWeigth));
			return intermediate;
		}

		public static Color ShiftColor(Color minColor, Color maxColor, double minVal, double maxVal, double currentVal)
		{
			if (minVal >= maxVal)
				return minColor;

			if (currentVal < minVal)
				currentVal = minVal;
			if (currentVal > maxVal)
				currentVal = maxVal;

			double firstWeigth = (maxVal - currentVal) / (maxVal - minVal);
			double secondWeigth = (currentVal - minVal) / (maxVal - minVal);
			Color intermediate = Color.FromArgb((int)(minColor.R * firstWeigth + maxColor.R * secondWeigth),
				(int)(minColor.G * firstWeigth + maxColor.G * secondWeigth),
				(int)(minColor.B * firstWeigth + maxColor.B * secondWeigth));
			return intermediate;
		}

		public static Bitmap MergeImages(IEnumerable<Bitmap> images)
		{
			var enumerable = images as IList<Bitmap> ?? images.ToList();

			var width = 0;
			var height = 0;

			foreach (var image in enumerable)
			{
				width += image.Width;
				height = image.Height > height
					? image.Height
					: height;
			}

			var bitmap = new Bitmap(width, height);
			using (var g = Graphics.FromImage(bitmap))
			{
				var localWidth = 0;
				foreach (var image in enumerable)
				{
					g.DrawImage(image, localWidth, 0);
					localWidth += image.Width;
				}
			}
			return bitmap;
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="array"></param>
		/// <param name="img"></param>
		/// <param name="minTileSize"></param>
		/// <param name="maxTileSize"></param>
		/// <param name="drawNumericValues"></param>
		/// <param name="minBound"></param>
		/// <param name="maxBound"></param>
		/// <param name="clear">If se to true, the <paramref name="clearColor"/> will be used to clear the image before painting</param>
		/// <param name="clearColor">Color to use for clearing. Default value is white</param>
		public static void draw2DArray(float[,] array, Image img, int minTileSize = 1, int maxTileSize = 100, bool drawNumericValues = true, 
			float minBound = -1f, float maxBound = 1f, bool clear = true, Color clearColor = default)
		{
			Graphics g = Graphics.FromImage(img);
			if (clear)
			{
				if (clearColor == default)
					g.Clear(Color.White);
				else
					g.Clear(clearColor);
			}
			Rectangle r = new Rectangle(0, 0, img.Width, img.Height);
			draw2DArrayIntoRectangle(array, r, g, minTileSize, maxTileSize, drawNumericValues, minBound, maxBound);
		}

		private static void draw2DArrayIntoRectangle(float[,] array, Rectangle r, Graphics g, int minTileSize = 1, int maxTileSize = 100, bool drawNumericValues = true,
			float minBound = -1f, float maxBound = 1f)
		{
			Color minColor = Color.Red,
				mediumColor = Color.White,
				maxColor = Color.Green;

			float tileWidth = (float)r.Width / array.GetLength(0);
			float tileHeight = (float)r.Height / array.GetLength(1);

			if (tileWidth < minTileSize)
				tileWidth = minTileSize;
			if (tileWidth > maxTileSize)
				tileWidth = maxTileSize;

			if (tileHeight < minTileSize)
				tileHeight = minTileSize;
			if (tileHeight > maxTileSize)
				tileHeight = maxTileSize;

			var bounds = array.GetValuesRange();
			//if (bounds.max < maxBound)
			//	bounds.max = maxBound;

			//if (bounds.min > minBound)
			//	bounds.min = minBound;

			if (bounds.min < 0 && bounds.max > 0 && bounds.min > -bounds.max)
				bounds.min = -bounds.max;

			if (bounds.min < 0 && bounds.max > 0 && bounds.max < -bounds.min)
				bounds.max = -bounds.min;

			var textSize = tileWidth / 4;
			if (textSize > 20)
				textSize = 20;

			for (int i = 0; i < array.GetLength(0); i++)
			{
				for (int j = 0; j < array.GetLength(1); j++)
				{
					var color = ShiftColor(minColor, mediumColor, maxColor, bounds.min, 0, bounds.max, array[i, j]);
					if (i * tileWidth + r.Left < r.Right && j * tileHeight + r.Top < r.Bottom)
					{
						g.FillRectangle(new SolidBrush(color), i * tileWidth + r.Left, j * tileHeight + r.Top, tileWidth, tileHeight);
						if (drawNumericValues && textSize >= 6)
							g.DrawString(array[i, j].ToString(), new Font("Arrial", textSize), Brushes.Black, new RectangleF(i * tileWidth + r.Left, j * tileHeight + r.Top, tileWidth, tileHeight));
					}
				}
			}
		}

		public static void drawSeveralArrays(List<float[,]> arrays, Image img, int minTileSize = 1, int maxTileSize = 100, bool drawNumericValues = true,
			float minBound = -1f, float maxBound = 1f, bool clear = true, Color clearColor = default)
		{
			if (arrays.Count == 0)
				return;

			int totalSizeX = img.Width, totalSizeY = img.Height;
			int arraySizeX = arrays.First().GetLength(0), arraySizeY = arrays.First().GetLength(1);

			int itemsToTakeWidth = (int)Math.Ceiling(Math.Sqrt((totalSizeX * arraySizeY * arrays.Count) / (totalSizeY * arraySizeX)));
			if (itemsToTakeWidth <= 0)
				itemsToTakeWidth = 1;

			int itemsToTakeHeight = (int)Math.Ceiling(arrays.Count / (double)itemsToTakeWidth);

			int rectangleWidth = img.Width / ( itemsToTakeWidth);
			int rectangleHeight = img.Height / (itemsToTakeHeight);

			Graphics g = Graphics.FromImage(img);
			if (clear)
			{
				if (clearColor == default)
					g.Clear(Color.White);
				else
					g.Clear(clearColor);
			}

			int index = 0;
			for (int i = 0; i < itemsToTakeWidth; i++)
			{
				for (int j = 0; j < itemsToTakeHeight; j++)
				{
					if (index >= arrays.Count)
						break;
					Rectangle r = new Rectangle(i * rectangleWidth, j * rectangleHeight, rectangleWidth, rectangleHeight);
					draw2DArrayIntoRectangle(arrays[index], r, g, minTileSize, maxTileSize, drawNumericValues, minBound, maxBound);
					g.DrawRectangle(Pens.Black, r);
					index++;
				}
			}
		}

	}
}
