using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Utils.GUI
{
	/// <summary>
	///		Multiline textbox in as a Form.
	/// </summary>
	public class TextViewer : ControlViewer
	{
		public TextViewer(string title, string text)
		: base(title, new TextBox() {
			Text = text,
			Multiline = true,
			Font = new System.Drawing.Font("Consolas", 12F, System.Drawing.FontStyle.Regular),
			SelectionStart = 0,
			SelectionLength = 0,
			Dock = DockStyle.Fill
		})
		{
		}
	}
}
