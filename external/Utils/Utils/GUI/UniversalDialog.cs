using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Utils.GUI
{

	public partial class UniversalDialog : Form
	{
		public UniversalDialog(Control control = null, string text = null)
		{
			InitializeComponent();
			if (text != null)
				this.Text = text;
			if (control != null)
			{
				panel1.Controls.Add(control);
				if (control.Dock != DockStyle.Fill)
				{
					this.ClientSize = new Size(
						control.Width,
						control.Height + (int)tableLayoutPanel1.RowStyles[1].Height
					);
				}
			}
		}

		private void buttonOK_Click(object sender, EventArgs e)
		{
			this.DialogResult = DialogResult.OK;
		}

		private void buttonCancel_Click(object sender, EventArgs e)
		{
			this.DialogResult = DialogResult.Cancel;
			this.Close();
		}
	}
}
