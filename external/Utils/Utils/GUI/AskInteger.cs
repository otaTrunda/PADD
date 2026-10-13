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
	///		User control which asks for integer
	/// </summary>
	public partial class AskInteger : UserControl
	{
		public AskInteger()
		{
			InitializeComponent();
		}

		/// <summary>
		///		This constructorallows you to create isntance of this control from code.
		///		I like this style of constructor more than parameterless constructor and gui designers.
		/// </summary>
		/// <param name="min"></param>
		/// <param name="max"></param>
		/// <param name="value"></param>
		/// <param name="text"></param>
		public AskInteger(int min, int max, int value, string text = null)
		{
			InitializeComponent();
			if (text != null)
				this.label1.Text = text;
			this.Minimum = min;
			this.Maximum = max;
			this.Value = value;
		}

		public int Minimum
		{
			get => trackBar1.Minimum;
			set
			{
				trackBar1.Minimum = value;
				numericUpDown1.Minimum = value;
			}
		}
		public int Maximum
		{
			get => trackBar1.Maximum;
			set
			{
				trackBar1.Maximum = value;
				numericUpDown1.Maximum = value;
			}
		}
		public int Value
		{
			get => trackBar1.Value;
			set {
				trackBar1.Value = value;
				numericUpDown1.Value = value;
			}
		}

		private void numericUpDown1_ValueChanged(object sender, EventArgs e)
		{
			trackBar1.Value = (int)numericUpDown1.Value;
		}

		private void trackBar1_Scroll(object sender, EventArgs e)
		{
			numericUpDown1.Value = trackBar1.Value;
		}
	}
}
