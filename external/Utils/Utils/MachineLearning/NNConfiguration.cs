using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Utils;
using UtilsNetStandard.ExtensionMethods;
using System.IO;
using Utils.Serialization;

namespace Utils.MachineLearning
{
	[Serializable]
	public abstract class NNWeightInitialization
	{
		public abstract string Serialize();
		[JsonProperty(Order = -2)]
		public abstract string Type { get; }

		internal static NNWeightInitialization ParseAbstract(dynamic weightInitialization)
		{
			switch ((string)weightInitialization.Type)
			{
				case Gaussian_WeightInitialization.TypeName:
					return Gaussian_WeightInitialization.Parse(weightInitialization);
				case Identity_WeightInitialization.TypeName:
					return Identity_WeightInitialization.Parse(weightInitialization);
				case Xavier_WeightInitialization.TypeName:
					return Xavier_WeightInitialization.Parse(weightInitialization);
				default:
					throw new NotImplementedException();
			}
		}
	}
	[Serializable]
	public class Gaussian_WeightInitialization : NNWeightInitialization
	{
		public double Stddev { get; }

		public const string TypeName = "Gaussian";
		public override string Type => TypeName;

		public Gaussian_WeightInitialization(double stddev)
		{
			this.Stddev = stddev;
		}

		public override string Serialize()
		{
			return "Gaussian " + Stddev;
		}

		internal static NNWeightInitialization Parse(dynamic weightInitialization)
		{
			return new Gaussian_WeightInitialization((double)weightInitialization.Stddev);
		}
	}
	//"Identity",
	[Serializable]
	public class Identity_WeightInitialization : NNWeightInitialization
	{
		public double Gain { get; }
		public Identity_WeightInitialization(double gain)
		{
			this.Gain = gain;
		}
		public const string TypeName = "Identity";
		public override string Type => TypeName;

		public override string Serialize()
		{
			if (Gain == 0.1)
				return "Identity01";
			else if (Gain == 1)
				return "Identity";
			else throw new NotImplementedException();
		}

		internal static NNWeightInitialization Parse(dynamic weightInitialization)
		{
			return new Identity_WeightInitialization((double)weightInitialization.Gain);
		}
	}
	//"Ones",
	[Serializable]
	public class ConstantInitialization : NNWeightInitialization
	{
		public double Weight { get; }
		public ConstantInitialization(double weight)
		{
			this.Weight = weight;
		}
		public const string TypeName = "ConstantInitialization";
		public override string Type => TypeName;

		public override string Serialize()
		{
			return "ConstantInitialization " + Weight;
		}

		internal static NNWeightInitialization Parse(dynamic weightInitialization)
		{
			return new ConstantInitialization((double)weightInitialization.Weight);
		}
	}
	//"Zeros"
	[Serializable]
	public class Xavier_WeightInitialization : NNWeightInitialization
	{
		public bool Uniform { get; }
		public Xavier_WeightInitialization(bool uniform)
		{
			this.Uniform = uniform;
		}
		public const string TypeName = "Xavier";
		public override string Type => TypeName;

		public override string Serialize()
		{
			if (Uniform) throw new NotImplementedException(
				"Brightwire supports only gaussian xavier initialization."
			);
			return "Xavier";
		}

		internal static NNWeightInitialization Parse(dynamic weightInitialization)
		{
			return new Xavier_WeightInitialization((bool)weightInitialization.Uniform);
		}
	}
	[Serializable]
	public abstract class LearningAlgorithm
	{
		public abstract string Serialize();
		[JsonProperty(Order = -2)]
		public abstract string Type { get; }

		internal static LearningAlgorithm ParseAbstract(dynamic learningAlgorithm)
		{
			switch ((string)learningAlgorithm.Type)
			{
				case StochasticGradientDescend.TypeName:
					return StochasticGradientDescend.Parse(learningAlgorithm);
				case AdaGradOptimizer.TypeName:
					return AdaGradOptimizer.Parse(learningAlgorithm);
				case MomentumOptimizer.TypeName:
					return MomentumOptimizer.Parse(learningAlgorithm);
				case AdamOptimizer.TypeName:
					return AdamOptimizer.Parse(learningAlgorithm);
				case RMSPropOptimizer.TypeName:
					return RMSPropOptimizer.Parse(learningAlgorithm);
				case NesertovMomentum.TypeName:
					return NesertovMomentum.Parse(learningAlgorithm);
				case L2Optimizer.TypeName:
					return L2Optimizer.Parse(learningAlgorithm);
				default:
					throw new NotImplementedException();
			}
		}
	}

	public abstract class StochasticLearningAlgorithm : LearningAlgorithm
	{
		public int BatchSize { get; }
		public StochasticLearningAlgorithm(int batchSize)
		{
			this.BatchSize = batchSize;
		}
	}

	[Serializable]
	public class StochasticGradientDescend : StochasticLearningAlgorithm
	{
		public StochasticGradientDescend(int batchSize)
			: base(batchSize)
		{
		}
		public const string TypeName = "SGD";
		public override string Type => TypeName;

		public override string Serialize()
		{
			throw new NotImplementedException();
		}

		internal static LearningAlgorithm Parse(dynamic learningAlgorithm)
		{
			return new StochasticGradientDescend((int)learningAlgorithm.BatchSize);
		}
	}
	[Serializable]
	public class AdaGradOptimizer : StochasticLearningAlgorithm
	{
		public AdaGradOptimizer(int batchSize)
			: base(batchSize)
		{
		}

		public const string TypeName = "AdaGrad";
		public override string Type => TypeName;

		public override string Serialize()
		{
			return "AdaGrad";
		}

		internal static LearningAlgorithm Parse(dynamic learningAlgorithm)
		{
			return new AdaGradOptimizer((int)learningAlgorithm.BatchSize);
		}
	}
	[Serializable]
	public class MomentumOptimizer : StochasticLearningAlgorithm
	{
		public MomentumOptimizer(int batchSize)
			: base(batchSize)
		{
		}

		public const string TypeName = "Momentum";
		public override string Type => TypeName;

		public override string Serialize()
		{
			return "Momentum";
		}

		internal static LearningAlgorithm Parse(dynamic learningAlgorithm)
		{
			return new MomentumOptimizer((int)learningAlgorithm.BatchSize);
		}
	}
	[Serializable]
	public class AdamOptimizer : StochasticLearningAlgorithm
	{
		public AdamOptimizer(int batchSize)
			: base(batchSize)
		{
		}

		public const string TypeName = "Adam";
		public override string Type => TypeName;

		public override string Serialize()
		{
			return "Adam";
		}

		internal static LearningAlgorithm Parse(dynamic learningAlgorithm)
		{
			return new AdamOptimizer((int)learningAlgorithm.BatchSize);
		}
	}
	[Serializable]
	public class RMSPropOptimizer : StochasticLearningAlgorithm
	{
		public RMSPropOptimizer(int batchSize)
			: base(batchSize)
		{
		}

		public const string TypeName = "RMSProp";
		public override string Type => TypeName;

		public override string Serialize()
		{
			return "RmsProp";
		}

		internal static LearningAlgorithm Parse(dynamic learningAlgorithm)
		{
			return new RMSPropOptimizer((int)learningAlgorithm.BatchSize);
		}
	}
	[Serializable]
	public class NesertovMomentum : StochasticLearningAlgorithm
	{
		public NesertovMomentum(int batchSize)
			: base(batchSize)
		{
		}

		public const string TypeName = "NesertovMomentum";
		public override string Type => TypeName;    //don't know if tensorflow supports NesertovMomentum

		public override string Serialize()
		{
			return "Nesertov";
		}

		internal static LearningAlgorithm Parse(dynamic learningAlgorithm)
		{
			return new NesertovMomentum((int)learningAlgorithm.BatchSize);
		}
	}
	[Serializable]
	public class L2Optimizer : StochasticLearningAlgorithm
	{
		public float lambda;
		public L2Optimizer(int batchSize, float lambda = 0.1f)
			: base(batchSize)
		{
			this.lambda = lambda;
		}

		public const string TypeName = "L2Optimizer";
		public override string Type => TypeName;    //dont know if TF can use lambda param.

		public override string Serialize()
		{
			return "L2 " + lambda;
		}

		internal static LearningAlgorithm Parse(dynamic learningAlgorithm)
		{
			return new L2Optimizer((int)learningAlgorithm.BatchSize, (float)learningAlgorithm.lambda);
		}
	}

	[Serializable]
	public class LearningSettings
	{
		public readonly NNContinueConditionFactory continueConditionFactory;
		public readonly NNWeightInitialization weightInitialization;
		public readonly LearningAlgorithm learningAlgorithm;
		public float TrainingRate { get; }
		public LearningSettings(
			NNContinueConditionFactory continueConditionFactory,
			NNWeightInitialization weightInitialization,
			LearningAlgorithm learningAlgorithm,
			float trainingRate = 0.1f
		)
		{
			this.TrainingRate = trainingRate;
			this.continueConditionFactory = continueConditionFactory;
			this.weightInitialization = weightInitialization;
			this.learningAlgorithm = learningAlgorithm;
		}
		public override string ToString()
		{
			return continueConditionFactory.ToString();
		}

		internal static LearningSettings Parse(dynamic learningSettings)
		{
			NNContinueConditionFactory continueConditionFactory =
				new NNContinueConditionFactory(NN_ContinueCondition.ParseAbstract(learningSettings.continueCondition));
			NNWeightInitialization weightInitialization = NNWeightInitialization.ParseAbstract(learningSettings.weightInitialization);
			LearningAlgorithm learningAlgorithm = LearningAlgorithm.ParseAbstract(learningSettings.learningAlgorithm);
			float TrainingRate = (float)learningSettings.TrainingRate;
			return new LearningSettings(
				continueConditionFactory,
				weightInitialization,
				learningAlgorithm,
				TrainingRate
			);
		}
	}

	/// <summary>
	///		The configuration of neural network which is suposed to be passed
	///		to constructors or to factories of NNWrappers such as
	///			Brightwire
	///			CntkNNWrapper
	///			TensorflowNNWrapper
	/// </summary>
	[Serializable]
	public class NNConfiguration
	{
		public TaskType type = TaskType.Regression;

		public readonly List<NNLayer> layers;
		public readonly LearningSettings learningSettings;
		//public int TargetCount { get => layers[layers.Count - 1].OutputSize; }
		/// <summary>
		/// 
		/// </summary>
		/// <param name="inputCount"></param>
		/// <param name="layers">
		/// Output layer needs to be included in layers explicitly
		/// eg. as dense of size 1 with Identity as activation function.</param>
		/// <param name="learningSettings"></param>
		public NNConfiguration(
			List<NNLayer> layers,
			LearningSettings learningSettings
		)
		{
			this.layers = layers;
			this.learningSettings = learningSettings;
		}

		public string ToJson()
		{
			return JsonConvert.SerializeObject(this);
		}

		public static NNConfiguration Parse(dynamic obj)
		{
			// pulnocni zahada, oneliner with select/map does not work
			//List<dynamic> dynamicLayers = (List<dynamic>)obj.layers;
			List<NNLayer> layers = new List<NNLayer>();
			foreach (var layer in obj.layers/*dynamicLayers*/)
			{
				NNLayer l = NNLayer.ParseAbstract(layer);
				layers.Add(l);
			}

			var res = new NNConfiguration(
				layers,
				LearningSettings.Parse(obj.learningSettings)
			);
			res.name = obj.name;
			return res;
		}

		public static NNConfiguration FromFile(string filename)
		{
			return Parse(DynamicJsonConverter.Deserialize(
				File.ReadAllText(filename)
			));
		}
		// TODO, this needs not to be specified from constructor. Which is potential source of error.
		public string name = "not defined";
	}

	public enum TaskType
	{
		Classification,
		Regression,
		OneHotEncoding
	}

	public static class Configurations
	{
		#region LSTMs

		public static NNConfiguration simple_LSTM()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new AndCondition(new NNMaxEpochs(1000),
								 new NoIncreaseCondition(50))),
				new Gaussian_WeightInitialization(0.2),
				new AdamOptimizer(128),
				trainingRate: 0.5f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new LSTMLayer(30),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(20),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "simple_LSTM";
			return nnConfig;// File.WriteAllText("LSTM_texts.json", nnConfig.ToJson());
		}

		public static NNConfiguration LSTM_texts()
		{
			var learningSettings = new LearningSettings(new NNContinueConditionFactory(
								 new AndCondition(new NNMaxEpochs(1000),
								 new NoIncreaseCondition(100))),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(256),
				trainingRate: 0.2f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new LSTMLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(50),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "LSTM_texts";
			return nnConfig;// File.WriteAllText("LSTM_texts.json", nnConfig.ToJson());
		}

		#endregion

		#region Convolutionals

		public static NNConfiguration convGridSmall()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(50)),
				new Gaussian_WeightInitialization(0.5),
				new AdamOptimizer(16),
				trainingRate: 0.1f
			);
			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 3,3}, stride: new[] { 1,1 }, padding: new []{ 2,2 }, filtersCount: 3),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "convGridSmall";
			return nnConfig;
		}

		public static NNConfiguration gridDistanceConv()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(100)),
				new Gaussian_WeightInitialization(0.2),
				new AdamOptimizer(128),
				trainingRate: 0.2f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 2,2}, stride: new[] { 2,2 }, padding: new []{ 1,1 }, filtersCount: 5),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "gridDistanceConv";
			return nnConfig;
		}

		public static NNConfiguration gridDistanceDoubleConv()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(15)),
				new Gaussian_WeightInitialization(0.2),
				new AdamOptimizer(128),
				trainingRate: 0.2f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 2,2}, stride: new[] { 2,2 }, padding: new []{ 1,1 }, filtersCount: 1),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new ConvolutionalLayer(filterSizes: new [] { 2,2}, stride: new[] { 2,2 }, padding: new []{ 1,1 }, filtersCount: 2),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.4),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "gridDistanceDoubleConv";
			return nnConfig;
		}

		public static NNConfiguration convGrid()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new AndCondition(
					new NNMaxEpochs(10000),             //10000 epochs at most
					new OrCondition(
						new NNMaxEpochs(500),           //minimum of 500 eopch
						new NoIncreaseCondition(200)    //will stop if error didn't improve for 200 epochs
					)
				)),
				new Xavier_WeightInitialization(false),
				new RMSPropOptimizer(50),
				trainingRate: 0.1f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 4,4}, stride: new[] { 1,1 }, padding: new []{ 2,2 }, filtersCount: 2),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "convGrid";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration primes1Conv()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NNMaxEpochs(100)),
				new Gaussian_WeightInitialization(1.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 1 }, stride: new[] { 0, 1 }, padding: new []{ 0, 0 }, filtersCount: 2),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(2),
				new ActivationFunctionLayer(ActivationFunction.SoftMax)
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "primes1Conv";
			return nnConfig;
		}

		public static NNConfiguration smallConv()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(100)),
				new Gaussian_WeightInitialization(0.15),
				new AdamOptimizer(16),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 5 }, stride: new[] { 5, 1 }, padding: new []{ 0, 0 }, filtersCount: 10),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(40),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				//new DropOutLayer(0.5),
				new NNDenseLayer(30),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				//new DropOutLayer(0.5),

				//new NNDenseLayer(40),
				//new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(20),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(10),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "smallConv";
			return nnConfig;
		}


		public static NNConfiguration largeConv()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(300)),
				new Gaussian_WeightInitialization(0.15),
				new AdamOptimizer(128),
				trainingRate: 0.6f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 50 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 20),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(400),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(800),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(40),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(30),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv";
			return nnConfig;
		}

		public static NNConfiguration largeConv2()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(300)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.4f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 50 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 20),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(1500),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(1000),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(400),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv2";
			return nnConfig;
		}

		public static NNConfiguration largeConv3()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(300)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 50 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 20),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(400),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(800),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(40),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv3";
			return nnConfig;
		}

		public static NNConfiguration largeConv4()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(300)),
				new Gaussian_WeightInitialization(0.15),
				new AdamOptimizer(128),
				trainingRate: 0.3f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 50 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(400),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(800),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(40),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(30),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv4";
			return nnConfig;
		}

		public static NNConfiguration largeConv5()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(300)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 50 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(1000),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(500),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv5";
			return nnConfig;
		}

		public static NNConfiguration largeConv6()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(200)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.1f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 50 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 15),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(400),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(800),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(40),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv6";
			return nnConfig;
		}

		public static NNConfiguration largeConv7()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(200)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 5 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 15),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv8";
			return nnConfig;
		}

		public static NNConfiguration largeConv8()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(200)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 5 }, stride: new[] { 10, 1 }, padding: new []{ 0, 0 }, filtersCount: 15),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(1000),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(500),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(25),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv8";
			return nnConfig;
		}

		public static NNConfiguration largeConv9()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(200)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.1f
			);

			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 1, 50 }, stride: new[] { 20, 1 }, padding: new []{ 0, 0 }, filtersCount: 10),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(400),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(800),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(100),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(40),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeConv9";
			return nnConfig;
		}


		#endregion

		#region Feed-forward

		public static NNConfiguration tinyFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: false),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(10),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(4),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				//new DropOutLayer(0.5),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "tinyFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration smallFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(16),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(16),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(8),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				//new NNDenseLayer(4),
				//new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "smallFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration simpleFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "simpleFF";
			return nnConfig; // File.WriteAllText("simpleFF.json", nnConfig.ToJson());
		}


		public static NNConfiguration largeFF2()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(1024),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(1024),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeFF2";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration deepFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "deepFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration narrowFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
					new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(16),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(16),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(8),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(8),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(8),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(8),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(8),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "narrowFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration squareFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(256),
				trainingRate: 0.5f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
					new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "squareFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}


		public static NNConfiguration wideFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(1024),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "wideFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration wideFFClassification()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(100)),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(1024),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "wideFF";
			nnConfig.type = TaskType.Classification;
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration smallFFClassification1()
		{
			var learningSettings = new LearningSettings(
			new NNContinueConditionFactory(new NoIncreaseCondition(50)),
			new Xavier_WeightInitialization(uniform: true),
			new AdamOptimizer(128),
			trainingRate: 0.1f);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "smallFFClassification1";
			nnConfig.type = TaskType.Classification;
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration smallFFClassification2()
		{
			var learningSettings = new LearningSettings(
			new NNContinueConditionFactory(new NoIncreaseCondition(50)),
			new Gaussian_WeightInitialization(0.1),
			new AdamOptimizer(128),
			trainingRate: 0.1f);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "smallFFClassification2";
			nnConfig.type = TaskType.Classification;
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration smallFFClassification3()
		{
			var learningSettings = new LearningSettings(
			new NNContinueConditionFactory(new NoIncreaseCondition(50)),
			new Gaussian_WeightInitialization(0.1),
			new AdamOptimizer(128),
			trainingRate: 0.1f);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "smallFFClassification3";
			nnConfig.type = TaskType.Classification;
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration smallFFClassification4()
		{
			var learningSettings = new LearningSettings(
			new NNContinueConditionFactory(new NoIncreaseCondition(50)),
			new Gaussian_WeightInitialization(0.1),
			new AdamOptimizer(128),
			trainingRate: 0.1f);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};

			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "smallFFClassification4";
			nnConfig.type = TaskType.Classification;
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration largeFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration FF_sas(int iteration)
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(10 + 2 * iteration)),
				//new NNMaxEpochs(10 + 5 * iteration),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.15f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "FF_sas";
			return nnConfig;
		}

		public static NNConfiguration FF_sasSmall(int iteration)
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(10 + 5 * iteration)),
				//new NNMaxEpochs(10 + 5 * iteration),
				new Xavier_WeightInitialization(uniform: true),
				new AdamOptimizer(128),
				trainingRate: 0.15f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "FF_sasSmall";
			return nnConfig;
		}

		public static NNConfiguration shortTime()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NNMaxTime(0.01)),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.1f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),

				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largeFF2";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration largerFF()
		{
			var learningSettings = new LearningSettings(
				new NNContinueConditionFactory(new NoIncreaseCondition(1000)),
				new Gaussian_WeightInitialization(0.2),
				new AdamOptimizer(256),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(4096),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				//new DropOutLayer(0.5),
				new NNDenseLayer(2048),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(1024),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				//new DropOutLayer(0.5),
				new NNDenseLayer(512),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				//new DropOutLayer(0.5),
				new NNDenseLayer(32),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			nnConfig.name = "largerFF";
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		#endregion

	}

}
