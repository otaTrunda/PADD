using Microsoft.Msagl.Drawing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GraphUtils.MSAGL_Graphs
{
	class MSAGL_MergeVerticesOperation
	{
		public static void Apply(Graph g, string vertex1Label, string vertex2Label)
		{
			if (vertex1Label == vertex2Label)
				return;

			var vertex1 = g.FindNode(vertex1Label);
			var vertex2 = g.FindNode(vertex2Label);

			var edges1 = vertex1.Edges;
			var edges2 = vertex2.Edges;

			throw new NotImplementedException();

		}
	}
}
