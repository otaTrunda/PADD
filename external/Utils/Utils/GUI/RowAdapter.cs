using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils;
using UtilsNetStandard.ExtensionMethods;
using Utils.ExtensionMethods;
using System.Windows.Forms;

namespace Utils.GUI
{
	/// <summary>
	///		Adapts a row in GridSelector to a row.
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public class RowAdapter<T>
	{
		public readonly IList<Column<T>> Columns;
		public readonly IList<(string, Action<T>)> ContextMenuItems;

		public readonly System.Windows.Forms.ContextMenuStrip ContextMenu;

		private void eventHandler(object sender, EventArgs eventArgs)
		{
			ContextMenuItems[(int)((ToolStripMenuItem)sender).Tag].Item2((T)ContextMenu.Tag);
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="columns">
		///		Columns of a grid selector
		/// </param>
		/// <param name="contextMenuItems">
		///		Context menu for an item is a list of pairs
		///		 of string (menu item title)
		///		 and Action<T> - this action is started when menu item is clicked on.
		/// </param>
		public RowAdapter(IList<Column<T>> columns, IList<(string, Action<T>)> contextMenuItems)
		{
			this.Columns = columns;
			this.ContextMenuItems = contextMenuItems;
			this.ContextMenu = new System.Windows.Forms.ContextMenuStrip();
			var w = new System.Windows.Forms.ToolStripMenuItem(null, null, eventHandler);
			this.ContextMenu.Items.AddRange(
				contextMenuItems.Map((item, i) =>
					new ToolStripMenuItem(item.Item1, null, eventHandler) { Tag = i }
				)
			);
		}
	}
}
