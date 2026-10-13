using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils;
using Utils.MachineLearning;

namespace NeuralNetTrainer
{
	public static class ConfigFiles
	{
		public static NNConfiguration LSTM_texts()
		{
			var learningSettings = new LearningSettings(
				new NNMaxEpochs(500),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.1f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new LSTMLayer(300),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(320),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(320),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			return nnConfig;// File.WriteAllText("LSTM_texts.json", nnConfig.ToJson());
		}

		public static NNConfiguration convGridSmall()
		{
			var learningSettings = new LearningSettings(
				new NoIncreaseCondition(50),
				new Gaussian_WeightInitialization(0.5),
				new AdamOptimizer(128),
				trainingRate: 0.1f // Volitelny argument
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
			return nnConfig;
		}

		public static NNConfiguration gridDistanceConv()
		{
			var learningSettings = new LearningSettings(
				new NoIncreaseCondition(20),
				new Gaussian_WeightInitialization(0.2),
				new AdamOptimizer(128),
				trainingRate: 0.2f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 2,2}, stride: new[] { 2,2 }, padding: new []{ 1,1 }, filtersCount: 2),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			return nnConfig;
		}

		public static NNConfiguration gridDistanceDoubleConv()
		{
			var learningSettings = new LearningSettings(
				new NoIncreaseCondition(20),
				new Gaussian_WeightInitialization(0.2),
				new AdamOptimizer(128),
				trainingRate: 0.2f // Volitelny argument
			);
			var layers = new List<NNLayer>()
			{
				new ConvolutionalLayer(filterSizes: new [] { 2,2}, stride: new[] { 2,2 }, padding: new []{ 1,1 }, filtersCount: 2),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new ConvolutionalLayer(filterSizes: new [] { 2,2}, stride: new[] { 2,2 }, padding: new []{ 1,1 }, filtersCount: 2),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new FlatteningLayer(),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			return nnConfig;
		}


		public static NNConfiguration convGrid()
		{
			var learningSettings = new LearningSettings(
				new AndCondition(
					new NNMaxEpochs(10000),				//10000 epochs at most
					new OrCondition(
						new NNMaxEpochs(500),			//minimum of 500 eopch
						new NoIncreaseCondition(200)	//will stop if error didn't improve for 200 epochs
					)
				),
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
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration file1()
		{
			var learningSettings = new LearningSettings(
				new NNMaxEpochs(2000),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(72),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(1),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration simpleFF()
		{
			var learningSettings = new LearningSettings(
				new NoIncreaseCondition(100),
				new Gaussian_WeightInitialization(0.1),
				new AdamOptimizer(128),
				trainingRate: 0.2f
			);

			var layers = new List<NNLayer>()
			{
				new NNDenseLayer(256),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new NNDenseLayer(128),
				new ActivationFunctionLayer(ActivationFunction.Relu),
				new DropOutLayer(0.5),
				new NNDenseLayer(64),
				new ActivationFunctionLayer(ActivationFunction.Relu),
			};
			var nnConfig = new NNConfiguration(layers, learningSettings);
			return nnConfig; // File.WriteAllText("convGrid.json", nnConfig.ToJson());
		}

		public static NNConfiguration primes1Conv()
		{
			var learningSettings = new LearningSettings(
				new NNMaxEpochs(100),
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
			return nnConfig;
		}


	}
}
