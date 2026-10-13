using System;
using System.Windows.Forms;

namespace Utils.GUI
{
	/// <summary>
	///		Column of a my grid view component.
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public class Column<T>
	{
		public string Name { get; protected set; }
		public int Width { get; protected set; }
		public bool Fill { get; protected set; }
		public Column(
			string name,
			int width,
			bool fill = false
		)
		{
			this.Name = name;
			this.Width = width;
			this.Fill = fill;
		}
	}

	public class TextColumn<T> : Column<T>
	{
		public Func<T, object> ExtractValue { get; protected set; }
		public TextColumn(
			string name,
			int width,
			Func<T, object> extractValue,
			bool fill = false
		) : base(name, width, fill)
		{
			this.ExtractValue = extractValue;
		}
	}

	public class CheckColumn<T> : Column<T>
	{
		public Func<T, bool> ExtractValue { get; protected set; }
		public Action<T, bool> SetValue { get; protected set; }
		public CheckColumn(
			string name,
			int width,
			Func<T, bool> extractValue,
			Action<T, bool> setValue,
			bool fill = false
		) : base(name, width, fill)
		{
			this.ExtractValue = extractValue;
			this.SetValue = setValue;
		}
	}

	public class ColorColumn<T> : Column<T>
	{
		public Func<T, System.Drawing.Color> ExtractValue { get; protected set; }
		public Action<T, System.Drawing.Color> SetValue { get; protected set; }
		private ColorDialog colorDialog = new ColorDialog();
		public ColorColumn(
			string name,
			int width,
			Func<T, System.Drawing.Color> extractValue,
			Action<T, System.Drawing.Color> setValue,
			bool fill = false
		) : base(name, width, fill)
		{
			this.ExtractValue = extractValue;
			this.SetValue = setValue;
		}

		public bool OfferColorChange(T obj)
		{
			if (colorDialog.ShowDialog() == DialogResult.OK)
			{
				SetValue(obj, colorDialog.Color);
				return true;
			}
			else return false;
		}
	}
}