using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Utils.GUI;
using Utils.ExtensionMethods;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.Visualisation
{
	public class PlotItem<T>
	{
		public readonly Drawable Drawable;
		public readonly string Name;
		public T Tag;
		public PlotItem(
			Drawable drawable,
			string name,
			T tag
		)
		{
			this.Drawable = drawable;
			this.Name = name;
			this.Tag = tag;
		}
	}

	public partial class SmartVisualiser<T> : UserControl
	{
		public static void MultipleAxesDemo()
		{
			var sm = new SmartVisualiser<object>();
			var unitLayer = new Layer(sm.dataVisualiser);
			var inf0 = new Layer(sm.dataVisualiser);
			var infInf = new Layer(sm.dataVisualiser);
			var tanLayer = new Layer(sm.dataVisualiser);
			sm.dataVisualiser.AddLayer(unitLayer);
			sm.dataVisualiser.AddLayer(inf0);
			sm.dataVisualiser.AddLayer(infInf);
			sm.dataVisualiser.AddLayer(tanLayer);
			var sin = new Func(Math.Sin, sm.dataVisualiser.GenerateColor());
			var cos = new Func(Math.Cos, sm.dataVisualiser.GenerateColor());
			var x2 = new Func(x => x * x, sm.dataVisualiser.GenerateColor());
			var x3 = new Func(x => x * x * x, sm.dataVisualiser.GenerateColor());
			var tan = new Func(Math.Tan, sm.dataVisualiser.GenerateColor());
			unitLayer.Add(sin);
			unitLayer.Add(cos);
			inf0.Add(x2);
			infInf.Add(x3);
			tanLayer.Add(tan);
			sm.Add(new PlotItem<object>(sin, "sin", null));
			sm.Add(new PlotItem<object>(cos, "cos", null));
			sm.Add(new PlotItem<object>(x2, "x^2", null));
			sm.Add(new PlotItem<object>(x3, "x^3", null));
			sm.Add(new PlotItem<object>(tan, "tan", null));
			new ControlViewer("pokus", sm).ShowDialog();
		}

		public event DataVisualiserComponent.MyMouseEventHandler MyClickEvent = delegate { };
		public event DataVisualiserComponent.MyMouseEventHandler MyMouseMoveEvent = delegate { };
		GridSelector<PlotItem<T>> gridSelector;

		//bool shown1stTime = false;
		//int showColumnIndex = 0;

		public SmartVisualiser(params (string,Action<T>)[] contextMenuItems)
		{
			InitializeComponent();
			gridSelector = new GridSelector<PlotItem<T>>();
			gridSelector.Data = new List<PlotItem<T>>();
			gridSelector.RowAdapter = new RowAdapter<PlotItem<T>>(
				new List<Column<PlotItem<T>>>() {
					new CheckColumn<PlotItem<T>>(
						"show", 0,
						item => item.Drawable.Visible,
						(item, value) => item.Drawable.Visible = value
					),
					new ColorColumn<PlotItem<T>>("color", 60,
						item => item.Drawable.Color,
						(item, value) => item.Drawable.Color = value
					),
					new TextColumn<PlotItem<T>>("name", 0, item => item.Name, true)
				},
				contextMenuItems.Map(pair => (pair.Item1,
					(Action<PlotItem<T>>)((
						PlotItem<T> plotItem) => pair.Item2(plotItem.Tag)
					)
				))
			);
			gridSelector.Dock = DockStyle.Fill;
			splitContainer1.Panel2.Controls.Add(gridSelector);
			gridSelector.ValueChanged += GridSelector_ValueChanged;
			//dataGridView1.RowsDefaultCellStyle.SelectionBackColor = System.Drawing.Color.Transparent;
			dataVisualiserComponent1.MyClickEvent += DataVisualiserComponent1_MyClickEvent;
			dataVisualiserComponent1.MyMouseMoveEvent += DataVisualiserComponent1_MyMouseMoveEvent;
		}

		private void GridSelector_ValueChanged(GridSelector<PlotItem<T>> sender, SelectionEventArgs<PlotItem<T>> e)
		{
			dataVisualiserComponent1.RefreshImage();
		}

		private void DataVisualiserComponent1_MyMouseMoveEvent(PointD coordinate)
		{
			MyMouseMoveEvent(coordinate);
		}

		private void DataVisualiserComponent1_MyClickEvent(PointD coordinate)
		{
			MyClickEvent(coordinate);
		}

		public DataVisualiser dataVisualiser { get => dataVisualiserComponent1.dataVisualiser; }

		public void Add(PlotItem<T> plotItem)
		{
			gridSelector.Data.Add(plotItem);
			/*var index = dataGridView1.Rows.Add();
			var row = dataGridView1.Rows[index];
			row.Tag = drawable;
			row.HeaderCell.Value = row.Index.ToString();
			row.Cells["name"].Value = name;
			var chk = ((DataGridViewCheckBoxCell)row.Cells["show"]);
			chk.Value = drawable.Visible;
			row.Cells["color"].Style.BackColor = drawable.Color;*/
		}

		public void RefreshTable()
		{
			gridSelector.Data = gridSelector.Data;
		}

		/*private void dataGridView1_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left && e.RowIndex != -1)
			{
				if (e.ColumnIndex == 1) {
					if (colorDialog1.ShowDialog() == DialogResult.OK)
					{
						var row = dataGridView1.Rows[e.RowIndex];
						row.Cells[e.ColumnIndex].Style.BackColor = colorDialog1.Color;
						((Drawable)row.Tag).Color = colorDialog1.Color;
						dataVisualiserComponent1.RefreshImage();
					}
				}
				dataGridView1.ClearSelection();
			}
		}

		private void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
		{
			if ((e.ColumnIndex == showColumnIndex) && (e.RowIndex != -1))
			{
				var row = dataGridView1.Rows[e.RowIndex];
				var chk = (DataGridViewCheckBoxCell)row.Cells[showColumnIndex];
				((Drawable)row.Tag).Visible = (bool)chk.Value;
				if (shown1stTime)
					dataVisualiserComponent1.RefreshImage();
			}
		}*/

		private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
		{
			//dataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit);
		}

		private void dataGridView1_VisibleChanged(object sender, EventArgs e)
		{
			//shown1stTime = true;
		}

		//private void dataGridView1_CellMouseUp(object sender, DataGridViewCellMouseEventArgs e)
		//{
		//	if ((e.ColumnIndex == showColumnIndex) && (e.RowIndex != -1))
		//	{
		//		dataGridView1.EndEdit();
		//	}
		//}

		public void RefreshImage()
		{
			dataVisualiserComponent1.RefreshImage();
		}
	}
}
