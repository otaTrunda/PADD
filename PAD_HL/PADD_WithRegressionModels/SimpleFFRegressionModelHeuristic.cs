using System;
using System.Collections.Generic;
using System.Linq;
using GraphUtils.GraphFeatureGeneration;
using GraphUtils.Graphs;
using PAD.Planner.Heuristics;
using PAD.Planner.SAS;
using PADD.DomainDependentSolvers;
using PADD_Support.KnowledgeExtraction;
using RegressionModels;
using Utils.ExtensionMethods;
using Utils.MachineLearning;
using IOperator = PAD.Planner.IOperator;
using IState = PAD.Planner.IState;

namespace PADD_WithRegressionModels
{
	/// <summary>
	/// Regression model on the subgraph features of the object graph of the state, optionally with the FF heuristic as an additional feature.
	/// <list type="bullet">
	/// <item>the object graph is built by <see cref="ObjectGraphTemplate"/>, without writing and parsing PDDL files;</item>
	/// <item>the features and the value are stored in the state when it is a <see cref="StateWithFeatures"/>
	/// (see <see cref="StateWithFeatures.SetAsInitialState"/>), so each state is evaluated only once;
	/// other states are evaluated without storing anything.</item>
	/// </list>
	/// It gives the same values as the original thesis implementation, which built the object graph through a temporary PDDL file
	/// for every evaluation (and also computed the unused features of the predecessor).
	/// </summary>
	class SimpleFFRegressionModelHeuristic : Heuristic
	{
		readonly ObjectGraphTemplate template;
		readonly GraphsFeaturesGenerator<IntLabeledGraph, GraphNode, int> gen, genForStoring;
		readonly List<(float[,] weights, float[] biases)> modelParams;
		readonly DataNormalizer normalizer;
		readonly NormalizedRegressionModel model;
		readonly DomainDependentSolver solver;
		readonly bool storeStates = false;
		readonly bool useFFHeuristicAsFeature;
		readonly TargetTransformationType targetTransformation;
		readonly FFHeuristic ffH;
		public List<(TrainingSample, double output)> newSamples;

		public SimpleFFRegressionModelHeuristic(string featuresGeneratorPath, string savedModelPath, Problem problem, bool useFFHeuristicAsFeature, TargetTransformationType targetTransformation)
		{
			this.Problem = problem;
			template = new ObjectGraphTemplate(problem);
			gen = featuresGeneratorPath != null ? Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load(featuresGeneratorPath) : null;

			var parms = savedModelPath != null ? NormalizedRegressionModel.loadParams(savedModelPath) : default;
			modelParams = parms.Item1;
			normalizer = parms.Item2 != default ? DataNormalizer.LoadFromParams(parms.Item2) : null;
			this.useFFHeuristicAsFeature = useFFHeuristicAsFeature;
			ffH = new FFHeuristic(problem);
			this.targetTransformation = targetTransformation;
			model = NormalizedRegressionModel.load(savedModelPath);
		}

		/// <summary>
		/// If the solver is given, the heuristic will store all states on which it was evaluated as samples (it will store its features as well as target,
		/// for computing the target, the <paramref name="solver"/> will be used). A state whose value is already stored in it is not evaluated (nor stored as a sample) again.
		/// </summary>
		public SimpleFFRegressionModelHeuristic(string featuresGeneratorPath, string savedModelPath, Problem problem, bool useFFHeuristicAsFeature, TargetTransformationType targetTransformation,
			DomainDependentSolver solver, string generatorUsedForStoringStates) :
			this(featuresGeneratorPath, savedModelPath, problem, useFFHeuristicAsFeature, targetTransformation)
		{
			this.solver = solver;
			storeStates = true;
			newSamples = new List<(TrainingSample, double output)>();
			genForStoring = generatorUsedForStoringStates != null ? Subgraphs_FeaturesGenerator<IntLabeledGraph, GraphNode, int>.load(generatorUsedForStoringStates) : null;
		}

		public override string GetDescription()
		{
			return "FF regression model heuristic";
		}

		protected override double GetValueImpl(IState state)
		{
			return evaluate(state);
		}

		protected override double GetValueImpl(IState state, IState predecessor, IOperator op)
		{
			return evaluate(state);
		}

		double evaluate(IState state)
		{
			var stored = state as StateWithFeatures;
			if (stored != null && !double.IsNaN(stored.HeuristicValue))
				return stored.HeuristicValue;

			var graph = template.BuildGraph(state);
			var features = getFeatures(state, graph);
			if (stored != null)
				stored.Features = features;

			TrainingSample s = null;
			if (storeStates)
			{
				// the solver works with the initial state of the problem
				var problem = (Problem)Problem;
				var originalState = problem.InitialState;
				problem.SetInitialState(state);
				solver.SetProblem(problem);
				var realGoalDistance = solver.Search(quiet: true);
				problem.SetInitialState(originalState);

				var targets = new double[] { realGoalDistance };
				var splitted = problem.GetInputFilePath().Split(System.IO.Path.DirectorySeparatorChar);
				string stateInfo = splitted[splitted.Length - 2] + "_" + splitted[splitted.Length - 1] + "_" + state.ToString();

				var inputs = genForStoring.getFeatures(graph);
				var hFF = ffH.GetValue(state);
				s = new TrainingSample(inputs.Concat(hFF.Yield()).ToArray(), targets);
				s.userData = stateInfo;
			}

			if (normalizer != null)
				features = normalizer.Transform(features.ToDoubles(), true).ToFloats();

			var modelOutput = model.evaluate(features.ToDoubles()).ToFloats();

			if (normalizer != null)
				modelOutput = normalizer.ReverseTransform(modelOutput.ToDoubles(), false).ToFloats();

			if (modelParams != default)
				modelOutput = TargetTransformationTypeHelper.ReverseTransform(modelOutput.ToDoubles(), targetTransformation).ToFloats();

			if (storeStates)
				newSamples.Add((s, modelOutput.Single()));

			double value = modelOutput.Single();
			if (stored != null)
				stored.HeuristicValue = value;
			return value;
		}

		float[] getFeatures(IState state, IntLabeledGraph graph)
		{
			var features = gen != null ? gen.getFeatures(graph).ToFloats() : new float[] { 0 };
			if (useFFHeuristicAsFeature)
			{
				var ffVal = ffH.GetValue(state);
				features = features.Append((float)ffVal).ToArray();
			}
			return features;
		}
	}
}
