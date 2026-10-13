using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Utils.GUI
{
	public static class Misc
	{
		/// <summary>
		///		Creates UserControl showing two user controls one above the other.
		/// </summary>
		/// <param name="upperControl"></param>
		/// <param name="lowerControl"></param>
		/// <returns></returns>
		public static SplitContainer HorizontalSplit(Control upperControl, Control lowerControl)
		{
			var res = new SplitContainer()
			{
				Dock = DockStyle.Fill,
				Orientation = Orientation.Horizontal
			};
			upperControl.Dock = DockStyle.Fill;
			lowerControl.Dock = DockStyle.Fill;
			res.SplitterDistance = res.Height / 2;
			res.Panel1.Controls.Add(upperControl);
			res.Panel2.Controls.Add(lowerControl);
			return res;
		}

		/// <summary>
		/// 	Creates UserControl showing two user controls one above the other.
		/// </summary>
		/// <param name="leftControl"></param>
		/// <param name="rightControl"></param>
		/// <returns></returns>
		public static SplitContainer VerticalSplit(Control leftControl, Control rightControl)
		{
			var res = new SplitContainer()
			{
				Dock = DockStyle.Fill,
				Orientation = Orientation.Vertical
			};
			leftControl.Dock = DockStyle.Fill;
			rightControl.Dock = DockStyle.Fill;
			res.SplitterDistance = res.Height / 2;
			res.Panel1.Controls.Add(leftControl);
			res.Panel2.Controls.Add(rightControl);
			return res;
		}
	}
}
