using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using Utils.MachineLearning;

namespace Utils.Visualisation
{
	public class DataAndContourPlot : Drawable
	{
		public DataAndContourPlot() : base(Color.Transparent) { }

		private Color negativeColor = Color.Red,
			positiveColor = Color.Green,
			neutralColor = Color.Yellow,
			backGroundColor = Color.White;
		//float dataPointsDiameter = 15;
		public float GridPointsDiameter = 5;
		public int GridPointsDistances = 5;
		float pointsLineWidth = 5;
		public Range OutputRange = new Range(-10, 10);

		private List<TrainingSample> data = new List<TrainingSample>();
		public List<TrainingSample> Data
		{
			get => data;
			set
			{
				data = value;
				RangeChanged();
			}
		}
		public Func<ICollection<double[]>, IEnumerable<double[]>> Map = null;

		private void estimateOutputRange()
		{
			if (Data.Count >= 2)
			{
				OutputRange = Range.FromSequence(Data.Select(record => record.targets[0]).ToArray());
			}
		}

		public override Range GetRange()
		=> Range.FromSequence(Data.Select(data => data.inputs[0]).ToArray())
			.Multiply(1.1);

		public override Range GetYRange(Range xRange)
		=> Range.FromSequence(
			Data
			.Select(data => data.inputs)
			.Where(point => (point[0] >= xRange.Min) && (point[0] <= xRange.Max))
			.Select(point => point[1])
			.ToArray()
		).Multiply(1.1);

		/// <summary>
		/// Min value = -10, max value = 10. Mixes two colors in ratio given by value.
		/// </summary>
		/// <param name="value"></param>
		/// <returns></returns>
		private Color getColorByValue(double[] targets)
		{
			double value = targets[0];
			if (value > OutputRange.Max)
				value = OutputRange.Max;
			if (value < OutputRange.Min)
				value = OutputRange.Min;

			double middleOutput = OutputRange.Middle;
			double distFromMiddle = OutputRange.Length / 2;

			if (value > middleOutput)
			{
				double firstColorCoeff = 1 - (value - middleOutput) / distFromMiddle;
				return Color.FromArgb((int)(neutralColor.R * firstColorCoeff + positiveColor.R * (1 - firstColorCoeff)),
					(int)(neutralColor.G * firstColorCoeff + positiveColor.G * (1 - firstColorCoeff)),
					(int)(neutralColor.B * firstColorCoeff + positiveColor.B * (1 - firstColorCoeff)));
			}
			if (value < middleOutput)
			{
				double firstColorCoeff = -(value - middleOutput) / distFromMiddle;
				return Color.FromArgb((int)(negativeColor.R * firstColorCoeff + neutralColor.R * (1 - firstColorCoeff)),
					(int)(negativeColor.G * firstColorCoeff + neutralColor.G * (1 - firstColorCoeff)),
					(int)(negativeColor.B * firstColorCoeff + neutralColor.B * (1 - firstColorCoeff)));
			}
			else if (value == double.NaN)
				throw new Exception();
			else return neutralColor;
		}

		private void drawGridPoint(PointF point, double[] value, Graphics g)
		{
			g.FillEllipse(new SolidBrush(getColorByValue(value)), point.X - GridPointsDiameter / 2, point.Y - GridPointsDiameter / 2, GridPointsDiameter, GridPointsDiameter);
		}

		public void setGranularity(int granularity)
		{
			this.GridPointsDistances = granularity;
			GridPointsDiameter = Math.Max(5, (int)(granularity * 0.8));
		}

		private void drawDataPoint(int index, Layer layer)
		{
			double[] targets = Data[index].targets;
			var pen = new Pen(getColorByValue(targets), pointsLineWidth);
			layer.DrawPoint(new PointD(Data[index].inputs), pen);
		}

		public void drawDataPoints(Layer layer)
		{
			for (int i = 0; i < Data.Count; i++)
				drawDataPoint(i, layer);
		}

		public void drawMap(Layer layer)
		{
			if (Map == null) return;
			var gridPoints = enumerateGridPoints(layer);
			var gridPointsAsFeatures = gridPoints
				.Select(point => point.ToFeatureArray());
			var results = Map(gridPointsAsFeatures.ToList()).ToList();

			int count = 0;
			foreach (var gridPoint in gridPoints)
			{
				double[] res = results[count];
				drawGridPoint(layer.GetPixel(gridPoint), res, layer.dataVisualiser.g);
				count++;
			}
		}

		protected IEnumerable<PointD> enumerateGridPoints(Layer layer)
		{
			for (int x = 0; x < layer.dataVisualiser.Size.Width; x += GridPointsDistances)
				for (int y = 0; y < layer.dataVisualiser.Size.Height; y += GridPointsDistances)
					yield return layer.PixelToData(new PointF(x, y));
		}

		public override void Draw(Layer layer)
		{
			estimateOutputRange();
			drawMap(layer);
			drawDataPoints(layer);
		}
	}
}
