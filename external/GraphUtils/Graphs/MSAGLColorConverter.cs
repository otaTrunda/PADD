using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GraphUtils.Graphs
{
	public class MSAGLColorConverter
	{
		public static System.Drawing.Color ToStandardColor(Microsoft.Msagl.Drawing.Color source)
		{
			return System.Drawing.Color.FromArgb(source.A, source.R, source.G, source.B);
		}

		public static Microsoft.Msagl.Drawing.Color ToMSAGLColor(System.Drawing.Color source)
		{
			return new Microsoft.Msagl.Drawing.Color(source.A, source.R, source.G, source.B);
		}
	}
}
