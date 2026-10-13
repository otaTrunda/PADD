using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Msagl.Drawing;
using Microsoft.Msagl.GraphViewerGdi;
using GraphUtils.Graphs;
using Utils.GUI;

namespace GraphUtils
{
	public static class UtilsMethods
	{
		public static void GraphAsDialog(string title, Graph graph)
		{
			var viewer = new GViewer()
			{
				CurrentLayoutMethod = Microsoft.Msagl.GraphViewerGdi.LayoutMethod.MDS,
				Graph = graph
			};
			throw new NotImplementedException();
			//new ControlViewer(title, viewer).ShowDialog();
		}

		/// <summary>
		/// Parses samples that contain msagl graphs to samples containing type IntLabeledGraph.
		/// </summary>
		public static IEnumerable<(IntLabeledGraph graph, float[] target, string userData)> parseMSAGLGraphs(string sampleFile, string graphsFolder)
		{
			//first graph in the folder is use to determine the number of predicate symbols and types.
			string samplesGraphPath = System.IO.Directory.EnumerateFiles(graphsFolder).Where(f => System.IO.Path.GetExtension(f) == ".bin").First();
			Microsoft.Msagl.Drawing.Graph sampleGraph = null;
			using (var stream = new System.IO.FileStream(samplesGraphPath, System.IO.FileMode.Open))
				sampleGraph = Microsoft.Msagl.Drawing.Graph.ReadGraphFromStream(stream);
			
			var labelingData = getLabelingFunction(sampleGraph);
			int labelSize = labelingData.labelSize;
			var labelingFunc = labelingData.labelingFunc;

			using (var reader = new System.IO.StreamReader(sampleFile))
			{
				reader.ReadLine(); //skipping the header
				while (!reader.EndOfStream)
				{
					var line = reader.ReadLine();
					var splitted = line.Split('\t');
					long ID = long.Parse(splitted[0]);
					int target = int.Parse(splitted[1]);
					string stateString = splitted[2];
					string domain = splitted[3];
					string problemName = splitted[4];
					string graphPath = System.IO.Path.Combine(graphsFolder, ID + ".bin");

					Microsoft.Msagl.Drawing.Graph msaglGraph = null;
					using (var stream = new System.IO.FileStream(graphPath, System.IO.FileMode.Open))
					{
						msaglGraph = Microsoft.Msagl.Drawing.Graph.ReadGraphFromStream(stream);
					}
					IntLabeledGraph g = IntLabeledGraph.createFromMSAGLGraph(msaglGraph, labelingFunc);
					yield return (g, new float[] { target }, domain + "_" + problemName + "_" + stateString);
				}
			}
		}

		/// <summary>
		/// This should be invariant to the specific graph, i.e. providing different graphs from the SAME domain should lead to the same result.
		/// </summary>
		/// <param name="sampleGraph"></param>
		/// <returns></returns>
		public static (Func<Microsoft.Msagl.Drawing.Node, int> labelingFunc, int labelSize) getLabelingFunction(Graph sampleGraph)
		{
			Dictionary<Microsoft.Msagl.Drawing.Color, string> typesByColor = new Dictionary<Microsoft.Msagl.Drawing.Color, string>()
				{
					{ Microsoft.Msagl.Drawing.Color.Gold, "goalPredicate" },
					{ Microsoft.Msagl.Drawing.Color.Pink, "predicateSymbol" },
					{ Microsoft.Msagl.Drawing.Color.LightBlue, "typeSymbol" },
					{ Microsoft.Msagl.Drawing.Color.Red, "constant" },
					{ Microsoft.Msagl.Drawing.Color.Green, "initialPredicate" },
				};

			var predicateSymbolNodes = sampleGraph.Nodes.Where(n => n.Attr.FillColor == typesByColor.Where(kw => kw.Value == "predicateSymbol").Single().Key);
			var typeSymbolNodes = sampleGraph.Nodes.Where(n => n.Attr.FillColor == typesByColor.Where(kw => kw.Value == "typeSymbol").Single().Key);

			List<string> predicateSymbols = predicateSymbolNodes.Select(n => n.LabelText).OrderBy(s => s).ToList();
			List<string> typeSymbols = typeSymbolNodes.Select(n => n.LabelText).OrderBy(s => s).ToList();

			int labelSize = predicateSymbols.Count + typeSymbols.Count + 3; //every predicate symbol has its own labelType, every type symbol as well. Other 3 represents initialPredicate, goalPredicate and constant.

			var labelingFunc = new Func<Node, int>(node =>
			{
				int type = -1;
				switch (typesByColor[node.Attr.FillColor])
				{
					case "predicateSymbol":
						type = predicateSymbols.IndexOf(node.LabelText);
						break;
					case "typeSymbol":
						type = predicateSymbols.Count + typeSymbols.IndexOf(node.LabelText);
						break;
					case "goalPredicate":
						type = predicateSymbols.Count + typeSymbols.Count;
						break;
					case "constant":
						type = predicateSymbols.Count + typeSymbols.Count + 1;
						break;
					case "initialPredicate":
						type = predicateSymbols.Count + typeSymbols.Count + 2;
						break;
					default:
						throw new ArgumentException();
				}
				return type;
			});

			return (labelingFunc, labelSize);
		}

	}
}
