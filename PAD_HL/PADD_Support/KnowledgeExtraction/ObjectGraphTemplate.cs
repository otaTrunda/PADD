using System;
using System.Collections.Generic;
using System.Linq;
using GraphUtils;
using GraphUtils.Graphs;
using Microsoft.Msagl.Drawing;

namespace PADD_Support.KnowledgeExtraction
{
	/// <summary>
	/// Builds object graphs (thesis, section 4.1) of states of a SAS problem without going through PDDL files.
	/// It replaces the original KnowledgeExtractionGraphs.computeObjectGraph, which wrote every state to a temporary PDDL problem file and
	/// parsed it, and produces the same graphs (checked by PADD_Support.Tests against a copy of the original code).
	///
	/// The template is created once per problem. The part of the graph that is the same for all states (types, constants, predicate symbols,
	/// rigid relations, static facts and goal predicates) is built once by the original code (<see cref="PredicateConstantGraph"/>) from
	/// the PDDL problem without the facts described by SAS variables. For a state, only the vertices of the facts given by the values of
	/// the SAS variables are added.
	/// </summary>
	public class ObjectGraphTemplate
	{
		/// <summary>
		/// A fact described by a value of a SAS variable: indices (in the static part) of the vertices of its arguments and of its predicate symbol.
		/// </summary>
		class Fact
		{
			public int[] constantVertices;
			public int predicateSymbolVertex;

			/// <summary>
			/// ID of the vertex of the fact in the MSAGL graph, as in PredicateConstantGraph: "name(arg1, arg2)\n[initial predicate]".
			/// </summary>
			public string msaglNodeID;
		}

		readonly int[] staticLabels;
		readonly string[] staticNodeIDs;
		readonly (int source, int target)[] staticEdges;
		readonly int initialPredicateLabel;

		/// <summary>
		/// facts[variable][value], null for values that are not a positive atom (NegatedAtom ..., &lt;none of those&gt;).
		/// </summary>
		readonly Fact[][] facts;

		/// <summary>
		/// The labeling function of the object graphs (by default from <see cref="UtilsMethods.getLabelingFunction"/> on the object graph of the problem).
		/// </summary>
		public Func<Node, int> LabelingFunc { get; }

		public int LabelSize { get; }

		/// <summary>
		/// The static part of the object graph as an MSAGL graph (without the facts described by SAS variables).
		/// </summary>
		public Graph StaticMSAGLGraph { get; }

		/// <param name="sasProblem">The problem.</param>
		/// <param name="labelingFunc">Labeling function to use instead of the one of this problem (e.g. of another problem of the domain, so that
		/// all graphs of the domain have the same labels even if some problem lacks some type); its <see cref="LabelSize"/> is then unknown (-1).</param>
		public ObjectGraphTemplate(PAD.Planner.SAS.Problem sasProblem, Func<Node, int> labelingFunc = null)
		{
			var pddlProblem = loadStaticPDDLProblem(sasProblem);
			StaticMSAGLGraph = new PredicateConstantGraph(pddlProblem).toMSAGLGraph();
			if (labelingFunc != null)
				(LabelingFunc, LabelSize) = (labelingFunc, -1);
			else
				(LabelingFunc, LabelSize) = UtilsMethods.getLabelingFunction(StaticMSAGLGraph);

			// the static part, converted as in IntLabeledGraph.createFromMSAGLGraph
			var vertexByNodeID = new Dictionary<string, int>();
			var labels = new List<int>();
			foreach (var node in StaticMSAGLGraph.Nodes)
			{
				vertexByNodeID.Add(node.Id, labels.Count);
				labels.Add(LabelingFunc(node));
			}
			staticLabels = labels.ToArray();
			staticNodeIDs = StaticMSAGLGraph.Nodes.Select(n => n.Id).ToArray();
			staticEdges = StaticMSAGLGraph.Edges.Select(e => (vertexByNodeID[e.SourceNode.Id], vertexByNodeID[e.TargetNode.Id])).ToArray();

			var initialPredicateNode = new Node("initial predicate");
			initialPredicateNode.Attr.FillColor = Color.Green;
			initialPredicateLabel = LabelingFunc(initialPredicateNode);

			// vertices of constants and predicate symbols by lower-case names (SAS files use lower case); node IDs as in PredicateConstantGraph
			var idManager = pddlProblem.IDManager;
			var constantVertexByName = idManager.Constants.GetUsedIDs().ToDictionary(
				id => idManager.Constants.GetNameFromID(id).ToLowerInvariant(),
				id => vertexByNodeID[idManager.Constants.GetNameFromID(id) + "\n[const]"]);
			var constantNameByLowerName = idManager.Constants.GetUsedIDs().ToDictionary(
				id => idManager.Constants.GetNameFromID(id).ToLowerInvariant(), id => idManager.Constants.GetNameFromID(id));
			var predicateSymbolVertexByName = new Dictionary<string, int>();
			var predicateNameByLowerName = new Dictionary<string, string>();
			foreach (var id in idManager.Predicates.GetUsedIDs())
			{
				string name = idManager.Predicates.GetNameFromID(id);
				if (vertexByNodeID.TryGetValue(name + "\n[predicate symbol]", out int vertex))
				{
					predicateSymbolVertexByName.Add(name.ToLowerInvariant(), vertex);
					predicateNameByLowerName.Add(name.ToLowerInvariant(), name);
				}
			}

			facts = sasProblem.Variables.Select(variable => variable.Values.Select(value =>
			{
				if (!value.StartsWith("Atom "))
					return null;
				var (predicate, arguments) = parseAtom(value.Substring("Atom ".Length));
				if (!predicateSymbolVertexByName.TryGetValue(predicate, out int symbolVertex))
					throw new ArgumentException($"Predicate symbol of the SAS value \"{value}\" not found in the object graph of {sasProblem.GetInputFilePath()}");
				return new Fact()
				{
					constantVertices = arguments.Select(a => constantVertexByName.TryGetValue(a, out int v) ? v :
						throw new ArgumentException($"Constant \"{a}\" of the SAS value \"{value}\" not found in the object graph of {sasProblem.GetInputFilePath()}")).ToArray(),
					predicateSymbolVertex = symbolVertex,
					msaglNodeID = predicateNameByLowerName[predicate] + "(" + string.Join(", ", arguments.Select(a => constantNameByLowerName[a])) + ")\n[initial predicate]"
				};
			}).ToArray()).ToArray();
		}

		/// <summary>
		/// Builds the object graph of the given state.
		/// </summary>
		public IntLabeledGraph BuildGraph(PAD.Planner.IState state)
		{
			return BuildGraph(((PAD.Planner.SAS.IState)state).GetAllValues());
		}

		/// <summary>
		/// Builds the object graph of the state with the given values of the SAS variables.
		/// </summary>
		public IntLabeledGraph BuildGraph(int[] stateValues)
		{
			var graph = new IntLabeledGraph();
			var vertexIDs = new int[staticLabels.Length];
			for (int i = 0; i < staticLabels.Length; i++)
				vertexIDs[i] = graph.AddNode(staticLabels[i]).ID;
			foreach (var (source, target) in staticEdges)
				graph.AddEdge(vertexIDs[source], vertexIDs[target]);

			// as PredicateConstantGraph.addInitialPredicates: edges from the arguments to the fact and from the fact to its predicate symbol
			for (int variable = 0; variable < stateValues.Length; variable++)
			{
				var fact = facts[variable][stateValues[variable]];
				if (fact == null)
					continue;
				int factID = graph.AddNode(initialPredicateLabel).ID;
				foreach (var constantVertex in fact.constantVertices)
					graph.AddEdge(vertexIDs[constantVertex], factID);
				graph.AddEdge(factID, vertexIDs[fact.predicateSymbolVertex]);
			}
			return graph;
		}

		/// <summary>
		/// Builds the object graph of the given state as an MSAGL graph (for visualization or storing), the same as the original
		/// PredicateConstantGraph.toMSAGLGraph of the state.
		/// </summary>
		public Graph BuildMSAGLGraph(PAD.Planner.IState state)
		{
			var graph = new Graph(StaticMSAGLGraph.Label?.Text ?? "");
			foreach (var node in StaticMSAGLGraph.Nodes)
			{
				var copy = graph.AddNode(node.Id);
				copy.LabelText = node.LabelText;
				copy.Attr.FillColor = node.Attr.FillColor;
				copy.Attr.Shape = node.Attr.Shape;
			}
			foreach (var edge in StaticMSAGLGraph.Edges)
			{
				var copy = edge.LabelText != null ? graph.AddEdge(edge.Source, edge.LabelText, edge.Target) : graph.AddEdge(edge.Source, edge.Target);
				copy.Attr.Color = edge.Attr.Color;
			}

			var stateValues = ((PAD.Planner.SAS.IState)state).GetAllValues();
			for (int variable = 0; variable < stateValues.Length; variable++)
			{
				var fact = facts[variable][stateValues[variable]];
				if (fact == null)
					continue;
				var node = graph.AddNode(fact.msaglNodeID);
				node.Attr.FillColor = Color.Green;
				foreach (var constantVertex in fact.constantVertices)
					graph.AddEdge(staticNodeIDs[constantVertex], fact.msaglNodeID);
				graph.AddEdge(fact.msaglNodeID, staticNodeIDs[fact.predicateSymbolVertex]);
			}
			return graph;
		}

		/// <summary>
		/// Parses "name(arg1, arg2)" (the format of the SAS values) into the lower-case name and arguments.
		/// </summary>
		static (string predicate, string[] arguments) parseAtom(string atom)
		{
			int bracket = atom.IndexOf('(');
			string predicate = atom.Substring(0, bracket).Trim().ToLowerInvariant();
			string inside = atom.Substring(bracket + 1, atom.LastIndexOf(')') - bracket - 1);
			var arguments = inside.Split(',').Select(a => a.Trim().ToLowerInvariant()).Where(a => a.Length > 0).ToArray();
			return (predicate, arguments);
		}

		/// <summary>
		/// Loads the PDDL problem of the SAS problem with only those facts of the initial state that are not described by any SAS variable
		/// (the original KnowledgeExtractionGraphs.translateSASProblemToPDDL kept these facts from the original file in every state).
		/// The PDDL file is written to a temporary file and parsed once.
		/// </summary>
		static PAD.Planner.PDDL.Problem loadStaticPDDLProblem(PAD.Planner.SAS.Problem s)
		{
			// the text processing of the original translateSASProblemToPDDL, without adding the facts of the state
			var pddlProblemPath = PADDUtils.FileSystemUtils.getPDDLProblemPath(s.GetInputFilePath());
			string originalText = System.IO.File.ReadAllText(pddlProblemPath.problemFile).Replace("(:INIT", "(:init");

			string PDDLStateInitRegion = originalText.Split(new string[] { "(:init" }, StringSplitOptions.RemoveEmptyEntries).Skip(1).First().
				Split(new string[] { "(:" }, StringSplitOptions.RemoveEmptyEntries).First();
			List<string> predicates = PDDLStateInitRegion.Split('(').Select(r => r.Replace(")", "").Trim()).Where(q => !string.IsNullOrWhiteSpace(q)).ToList();
			predicates = predicates.Select(q =>
			{
				int firstSpace = q.IndexOf(" ");
				if (firstSpace < 0)
				{
					firstSpace = q.Length;
					return q.Insert(firstSpace, "(");
				}
				else return q.Remove(firstSpace, 1).Insert(firstSpace, "(");
			}).Select(q => q.Replace(" ", ", ") + ")").ToList();

			var sasAtoms = new HashSet<string>(s.Variables.SelectMany(v => v.Values));
			predicates.RemoveAll(q => sasAtoms.Contains("Atom " + q.ToLower()));
			predicates = predicates.Select(p => p.Replace("(", " ").Replace(",", "").Replace(")", "").Trim()).ToList();

			string text = originalText.Split(new string[] { "(:init" }, StringSplitOptions.RemoveEmptyEntries).First() + "(:init\n";
			text += string.Join("\n", predicates.Select(q => "\t(" + q + ")"));
			text += "\n)\n(:";
			text += string.Join("(:", originalText.Split(new string[] { "(:init" }, StringSplitOptions.RemoveEmptyEntries).Skip(1).First().Split(new string[] { "(:" }, StringSplitOptions.RemoveEmptyEntries).Skip(1));

			string tempFileName = System.IO.Path.GetTempFileName();
			try
			{
				System.IO.File.WriteAllText(tempFileName, text);
				return new PAD.Planner.PDDL.Problem(pddlProblemPath.domainFile, tempFileName);
			}
			finally
			{
				System.IO.File.Delete(tempFileName);
			}
		}
	}
}
