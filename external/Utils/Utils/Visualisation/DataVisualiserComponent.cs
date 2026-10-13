using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Utils.Visualisation
{
	public partial class DataVisualiserComponent : UserControl
	{
		public bool loaded = false;
		public delegate void MyMouseEventHandler(PointD coordinate);

		public event MyMouseEventHandler MyClickEvent;
		public event MyMouseEventHandler MyMouseMoveEvent = delegate { };

		public DataVisualiser dataVisualiser = new DataVisualiser();
		public Image Image { get => pictureBox1.Image; }
		public XAxe XAxe => dataVisualiser.XAxe;

		private void SaveImageClick(object sender, EventArgs e)
		{
			if (saveFileDialog1.ShowDialog() == DialogResult.OK)
			{
				dataVisualiser.GetImage().Save(saveFileDialog1.FileName);
			}
		}

		private void CopyDataToClipboard(object sender, EventArgs e)
		{
			var drawables = dataVisualiser.GetAllLayers().SelectMany(q => q.drawables);
			StringBuilder sb = new StringBuilder();

			foreach (var item in drawables)
			{
				if (item is Serie)
				{
					Serie s = item as Serie;
					sb.AppendLine(string.Join("\t", s.Data));
				}
			}
			Clipboard.SetText(sb.ToString());
		}

		private void ResetViewClick(object sender, EventArgs e)
		{
			dataVisualiser.ResetView();
			RefreshImage();
		}

		private void DataVisualiserComponent_MouseWheel(object sender, MouseEventArgs e)
		{
			dataVisualiser.Zoom(e.Location, e.Delta);
			RefreshImage();
		}

		public DataVisualiserComponent()
		{
			InitializeComponent();
			ContextMenu cm = new ContextMenu();
			cm.MenuItems.Add("Save image", new EventHandler(SaveImageClick));
			cm.MenuItems.Add("Reset view", new EventHandler(ResetViewClick));
			cm.MenuItems.Add("Copy data", new EventHandler(CopyDataToClipboard));
			pictureBox1.ContextMenu = cm;
			this.MouseWheel += DataVisualiserComponent_MouseWheel;
			this.MyClickEvent += DataVisualiserComponent_MyClickEvent;
		}

		private void DataVisualiserComponent_MyClickEvent(PointD coordinate)
		{
			// this must be empty and asociated with MyClickEvent, because
			// MyClickEvent cannot be null
		}

		private void DataVisualiserComponent_Load(object sender, EventArgs e)
		{
			loaded = true;
			RefreshImage();
		}

		public void RefreshImage()
		{
			if (loaded)
				pictureBox1.Image = dataVisualiser.GetImage();
		}

		private void pictureBox1_SizeChanged(object sender, EventArgs e)
		{
			dataVisualiser.Size = pictureBox1.Size;
			RefreshImage();
		}

		private void pictureBox1_MouseClick(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
				MyClickEvent(dataVisualiser.FirstLayer.PixelToData(e.Location));
		}

		private double downX;
		private void pictureBox1_MouseDown(object sender, MouseEventArgs e)
		{
			downX = dataVisualiser.FirstLayer.PixelToData(e.Location).X;
		}

		private void pictureBox1_MouseUp(object sender, MouseEventArgs e)
		{
			double shiftLeft = downX - dataVisualiser.FirstLayer.PixelToData(e.Location).X;
			dataVisualiser.SetRange(
				new Range(dataVisualiser.ShownXRange.Min + shiftLeft, dataVisualiser.ShownXRange.Max + shiftLeft)
			);
			// Zooming by double.Epsilon, raises ZoomChangeEvent.
			// Zooming by zero doesn't raise it.
			// Method SetRange internally uses Zoom.
			// Since SetRange is public someone might call it when handling
			// ZoomChangeEvent, which could lead to infinite recursion.
			// Sample scenario is PriceChangeFilters with two DataVisualiser
			// which should have the same Zoom. Setting Range on one of then sets zoom
			// on the other which then changes zoom on the first one etc.
			dataVisualiser.Zoom(new PointF(0, 0), double.Epsilon);
			RefreshImage();
		}

		private void pictureBox1_MouseMove(object sender, MouseEventArgs e)
		{
			MyMouseMoveEvent(dataVisualiser.FirstLayer.PixelToData(e.Location));
		}
	}
}
