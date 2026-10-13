using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using Utils;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.Visualisation
{
	public class DataVisualiser
	{
		public delegate void ZoomChangedDelegate(Range range);
		public event ZoomChangedDelegate ZoomChangedEvent;

		internal bool drawableAdded = true;
		internal bool drawableChanged = true;
		private bool zoomChanged = true;
		private double zoom;
		private double shift;
		private Color backgroundColor = Color.White;
		private static List<Color> colors;
		private int nColors = 0;
		private static double zoomSpeed = Math.Pow(2, 0.25 / 120);
		private static Range defaultRange = new Range(-10, 10);
		public Range ShownXRange { get; internal set; } = defaultRange;
		public Range XRange { get; internal set; } = Range.Empty;

		internal Layer FirstLayer => layers[0];
		private List<Layer> layers = new List<Layer>();
		public XAxe XAxe { get; } = new XAxe();

		static DataVisualiser()
		{
			colors = new List<Color> { Color.Blue, Color.Red, Color.Green, Color.Brown, Color.Purple, Color.Orange, Color.Yellow, Color.Violet, Color.DarkBlue };
			foreach (Color color in new ColorConverter().GetStandardValues())
			{
				colors.Add(color);
			}
		}

		public List<Layer> GetAllLayers()
		{
			return layers;
		}

		public void AddLayer(Layer layer)
		{
			layers.Add(layer);
		}

		public void ResetView()
		{
			drawableAdded = true;
			ZoomChangedEvent(XRange.Length <= 0 ? defaultRange : XRange);
		}

		public DataVisualiser(/*params Layer[] layers*/)
		{
			ZoomChangedEvent += DataVisualiser_ZoomChangedEvent;
			//this.layers.AddRange(layers);
		}

		private void DataVisualiser_ZoomChangedEvent(Range range)
		{
			
		}

		public Size Size = new Size(1024, 768);

		public void Zoom(PointF location, double delta)
		{
			var record = layers[0].PixelToData(location);
			zoom += delta;
			//shift -= record[0]*(Math.Pow(zoomSpeed,delta)-1);
			double multiplier = Math.Pow(zoomSpeed, zoom);
			double length = XRange.Length <= 0 ? defaultRange.Length : XRange.Length;
			length /= multiplier;
			shift = record.X - (record.X - shift) / Math.Pow(zoomSpeed, delta);
			ShownXRange = new Range(shift, shift + length);
			zoomChanged = true;
			if (delta != 0)
				ZoomChangedEvent(ShownXRange);
		}

		public void RecomputeXRange()
		{
			XRange = Range.Union((
				from layer in layers
				from dr in layer.drawables
				where dr.Visible
				select dr.GetRange()
			).ToList());
		}

		private void estimateXRange()
		{
			if (XRange.Length <= 0) ShownXRange = defaultRange;
			else ShownXRange = XRange;
			shift = ShownXRange.Min;
			zoom = 0;
		}

		public void SetFirstDate(DateTime startDate)
		{
			XAxe.ShowAsDate(startDate);
		}

		private void estimateRanges(Image image)
		{
			if (drawableAdded)
			{
				if (drawableChanged) RecomputeXRange();
				drawableAdded = false;
				estimateXRange();
				foreach (var layer in layers)
					layer.estimateYRange(image);
			}
			else
			{
				if (zoomChanged || drawableChanged)
				{
					zoomChanged = false;
					drawableChanged = false;
					foreach (var layer in layers)
						layer.estimateYRange(image);
				}
			}
		}

		public Color GenerateColor()
		{
			return colors[nColors++];
		}

		internal Graphics g;
		internal int layerIndex;
		internal int layersCount;

		private void countVisibleLayers()
		{
			layersCount = 0;
			foreach (var layer in layers)
			{
				if (layer.IsSomethingVisible())
					layersCount++;
			}
		}

		public Image GetImage()
		{
			var image = new Bitmap(Size.Width, Size.Height);
			g = Graphics.FromImage(image);
			g.Clear(backgroundColor);
			estimateRanges(image);

			countVisibleLayers();
			foreach (var layer in layers)
			{
				if (layer.IsSomethingVisible())
				{
					foreach (var drawable in layer.drawables)
					{
						if (drawable.Visible)
							drawable.Draw(layer);
					}
					layerIndex++;
				}
			}
			layerIndex = 0;
			foreach (var layer in layers)
			{
				if (layer.IsSomethingVisible())
				{
					var drawable = layer.YAxe;
					if (drawable.Visible)
						drawable.Draw(layer);
					layerIndex++;
				}
			}
			if (layers.Count == 0)
			{
				// This is comented because of designer, but should be uncomented later
				// throw new Exception("Picture doesn't have any layers to show.");
				return image;
			}
			XAxe.Draw(layers[0]);

			return image;
		}

		public void SetRange(Range newRange)
		{
			Range tmp = XRange.Length <= 0 ? defaultRange : XRange;
			double quotient = tmp.Length / newRange.Length;
			zoom = Math.Log(quotient, zoomSpeed);
			shift = newRange.Min;
			Zoom(new PointF(), 0);
		}
	}
}
