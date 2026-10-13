using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PADD_Support.KnowledgeExtraction
{

	public class KnowledgeHolder
	{
		public CausualGraph CG;
		public List<DomainTransitionGraph> DTGs;
		public PredicateConstantGraph predConstGraph;
		public HashSet<int> RSE_InvertibleVariables;

		public static KnowledgeHolder compute(PAD.Planner.SAS.Problem problem)
		{
			KnowledgeHolder result = new KnowledgeHolder();
			result.CG = KnowledgeExtractionGraphs.computeCausualGraph(problem);
			result.DTGs = new List<DomainTransitionGraph>();
			result.RSE_InvertibleVariables = new HashSet<int>();
			for (int i = 0; i < problem.Variables.Count; i++)
			{
				result.DTGs.Add(KnowledgeExtractionGraphs.computeDTG(problem, i));
				if (result.DTGs[result.DTGs.Count - 1].isRSE_Invertible)
					result.RSE_InvertibleVariables.Add(i);
			}
			return result;
		}

		public static KnowledgeHolder create(PAD.Planner.PDDL.Problem problem)
		{
			KnowledgeHolder h = new KnowledgeHolder();
			h.predConstGraph = new PredicateConstantGraph(problem);
			return h;
		}

		private KnowledgeHolder()
		{

		}

		/// <summary>
		/// Names of the graphs available by <see cref="getGraph(int)"/>, in the order of their indices.
		/// </summary>
		public List<string> getGraphNames()
		{
			if (predConstGraph != null)
				return new List<string>() { "Object graph" };

			var result = new List<string>() { "Causual Graph" };
			for (int i = 0; i < CG.vertices.Count; i++)
				result.Add("DTG var" + i.ToString());
			for (int i = 0; i < CG.vertices.Count; i++)
				result.Add("DTG NoLabel var" + i.ToString());
			return result;
		}

		/// <summary>
		/// Creates the graph with the given index (see <see cref="getGraphNames"/>): for a SAS+ problem, 0 is the causal graph,
		/// then the labeled DTGs and the unlabeled DTGs of all variables; for a PDDL problem, the object graph.
		/// The causal graph and the object graph are laid out by MDS (as in the original viewer).
		/// </summary>
		public Microsoft.Msagl.Drawing.Graph getGraph(int index)
		{
			if (predConstGraph != null)
				return withMDSLayout(predConstGraph.toMSAGLGraph());

			if (index == 0)
				return withMDSLayout(CG.toMSAGLGraph(RSE_InvertibleVariables));
			if (index <= CG.vertices.Count)
				return DTGs[index - 1].toMSAGLGraph(true);
			return DTGs[index - CG.vertices.Count - 1].toMSAGLGraph(false);
		}

		private static Microsoft.Msagl.Drawing.Graph withMDSLayout(Microsoft.Msagl.Drawing.Graph g)
		{
			g.LayoutAlgorithmSettings = new Microsoft.Msagl.Layout.MDS.MdsLayoutSettings();
			return g;
		}

		/// <summary>
		/// Shows all the graphs in the PADD visualizer and waits until its window is closed.
		/// </summary>
		public void visualize()
		{
			var names = getGraphNames();
			GraphUtils.Visualization.VisualizerLauncher.ShowGraphs(names.Select((name, i) => (name, getGraph(i))), waitForClose: true);
		}
	}

}
