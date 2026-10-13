using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.ExtensionMethods
{
	public static class GraphicsExtensions
	{
		public static void DrawRectangle(this Graphics g, Pen p, double x, double y, double width, double height)
		{
			g.DrawRectangle(p, (float)x, (float)y, (float)width, (float)height);
		}

		public static void DrawLine(this Graphics g, Pen p, double x1, double y1, double x2, double y2)
		{
			g.DrawLine(p, (float)x1, (float)y1, (float)x2, (float)y2);
		}

	}
}
