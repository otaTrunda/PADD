using GraphUtils;
using GraphUtils.GraphFeatureGeneration;
using GraphUtils.Graphs;
using RegressionModels;
using PADD;
using PADD.DomainDependentSolvers;
using PADD_Support;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using Utils.MachineLearning;
using PAD.Planner.SAS;
using PAD.Planner.Heuristics;
using PADD_Support.KnowledgeExtraction;
using PAD.Planner;
using IOperator = PAD.Planner.IOperator;
using IState = PAD.Planner.IState;

namespace PADD_WithRegressionModels
{
	#region Learning heuristics

	abstract class LearningHeuristic<T> : Heuristic
	{
		protected Dictionary<T, int> trainingSamples;

		public virtual void addTrainingSamples(List<T> samples)
		{
			foreach (var item in samples)
			{
				if (!trainingSamples.ContainsKey(item))
					trainingSamples.Add(item, 0);
				trainingSamples[item]++;
			}
		}

		/// <summary>
		/// Method has to be called before the heuristic is used. After this method is called, no more training samples can be added.
		/// </summary>
		public abstract void train();

	}

	class HistogramBasedTrainingSample
	{
		/// <summary>
		/// real distance = shosrtest path to the goal from the state. HeuristicValue = value of the heuristic for the state, 
		/// variablesCount = number of variables in the state (we assume that training samples may come from different problems).
		/// </summary>
		public int realDistance, heuristicValue, variablesCount;

		public HistogramBasedTrainingSample(int realDistance, int heuristicValue, int variablesCount)
		{
			this.realDistance = realDistance;
			this.heuristicValue = heuristicValue;
			this.variablesCount = variablesCount;
		}

		public HistogramBasedTrainingSample(int realDistance, int heuristicValue)
		{
			this.realDistance = realDistance;
			this.heuristicValue = heuristicValue;
		}

		public override bool Equals(object obj)
		{
			HistogramBasedTrainingSample other = (HistogramBasedTrainingSample)obj;
			return this.heuristicValue == other.heuristicValue && this.realDistance == other.realDistance && this.variablesCount == other.variablesCount;
		}

		public override int GetHashCode()
		{
			return ((this.heuristicValue * 1000) + this.variablesCount * 1000) + this.realDistance;
		}
	}
	/*
	abstract class HistogramBasedLearningHeuristic : LearningHeuristic<HistogramBasedTrainingSample>
	{
		public static Dictionary<HistogramBasedTrainingSample, int> createTrainingSamples(List<HistogramVisualizer.Histograms> histograms)
		{
			//histograms are indexed by REAL goal value and contain dictionary of (heuristic estimate, count)
			Dictionary<HistogramBasedTrainingSample, int> result = new Dictionary<HistogramBasedTrainingSample, int>();
			foreach (var hist in histograms)
			{
				SASProblem p = SASProblem.CreateFromFile(@"./../tests/benchmarksSAS_ALL/" + hist.domain + "/" + hist.problem + ".sas");
				var item = hist.histograms;
				foreach (var realValue in item.Keys)
				{
					foreach (var heurValue in item[realValue].Keys)
					{
						var sample = new HistogramBasedTrainingSample(realValue, heurValue, p.GetVariablesCount());
						if (!result.ContainsKey(sample))
							result.Add(sample, 0);
						result[sample] += item[realValue][heurValue];
					}
				}
			}
			return result;
		}
	}

	class RegresionLearningHeuristic : LearningHeuristic<HistogramBasedTrainingSample>
	{
		/// <summary>
		/// The regression model represents the dependency of coefficient "c" on heuristic value and other parameters. The coefficient is computed as (realValue / heuristicValue) 
		/// and it is used as a multiplicator. By multiplying the heuristic value by "c" we should be close to real value.
		/// </summary>
		protected RegressionModel m;
		protected Heuristic baseHeuristic;
		protected int polynomialDegree = 3;
		protected double[] args;

		public override string getDescription()
		{
			return "Regresion heuristic";
		}

		public override void train()
		{
			args = new double[] { 0, 0 };
			this.m = trainRegressionModel(this.trainingSamples);
		}

		protected override double evaluate(IState state)
		{
			double heurVal = baseHeuristic.getValue(state);
			args[0] = heurVal;
			args[1] = this.problem.GetVariablesCount();
			return m.eval(args) * heurVal;
		}

		protected RegressionModel trainRegressionModel(Dictionary<HistogramBasedTrainingSample, int> trainingSamples)
		{
			Console.WriteLine("Heur\tVariables\tReal");
			foreach (var item in trainingSamples.Keys)
			{
				Console.WriteLine(item.heuristicValue + "," + item.variablesCount + "," + item.realDistance);
			}

			return new MultiPolynomialRegressionModel(this.polynomialDegree);

			List<double[]> trainingInputs = new List<double[]>();
			List<double> trainingResults = new List<double>();

			var problemSizes = trainingSamples.Keys.Select(t => t.variablesCount).Distinct();
			foreach (var size in problemSizes)
			{
				var relevantItems = trainingSamples.Keys.Where(t => t.variablesCount == size);
				var heurValues = relevantItems.Select(t => t.heuristicValue).Distinct();
				foreach (var heurVal in heurValues)
				{
					var items = relevantItems.Where(t => t.heuristicValue == heurVal);
					double mean = items.Average(t => t.realDistance);
					double trainResult = heurVal != 0 ? mean / heurVal : 1d;
					double[] trainInputs = new double[] { heurVal, size };
					trainingInputs.Add(trainInputs);
					trainingResults.Add(trainResult);
				}
			}

			RegressionModel m = new MultiPolynomialRegressionModel(this.polynomialDegree);
			m.trainModel(trainingInputs, trainingResults);
			return m;
		}

		public RegresionLearningHeuristic(Dictionary<HistogramBasedTrainingSample, int> samples, Heuristic baseHeuristic, SASProblem problem)
		{
			this.problem = problem;
			this.trainingSamples = samples;
			this.baseHeuristic = baseHeuristic;
		}
	}

	abstract class RegressionModel
	{
		protected Func<double[], double> evaluationFunction;
		protected Func<double, double> evaluationFunction2;

		public virtual double eval(double[] inputs)
		{
			return evaluationFunction(inputs);
		}

		public abstract void trainModel(List<double[]> batchOfInputs, List<double> batchOfTargets);
	}

	class MultiLinearRegressionModel : RegressionModel
	{
		public override void trainModel(List<double[]> batchOfInputs, List<double> batchOfTargets)
		{
			this.evaluationFunction = Fit.MultiDimFunc(batchOfInputs.ToArray(), batchOfTargets.ToArray(), true);
		}
	}

	class MultiPolynomialRegressionModel : RegressionModel
	{
		int degree;
		List<Func<double[], double>> kernelFunctions;

		public override void trainModel(List<double[]> batchOfInputs, List<double> batchOfTargets)
		{
			//createKernels(batchOfInputs.First().Length);
			//this.evaluationFunction = Fit.LinearMultiDimFunc(batchOfInputs.ToArray(), batchOfTargets.ToArray(), kernelFunctions.ToArray());
			//var p = Fit.LinearMultiDim(batchOfInputs.ToArray(), batchOfTargets.ToArray(), kernelFunctions.ToArray());
			this.evaluationFunction2 = Fit.PolynomialFunc(batchOfInputs.Select(t => t[0]).ToArray(), batchOfTargets.ToArray(), 2);
			this.evaluationFunction = (d => evaluationFunction2(d[0]));
			var p = Fit.Polynomial(batchOfInputs.Select(t => t[0]).ToArray(), batchOfTargets.ToArray(), 2);
		}

		protected virtual void createKernels(int numberOfvariables)
		{
			this.kernelFunctions = new List<Func<double[], double>>();
			kernelFunctions.AddRange(createPolynomialKernels(this.degree, numberOfvariables));
		}

		/// <summary>
		/// Creates all combiantions of functions in a form x_i * x_j * x_k * ... . E.g. for degree = 2 and numberOfVariables = 3 it will create a list of functions
		/// x_1 * x_1, x_1 * x_2, x_1 * x_3, x_2 * x_2, x_2 * x_3, x_3 * x_3
		/// </summary>
		/// <param name="degree"></param>
		/// <param name="numberOfVariables"></param>
		/// <returns></returns>
		protected List<Func<double[], double>> createPolynomialKernels(int degree, int numberOfVariables)
		{
			var res = new List<Func<double[], double>>();
			for (int i = 1; i <= degree; i++)
			{
				res.AddRange(createPolynomialKernelsRecur(0, numberOfVariables, i, new List<int>()).ToList());
			}
			res.Add(a => 1);
			return res;
		}

		private IEnumerable<Func<double[], double>> createPolynomialKernelsRecur(int currentVar, int maxVariables, int maxDegree, List<int> selectedIndices)
		{
			if (selectedIndices.Count == maxDegree)
			{
				yield return new Func<double[], double>(d =>
				{
					double result = 1;
					foreach (var index in selectedIndices)
					{
						result *= d[index];
					}
					return result;
				});
			}
			else
			{
				for (int i = currentVar; i < maxVariables; i++)
				{
					selectedIndices.Add(i);
					foreach (var item in createPolynomialKernelsRecur(i, maxVariables, maxDegree, selectedIndices))
					{
						yield return item;
					}
					selectedIndices.RemoveAt(selectedIndices.Count - 1);
				}
			}
		}

		public MultiPolynomialRegressionModel(int degree)
		{
			this.degree = degree;
		}
	}

	class RegHeuristic : Heuristic
	{
		private Heuristic h;
		private double[] polynomialCoefficients;

		public RegHeuristic(Heuristic h)
		{
			this.h = h;
			this.polynomialCoefficients = new double[] { 0.13361382, -4.66144875, 2.35220582 };
		}

		protected override double evaluate(IState state)
		{
			double heurVal = h.getValue(state);
			return heurVal * (polynomialCoefficients[2] * heurVal + polynomialCoefficients[1]) + polynomialCoefficients[0];
		}

		public override string getDescription()
		{
			return "Regression heuristic ";
		}
	}
	*/

// BrightWire was removed (it will be replaced by another ML library); this code is excluded until then.
#if BRIGHTWIRE
	class RegressionModelHeuristic : Heuristic
	{
		public BrightWireRegressionModel model;
		FFHeuristic heur;
		List<float> modelInputs;
		double nextFFHeurResult = -1;

		public override string GetDescription()
		{
			return "Regression model heuristic";
		}

		protected override double GetValueImpl(PAD.Planner.IState state)
		{
			float heurVal = nextFFHeurResult == -1 ? (float)heur.GetValue(state) : (float)nextFFHeurResult;
			nextFFHeurResult = -1;
			modelInputs[modelInputs.Count - 1] = heurVal;
			double modelValue = model.eval(modelInputs);
			return modelValue >= 0 ? modelValue + (double)heurVal / 10000 : heurVal;    //breaking ties in this heuristic values by values of the inner heuristic 
		}

		public RegressionModelHeuristic(Problem p)
		{
			this.heur = new FFHeuristic(p);
			var features = FeaturesCalculator.generateFeaturesFromProblem(p);
			features.Add(0);    //feature dependent on the state;
			modelInputs = features.Select(d => (float)d).ToList();
		}

		public RegressionModelHeuristic(Problem p, string trainedModelFile, bool useModel = true)
			: this(p)
		{
			if (useModel)
				this.model = BrightWireRegressionModel.load(trainedModelFile);
		}

		public override void SetNextCallHint(double heuristicValue)
		{
			this.nextFFHeurResult = heuristicValue;
		}
	}
#endif

	#endregion

// BrightWire was removed (it will be replaced by another ML library); this code is excluded until then.
#if BRIGHTWIRE
	class FileBasedHeuristic : RegressionModelHeuristic
	{
		public FileBasedHeuristic(Problem p, string trainedModelFile, bool useModel = false) : base(p, trainedModelFile, useModel)
		{
			this.model = new FileBasedModel(trainedModelFile);
		}
	}
#endif

	public class FFRegressionModelHeuristicFactory
	{
		public string featuresGenPath, savedModelPath;
		bool useFFasFeature;
		TargetTransformationType transformation;
		DomainDependentSolver solver = null;
		string generatorUsedForStoringStates;

		public Heuristic create(Problem problem)
		{
			if (solver == null)
				return new SimpleFFRegressionModelHeuristic(featuresGenPath, savedModelPath, problem, useFFasFeature, transformation);
			return new SimpleFFRegressionModelHeuristic(featuresGenPath, savedModelPath, problem, useFFasFeature, transformation, solver, generatorUsedForStoringStates);
		}

		public FFRegressionModelHeuristicFactory(string featuresGeneratorPath, string savedModelPath, bool useFFHeuristicAsFeature, TargetTransformationType targeTransformation)
		{
			this.featuresGenPath = featuresGeneratorPath;
			this.savedModelPath = savedModelPath;
			this.useFFasFeature = useFFHeuristicAsFeature;
			this.transformation = targeTransformation;
		}

		public FFRegressionModelHeuristicFactory(string featuresGeneratorPath, string savedModelPath, bool useFFHeuristicAsFeature, TargetTransformationType targetTransformation, DomainDependentSolver solver,
			string generatorUsedForStoringStates) :
			this(featuresGeneratorPath, savedModelPath, useFFHeuristicAsFeature, targetTransformation)
		{
			this.solver = solver;
			this.generatorUsedForStoringStates = generatorUsedForStoringStates;
		}

	}

}
