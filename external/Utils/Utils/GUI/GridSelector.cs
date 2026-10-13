using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Utils.GUI
{
	/// <summary>
	///		This allows you to use grid view to show objects of generic type T.
	///		Inner gridView is private and by using this UserControl you do not heve so fine low level control over the component.
	///		You specify RowAdapter, Columns and context menu in symphatic functional and generic style.
	///		RowAdapters adapt T to rows. Context menu items run specified Action<T> on selected items etc.
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public partial class GridSelector<T> : UserControl
	{
		private int[] inversePermutation;
		protected int[] InversePermutation
		{
			get
			{
				if (inversePermutation == null)
				{
					int i = 0;
					inversePermutation = new int[dataGridView1.Rows.Count];
					foreach (var row in dataGridView1.Rows)
					{
						inversePermutation[(int)((DataGridViewRow)row).Tag] = i;
						i++;
					}
				}
				return inversePermutation;
			}
		}
		public bool HighlightHoveredRow { get; set; }
		private IList<T> data;
		public IList<T> Data {
			get => data;
			set
			{
				data = value;
				inversePermutation = null;
				if (data != null && rowAdapter != null)
					displayData();
			}
		}

		private bool changingHighlight = false;
		public int HighlightedIndex
		{
			set
			{

				//string val = value.ToString();
				//int i = 0;
				var selectedRow = dataGridView1.SelectedRows[0];

				changingHighlight = true;
				dataGridView1.CurrentCell = dataGridView1.Rows[InversePermutation[value]].Cells[1];
				

				//foreach (var row in dataGridView1.Rows)
				//{
				//	var r = (DataGridViewRow)row;
				//	bool selected = (string)r.HeaderCell.Value == val;
				//	if (selected)
				//	{
				//		dataGridView1.CurrentCell = dataGridView1.Rows[i].Cells[1];
				//	}
				//	i++;
				//}
				selectedRow.Selected = true;
				changingHighlight = false;
			}
		}

		private RowAdapter<T> rowAdapter;

		public delegate void GridSelectorEvent<S>(GridSelector<S> sender, SelectionEventArgs<S> e);
		public event GridSelectorEvent<T> SelectionChanged;
		public event GridSelectorEvent<T> HighlightChanged;
		public event GridSelectorEvent<T> ValueChanged = delegate {};

		public int SelectedIndex
		{
			get
			{
				if (dataGridView1.SelectedRows.Count == 0) return -1;
				return int.Parse((string)dataGridView1.SelectedRows[0].HeaderCell.Value);
			}
			set
			{
				//string val = value.ToString();
				//int nSelected = 0;
				dataGridView1.ClearSelection();
				dataGridView1.CurrentCell = null;

				int selectedIndex = -2;
				selectedIndex = InversePermutation[value];
				((DataGridViewRow)dataGridView1.Rows[selectedIndex]).Selected = true;

				/*int i = 0;
				foreach (var row in dataGridView1.Rows)
				{
					var r = (DataGridViewRow)row;
					bool selected = (string)r.HeaderCell.Value == val;
					r.Selected = selected;
					if (selected)
					{
						nSelected++;
						selectedIndex = i;
					}
					i++;
				}*/
				dataGridView1.CurrentCell = dataGridView1.Rows[selectedIndex].Cells[0];
				//MessageBox.Show(nSelected.ToString());
			}
		}

		public T Selected
		{
			get => dataGridView1.SelectedRows.Count == 0 ? default(T) :
				data[SelectedIndex];
		}

		public GridSelector(IList<T> data = null, RowAdapter<T> rowAdapter = null)
		{
			InitializeComponent();
			this.Data = data;
			this.RowAdapter = rowAdapter;

			/*int width = 0;
			foreach (DataGridViewColumn col in dataGridView1.Columns)
			{
				width += col.Width;
			}
			if (width > 0 && width < this.ClientSize.Width)
				this.ClientSize = new Size(width, this.ClientSize.Height);*/

			this.dataGridView1.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.AutoSizeToAllHeaders;
			SelectionChanged += EmptyEventHandler;
			HighlightChanged += EmptyEventHandler;
		}

		public GridSelector()
			:this(null, null)
		{
			
		}

		private void EmptyEventHandler(GridSelector<T> sender, SelectionEventArgs<T> e)
		{
			// intentionally left empty
		}

		public void ClearSelection()
		{
			dataGridView1.ClearSelection();
		}

		private bool displayDataProcedureIsRunning = false;
		private void displayData()
		{
			displayDataProcedureIsRunning = true;
			dataGridView1.Rows.Clear();
			int i = 0;
			foreach (var obj in Data)
			{
				var index = dataGridView1.Rows.Add();
				var row = dataGridView1.Rows[index];
				row.HeaderCell.Value = row.Index.ToString();
				row.Tag = i;
				i++;
			}
			i = 0;
			foreach (var obj in Data)
			{
				var row = dataGridView1.Rows[i];
				foreach (var column in rowAdapter.Columns)
				{
					var cell = row.Cells[column.Name];
					switch (column)
					{
						case TextColumn<T> textColumn:
							cell.Value = textColumn.ExtractValue(obj);
							break;
						case CheckColumn<T> checkColumn:
							cell.Value = checkColumn.ExtractValue(obj);
							break;
						case ColorColumn<T> colorColumn:
							cell.Style.BackColor = colorColumn.ExtractValue(obj);
							break;
						default:
							throw new NotImplementedException();
					}
				}
				i++;
			}
			displayDataProcedureIsRunning = false;
		}

		public RowAdapter<T> RowAdapter {
			set
			{
				this.rowAdapter = value;
				dataGridView1.Columns.Clear();
				if (rowAdapter != null)
				{
					foreach (var column in value.Columns)
					{
						DataGridViewColumn col;
						switch (column)
						{
							case TextColumn<T> textColumn:
								col = new DataGridViewTextBoxColumn();
								break;
							case CheckColumn<T> checkColumn:
								col = new DataGridViewCheckBoxColumn();
								break;
							case ColorColumn<T> _:
								col = new DataGridViewTextBoxColumn();
								break;
							default:
								throw new ArgumentException();
						}
						if (column.Width == 0)
							col.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCellsExceptHeader;
						else
						{
							col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
							col.Width = column.Width;
						}
						if (column.Fill)
							col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
						col.HeaderText = column.Name;
						col.Name = column.Name;
						dataGridView1.Columns.Add(col);
					}
				}
				if (data != null)
					displayData();
			}
		}

		private void DataGridView1_CellValueChanged(object sender, System.Windows.Forms.DataGridViewCellEventArgs e)
		{
			if (e.ColumnIndex != -1 && e.RowIndex != -1)
			{
				var col = rowAdapter.Columns[e.ColumnIndex];
				if (col is CheckColumn<T> checkCol)
				{
					var row = dataGridView1.Rows[e.RowIndex];
					bool val = (bool)row.Cells[e.ColumnIndex].Value;
					int index = InversePermutation[(int)row.Tag];
					T obj = Data[index];
					checkCol.SetValue(obj, val);
					ValueChanged(this, new SelectionEventArgs<T>(obj, index));
				}
			}
		}

		private void dataGridView1_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				if (e.RowIndex == -1)
				{
					inversePermutation = null;
					if (e.ColumnIndex == -1)
					{
						dataGridView1.ClearSelection();
						displayData();
					}
				}
				else
				{
					if (e.ColumnIndex != -1)
					{
						var col = rowAdapter.Columns[e.ColumnIndex];
						if (col is ColorColumn<T> colorCol)
						{
							var row = dataGridView1.Rows[e.RowIndex];
							var obj = Data[InversePermutation[(int)row.Tag]];
							if (colorCol.OfferColorChange(obj))
							{
								row.Cells[e.ColumnIndex].Style.BackColor =
									colorCol.ExtractValue(obj);
								dataGridView1.ClearSelection();
							}
						}
						if (col is CheckColumn<T> checkCol)
						{
							var row = dataGridView1.Rows[e.RowIndex];
							row.Cells[e.ColumnIndex].Value = !(bool)row.Cells[e.ColumnIndex].Value;
							var obj = Data[InversePermutation[(int)row.Tag]];
							dataGridView1.ClearSelection();
						}
					}
				}
			}
			if (e.Button == MouseButtons.Right)
			{
				if (e.RowIndex < 0) return;
				dataGridView1.Rows[e.RowIndex].Selected = true;
				Point cellLocation = dataGridView1.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false).Location;
				Point insideCellLocation = e.Location;
				Point inGridViewLocation = new Point(
					cellLocation.X + insideCellLocation.X,
					cellLocation.Y + insideCellLocation.Y
				);
				Point onscreenLocation = ((Control)sender).PointToScreen(inGridViewLocation);
				rowAdapter.ContextMenu.Tag = data[(int)dataGridView1.Rows[e.RowIndex].Tag];
				rowAdapter.ContextMenu.Show(onscreenLocation);
				//MessageBox.Show(e.RowIndex.ToString());
			}
		}

		private void GridSelector_Load(object sender, EventArgs e)
		{
			/*int width = dataGridView1.Columns.GetColumnsWidth(DataGridViewElementStates.Visible);
			int height = dataGridView1.Rows.GetRowsHeight(DataGridViewElementStates.Visible);
			int newWidth = Math.Min(this.Width, width);
			int newHeight = Math.Min(this.Height, height);
			this.Parent.ClientSize = new Size(newWidth, newHeight);*/
		}

		private void dataGridView1_SelectionChanged(object sender, EventArgs e)
		{
			if (!changingHighlight)
			if (!displayDataProcedureIsRunning)
			if (dataGridView1.SelectedRows.Count == 1)
				SelectionChanged(this, new SelectionEventArgs<T>(Selected, SelectedIndex));
		}

		private void dataGridView1_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
		{
			if (HighlightHoveredRow)
			if (this.RectangleToScreen(e.RowBounds).Contains(MousePosition))
			{
				int index = int.Parse(dataGridView1.Rows[e.RowIndex].HeaderCell.Value.ToString());
					HighlightChanged(this, new SelectionEventArgs<T>(data[index], index));
				using (var b = new SolidBrush(Color.FromArgb(50, Color.Blue)))
				using (var p = new Pen(Color.Blue))
				{
					var r = e.RowBounds; r.Width -= 1; r.Height -= 1;
					e.Graphics.FillRectangle(b, r);
					e.Graphics.DrawRectangle(p, r);
				}
			}
		}

		private void DataGridView1_CellMouseUp(object sender, System.Windows.Forms.DataGridViewCellMouseEventArgs e)
		{
			if (e.RowIndex != -1 && e.ColumnIndex != -1)
			{
				var col = rowAdapter.Columns[e.ColumnIndex];
				if (col is CheckColumn<T> checkCol)
					dataGridView1.EndEdit();
			}
		}

		private void dataGridView1_CellMouseMove(object sender, DataGridViewCellMouseEventArgs e)
		{
			if (HighlightHoveredRow) dataGridView1.Invalidate();
		}

		private void dataGridView1_CellMouseEnter(object sender, DataGridViewCellEventArgs e)
		{
			if (HighlightHoveredRow) dataGridView1.Invalidate();
		}

		private void dataGridView1_CellMouseLeave(object sender, DataGridViewCellEventArgs e)
		{
			if (HighlightHoveredRow) dataGridView1.Invalidate();
		}

		private void dataGridView1_Scroll(object sender, ScrollEventArgs e)
		{
			if (HighlightHoveredRow) dataGridView1.Invalidate();
		}
	}

	public class SelectionEventArgs<T> : EventArgs
	{
		public T SelectedItem;
		public int SelectedIndex;
		public SelectionEventArgs(T SelectedItem, int SelectedIndex)
		{
			this.SelectedItem = SelectedItem;
			this.SelectedIndex = SelectedIndex;
		}
	}
}
