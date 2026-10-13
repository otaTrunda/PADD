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
	/// <summary>
	///		Allows you to show any control like a form.
	/// </summary>
	public partial class ControlViewer : Form
	{
		public readonly Control Control;
		public ControlViewer(string title, Control control)
		{
			InitializeComponent();
			if (control.Dock != DockStyle.Fill)
				this.ClientSize = control.Size;
			this.Control = control;
			this.Text = title;
			this.Controls.Add(control);
			control.Dock = DockStyle.Fill;
		}
	}
}
