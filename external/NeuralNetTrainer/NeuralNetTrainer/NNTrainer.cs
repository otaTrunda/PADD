using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using ProtoBuf;
using BrightWire;
using BrightWire.ExecutionGraph;
using BrightWire.Models;
using GraphUtils;
using BrightWire.ExecutionGraph.Node.Layer.NewLayers.DBLayers;
using GraphUtils.Graphs;
using NeuralNetTrainer.TrainingSamples;
using BrightWire.ExecutionGraph.Node.Layer;
using Utils;
using Utils.ExtensionMethods;
using Utils.MachineLearning;
using Utils.Serialization;
using UtilsNetStandard.ExtensionMethods;

namespace NeuralNetTrainer
{
	/// <summary>
	/// A higher-level wrapper over the Brightwire library. Allows to train the network based on given configuration, store trained networks and visualize them. 
	/// Provides additional optiions like wether the trainer should use CPU or GPU, etc.
	/// </summary>
	public class NNTrainer
	{
		public static string ResultsFilePrefix = "";

		public NNTrainer(string workingDir = ".", TrainingSampleArrayDB<double> DB = null, TrainingSampleDB<IntLabeledGraph> graphDB = null)
		{
			this.DB = DB;
			this.graphDB = graphDB;
			this.workingDir = workingDir;
			if (!Directory.Exists(workingDir))
				Directory.CreateDirectory(workingDir);
		}

		private string workingDir;

		public bool USE_GPU = false;

		private bool wasFlatteningLayerAdded = false;

		private GraphModel bestNetwork;
		public double bestTrainErr, bestTestErr;

		private Action<List<(float[,] weights, float bias)>> onEpochStartAction;
		private Action<IGraphEngine> netVisualizationAction = new Action<IGraphEngine>(n =>
			{
				var visForm = new NNVisualizer.NNvis();
				visForm.draw(n);
				visForm.ShowDialog();
			});	

		private TrainingSampleArrayDB<double> DB;
		private TrainingSampleDB<IntLabeledGraph> graphDB;

		private DataNormalizer normalizer = null;

		private void scheduleLearningRateChange(IGraphTrainingEngine engine, float originalTrainingRate, int expectedNumberOfEpochs)
		{
			engine.LearningContext.ScheduleLearningRate(expectedNumberOfEpochs / 16, originalTrainingRate / 2);
			engine.LearningContext.ScheduleLearningRate(expectedNumberOfEpochs / 8, originalTrainingRate / 4);
			engine.LearningContext.ScheduleLearningRate(expectedNumberOfEpochs / 4, originalTrainingRate / 8);
			engine.LearningContext.ScheduleLearningRate(expectedNumberOfEpochs / 2, originalTrainingRate / 16);
			engine.LearningContext.ScheduleLearningRate(expectedNumberOfEpochs, originalTrainingRate / 32);
		}

		#region Network training methods

		/// <summary>
		/// Trains a neural net on the given file and stores the trained model into "outputFile"
		/// </summary>
		/// <param name="samplesFile"></param>
		/// <param name="outputFile"></param>
		public Network trainNNFromFile(string samplesFile, int[] inputDimensions, int outputsCount, string configFile)
		{
			var nnConfiguration = NNConfiguration.FromFile(configFile);
			var samples = TrainingSamplesGenerator.loadSamplesSimple(samplesFile, inputDimensions.Product(), outputsCount);
			return trainNNFromSamples(samples, nnConfiguration, NormalizationSettings.None, inputDimensions, evaluateOnInputFile: true, writeNetInputs: true);
		}

		/// <summary>
		/// Trains NN using on given samples using the given configuration. The main training method.
		/// </summary>
		/// <param name="samples">Set of all samples (will be splitted to training and test)</param>
		/// <param name="inputDimensions">Dimensions of the input tensor. For FF networks this should contain a single number that denotes the number of inputs, for 2D-Conv networks, there should be 2 numbers denoting height and width of 
		/// expected 2D inputs, etc. If no dimensions are provided, data are treated as flat, i.e. 1D vectors.</param>
		/// <param name="configuration">File that contains description of net architecture, training algorithm and other parameters</param>
		/// <param name="evaluateOnInputFile">If set to true, after the training all samples will be written into a file and the trained network will be use to evaluate each sample. Resulst will also be written. The file name is "netResults.tsv"</param>
		/// <param name="visualizeNet"></param>
		/// <param name="onImprovement"></param>
		/// <param name="writeNetInputs"></param>
		/// <param name="inputsNormalization"></param>
		/// <param name="outputsNormalization"></param>
		/// <param name="networkForPostTraining"></param>
		/// <param name="isTimeSeriesData">If set to true, a different algorithm will be used to split samples into training and test parts. In this case the test part will contain several continuous sections of samples. 
		/// If set to false, test samples will be selected uniformly randomly from <paramref name="samples"/>.</param>
		/// /// <param name="testSamples">If test samples are given explicitly, it will be used and the all samples given by <paramref name="samples"/> will be used for training</param>
		/// <returns></returns>
		public Network trainNNFromSamples(
			List<TrainingSample> samples,
			NNConfiguration configuration,
			NormalizationSettings dataNormalization,
			int[] inputDimensions = null,
			bool evaluateOnInputFile = false,
			NetVisualizationOptions visualizeNet = NetVisualizationOptions.never,
			Action<List<(float[,] weights, float bias)>> onImprovement = null,
			bool writeNetInputs = false,
			Network networkForPostTraining = null,
			List<TrainingSample> testSamples = null, 
			bool isTimeSeriesData = false
			)
		{
			int randomSeed = new Random().Next();
			if (inputDimensions == null) inputDimensions = new int[] { samples.First().inputs.Length }; //when no inputs dimensions are provided, data are treated as flat, i.e. 1D vectors

			string inputsFile = Path.Combine(workingDir, "netInputs.tsv");

			if (File.Exists(inputsFile)) File.Delete(inputsFile);
			if (writeNetInputs)
			{
				Console.WriteLine("writing net inputs into a file. Started at " + DateTime.Now.ToString());

				using (var inputWritter = new StreamWriter(inputsFile))
				{
					foreach (var item in samples)
					{
						inputWritter.WriteLine(item.ToTSVString());
						//inputWritter.WriteLine();
					}
				}
				Console.WriteLine("DONE writing net inputs into a file. Ended at " + DateTime.Now.ToString());
			}

			var dataTables = createDataTables(samples, inputDimensions, configuration, dataNormalization, randomSeed, networkForPostTraining, testSamples, isTimeSeriesData);
			var network = trainNNFromDataTable(dataTables.trainingDataTable, dataTables.testDataTable, 
				configuration, inputDimensions, dataTables.targetSize, this.workingDir, evaluateOnInputFile, visualizeNet, onImprovement, writeNetInputs, networkForPostTraining);

			if (evaluateOnInputFile)
			{
				string resultsFile = Path.Combine(workingDir, ResultsFilePrefix + "netResults.tsv");
				EvaluateNetworkOnSamples(dataTables.trainingSamples, dataTables.testSamples, network, resultsFile, new MSE());
			}

			return network;
		}

		/// <summary>
		/// Trains NN using on given samples using several configurations. Returns the list of trained networks ordered by their test-error, lowest first.
		/// </summary>
		/// <param name="samples">Set of all samples (will be splitted to training and test)</param>
		/// <param name="inputDimensions">Dimensions of the input tensor. For FF networks this should contain a single number that denotes the number of inputs, for 2D-Conv networks, there should be 2 numbers denoting height and width of 
		/// expected 2D inputs, etc. If no dimensions are provided, data are treated as flat, i.e. 1D vectors.</param>
		/// <param name="configuration">File that contains description of net architecture, training algorithm and other parameters</param>
		/// <param name="evaluateOnInputFile">If set to true, after the training all samples will be written into a file and the trained network will be use to evaluate each sample. Resulst will also be written. The file name is "netResults.tsv"</param>
		/// <param name="visualizeNet"></param>
		/// <param name="onImprovement"></param>
		/// <param name="writeNetInputs"></param>
		/// <param name="useDataNormalization"></param>
		/// <param name="networkForPostTraining"></param>
		/// /// <param name="testSamples">If test samples are given explicitly, it will be used and the all samples given by <paramref name="samples"/> will be used for training</param>
		/// <returns></returns>
		public List<Network> trainNNWithSeveralConfigurations(
			List<TrainingSample> samples,
			List<NNConfiguration> configurations,
			NormalizationSettings dataNormalization,
			int[] inputDimensions = null,
			bool isTimeSeriesData = false
		)
		{
			int randomSeed = 123567;
			if (inputDimensions == null) inputDimensions = new int[] { samples.First().inputs.Length }; //when no inputs dimensions are provided, data are treated as flat, i.e. 1D vectors

			if (File.Exists("netInputs.tsv")) File.Delete("netInputs.tsv");

			Console.WriteLine("writing net inputs into file " + Path.GetFullPath("netInputs.tsv") + " . Started at " + DateTime.Now.ToString());
			using (var inputWritter = new StreamWriter("netInputs.tsv"))
			{
				foreach (var item in samples)
				{
					inputWritter.WriteData(item.inputs, "\t");
					inputWritter.WriteLine();
					//inputWritter.WriteLine(string.Join("\t", item.inputs));
				}
			}
			Console.WriteLine("DONE writing net inputs into a file. Ended at " + DateTime.Now.ToString());

			string folderName = "results";
			if (Directory.Exists(folderName))
				Directory.Delete(folderName, recursive: true);
			Directory.CreateDirectory(folderName);
			List<(double trainingErr, double testErr, string config, Network net)> networks = new List<(double trainingErr, double testErr, string config, Network net)>();

			foreach (var configuration in configurations)
			{
				string outputDir = Path.Combine(folderName, configuration.name);
				Directory.CreateDirectory(outputDir);
				string outputFile = Path.Combine(outputDir, "netResults.tsv");

				var dataTables = createDataTables(samples, inputDimensions, configuration, dataNormalization, randomSeed, isTimeSeriesData: isTimeSeriesData);
				var network = trainNNFromDataTable(dataTables.trainingDataTable, dataTables.testDataTable, configuration, inputDimensions, dataTables.targetSize, evaluateOnInputFile: true, workingDirectory: outputDir);

				var errors = EvaluateNetworkOnSamples(dataTables.trainingSamples, dataTables.testSamples, network, outputFile, new MSE());
				networks.Add((errors.trainingError, errors.testError, configuration.name, network));
			}
			File.WriteAllLines(Path.Combine(folderName, "stats.tsv"), networks.Select(n => n.config + "\t" + n.trainingErr.ToString() + "\t" + n.testErr.ToString()));
			return networks.OrderBy(q => q.testErr).Select(q => q.net).ToList();
		}

		private (double trainingError, double testError) EvaluateNetworkOnSamples(List<TrainingSample> trainingData, List<TrainingSample> testData, Network net, string outputFile, ErrorMetric errorMetric)
		{
			Console.WriteLine("Evaluating the network on input samples and writing results to " + outputFile + ". Started at " + DateTime.Now.ToString());
			double totalTrainingErr = 0, totalTestErr = 0;

			var trainingOutputs = net.evaluateMany(trainingData, useNormalization: true);
			var testOutputs = net.evaluateMany(testData, useNormalization: true);

			using (var writter = new StreamWriter(outputFile))
			{
				int ID = 1;
				writter.WriteLine("SampleID\twasTraining\tTargets\tNetOutputs\tUserData");
				foreach (var item in trainingData.Zip(trainingOutputs, (a,b) => (sample: a, output: b)))
				{
					writter.Write(ID++ + "\t");
					writter.Write(true.ToString() + "\t");
					
					writter.Write(string.Join(" ", item.sample.targets) + "\t");
					//var outputs = net.evaluate(item, useNormalization: true).ToDoubles();
					writter.Write(string.Join(" ", item.output) + "\t");
					totalTrainingErr += errorMetric.Compute(item.sample.targets, item.output.ToDoubles());

					writter.Write(item.sample.userData + "\t");
					writter.WriteLine();
				}

				foreach (var item in testData.Zip(testOutputs, (a, b) => (sample: a, output: b)))
				{
					writter.Write(ID++ + "\t");
					writter.Write(false.ToString() + "\t");
					writter.Write(string.Join(" ", item.sample.targets) + "\t");
					//var outputs = net.evaluate(item, useNormalization: true).ToDoubles();
					writter.Write(string.Join(" ", item.output) + "\t");
					totalTestErr += errorMetric.Compute(item.sample.targets, item.output.ToDoubles());

					writter.Write(item.sample.userData + "\t");
					writter.WriteLine();
				}

			}
			Console.WriteLine("Network evaluation ended at " + DateTime.Now.ToString());
			return (totalTrainingErr / trainingData.Count, totalTestErr / testData.Count);
		}


		private (IDataTable trainingDataTable, IDataTable testDataTable, int targetSize, List<TrainingSample> trainingSamples, List<TrainingSample> testSamples)
		createDataTables(List<TrainingSample> samples, int[] inputDimensions,
			NNConfiguration configFile, NormalizationSettings dataNormalization, int randomSeed = 123, Network networkForPostTraining = null, List<TrainingSample> testSamples = null, bool isTimeSeriesData = false)
		{
			if (testSamples != null)
				throw new NotImplementedException();

			int targetSize = samples.First().targets.Length;

			var splitting = isTimeSeriesData ? TrainingSample.SplitToIndicesForSeries(samples.Count, new Random(randomSeed)) : TrainingSample.SplitToIndices(samples.Count, new Random(randomSeed));

			if (networkForPostTraining != null)     //network already expects some specific normalization. This must be kept.
			{
				this.normalizer = networkForPostTraining.normalizer;
			}
			else
			{
				//normalizing the samples
				//var transformed = TrainingSample.normalizeSamples(samples, dataNormalization);
				this.normalizer = TrainingSample.trainNormalizer(samples, dataNormalization);
			} 
			
			bool isConvolutional = isConvolutionalNetworkArchitecture(configFile);
			bool isRecurent = isRecurentNetworkArchitecture(configFile);

			var trainingSamples = samples.ElementsAt(splitting.firstIndices).ToList();
			var testingSamples = samples.ElementsAt(splitting.secondIndices).ToList();

			var trainingDataTable = transformInputs2(normalizer.TransformTrainingSamples(trainingSamples), isConvolutional, isRecurent, () => inputDimensions[0], inputDimensions.Length > 1 ? inputDimensions[1] : 1, containsHugeData: true);
			var testDataTable = transformInputs2(normalizer.TransformTrainingSamples(testingSamples), isConvolutional, isRecurent, () => inputDimensions[0], inputDimensions.Length > 1 ? inputDimensions[1] : 1);

			return (trainingDataTable, testDataTable, targetSize, trainingSamples, testingSamples);
		}


		/// <summary>
		/// Trains the network on datasamples already transformed to brightwire inner representation - DataTable. Should not be called directly.
		/// </summary>
		/// <param name="trainingDataTable"></param>
		/// <param name="testDataTable"></param>
		/// <param name="configFile"></param>
		/// <param name="inputShape"></param>
		/// <param name="targetSize"></param>
		/// <param name="workingDirectory"></param>
		/// <param name="evaluateOnInputFile"></param>
		/// <param name="visualizeNet"></param>
		/// <param name="onImprovement"></param>
		/// <param name="writeNetInputs"></param>
		/// <param name="networkForPostTraining"></param>
		/// <returns></returns>
		public Network trainNNFromDataTable(IDataTable trainingDataTable, IDataTable testDataTable, NNConfiguration configFile, int[] inputShape, int targetSize, string workingDirectory, bool evaluateOnInputFile = false,
			NetVisualizationOptions visualizeNet = NetVisualizationOptions.never, Action<List<(float[,] weights, float bias)>> onImprovement = null,
			bool writeNetInputs = false, Network networkForPostTraining = null)
		{
			this.onEpochStartAction = onImprovement;

			NNContinueConditionFactory nnContinueCondition;

			int BATCH_SIZE = 128;	//default value. might be changed by the config file
			float TRAINING_RATE = 0.1f; //default value. might be changed by the config file
			bool isConvolutional = isConvolutionalNetworkArchitecture(configFile);
			bool isRecurent = isRecurentNetworkArchitecture(configFile);

			this.bestTrainErr = double.MaxValue; this.bestTestErr = double.MaxValue;

			using (var lap = USE_GPU ? BrightWireGpuProvider.CreateLinearAlgebra(0) : BrightWireProvider.CreateLinearAlgebra())
			{
				var graph = new GraphFactory(lap);
				var errorMetric = graph.ErrorMetric.Quadratic;
				if (configFile.type == TaskType.Classification)
					errorMetric = graph.ErrorMetric.BinaryClassification;

				var trainingData = graph.CreateDataSource(trainingDataTable);
				var testData = graph.CreateDataSource(testDataTable);

				setConfigurationFromFile(configFile, graph, out nnContinueCondition, ref TRAINING_RATE, ref BATCH_SIZE);

				var engine = graph.CreateTrainingEngine(trainingData, TRAINING_RATE, BATCH_SIZE);
				int expectedEpochs = 5000;
				if (isConvolutional) expectedEpochs = 1000;
				if (isRecurent) expectedEpochs = 1000;
				scheduleLearningRateChange(engine, TRAINING_RATE, expectedEpochs);

				WireBuilder builder = graph.Connect(engine);    //creates the builder object
				if (configFile == null)
					throw new ArgumentException();
				builder = createNetworkArchitecture(configFile, builder, graph, engine);

				builder.AddFeedForward(targetSize);
				switch (configFile.type)
				{
					case TaskType.Classification:
						builder.Add(graph.SigmoidActivation());
						break;
					case TaskType.OneHotEncoding:
						builder.Add(graph.SoftMaxActivation());
						break;
					case TaskType.Regression:
						break;
				}

				if (isRecurent)  //adds a backprop layer with error metric to enforce learning
					builder.AddBackpropagationThroughTime(errorMetric);
				else
					builder.AddBackpropagation(errorMetric);
				
				Console.WriteLine("Samples count: training: " + trainingData.RowCount + " test: " + testData.RowCount + " total: " + (trainingData.RowCount + testData.RowCount));
				GraphFactory.printNetworkArchitecture(engine);
				if (visualizeNet >= NetVisualizationOptions.atStart)
					this.netVisualizationAction?.Invoke(engine);

				if (networkForPostTraining != null)
				{
					//engine.LoadParametersFrom(networkForPostTraining.model.Graph);
					Network.copyTo(networkForPostTraining.model, engine, onlyAddToOriginal: false);
				}

				engine.Train3(nnContinueCondition, testData, errorMetric, batchSize: BATCH_SIZE,
					onImprovement: (eng, bn, trainErr, testErr) =>
					{
						this.bestTrainErr = trainErr; this.bestTestErr = testErr;

						bestNetwork = bn;
						Network net = new Network(graph.CreateEngine(bestNetwork?.Graph ?? engine.Graph), inputShape, targetSize, isConvolutional, isRecurent, normalizer);

						net.save(Path.Combine(workingDirectory, "trainedNet.bin"));
						if (visualizeNet == NetVisualizationOptions.onImprovement) netVisualizationAction(eng);
					},
					testCadence: isConvolutional ? 10 : 20,
					trainingProgressLogFile: Path.Combine(workingDirectory, "trainingLog.tsv"),
					onEpochStart: (a, b) => { onEpochStartMethod(a, b); if (visualizeNet == NetVisualizationOptions.afterEachEpoch) netVisualizationAction(a); });

				Network trainedNetwork = new Network(graph.CreateEngine(bestNetwork?.Graph ?? engine.Graph), inputShape, targetSize, isConvolutional, isRecurent, normalizer);
				Console.WriteLine();
				Console.WriteLine("Training ended at " + DateTime.Now.ToString());
				trainedNetwork.save(Path.Combine(workingDirectory, "trainedNet.bin"));

				if (visualizeNet == NetVisualizationOptions.atTheEnd)
					this.netVisualizationAction?.Invoke(engine);

				return trainedNetwork ;
			}
		}

		[Obsolete]
		public Network trainGraphConvolutional(ref List<(IntLabeledGraph input, float[] target, string userData)> samples, NNConfiguration configFile,
			NetVisualizationOptions visualizeNet = NetVisualizationOptions.atStart, string newSamplesFile = null)
		{
			//(int filtersCount, int graphFiltersSize, int nodeLabelSize, int filterPositions) = getGraphConvLayersParams(configFile);
			GraphConvolutionalLayer layer = getGraphConvLayersParams(configFile);

			/*
			System.Collections.Concurrent.ConcurrentBag<TrainingSample> newSamplesConcurent = new System.Collections.Concurrent.ConcurrentBag<TrainingSample>();
			System.Threading.Tasks.Parallel.ForEach(samples, s =>
				{
					var field = IntLabeledGraph.transformTo2DField(s.input, graphFiltersSize, filterPositions);
					int fieldWidth = field.GetLength(1);
					int fieldHeigth = field.GetLength(0);
					TrainingSample sample = new TrainingSample(field.Flatten(), s.target, fieldWidth, fieldHeigth);
					newSamplesConcurent.Add(sample);
				});
			maxFieldWidth = newSamplesConcurent.Max(s => s.originalWidth);
			maxFieldHeigth = newSamplesConcurent.Max(s => s.originalHeight);
			var newSamples = newSamplesConcurent.ToList();
			*/

			List<TrainingSample> newSamples;

			if (newSamplesFile != null)
				newSamples = BinarySerialization.Deserialize<List<TrainingSample>>(newSamplesFile);
			else
				newSamples = samples.Select(s =>
				{
					var field = IntLabeledGraph.transformTo2DField(s.input, layer.graphFilterSize, layer.filterPositions);
					TrainingSample sample = new TrainingSample(field.Flatten().ToDoubles(), s.target.ToDoubles(), field.GetLength(1), field.GetLength(0));
					return sample;
				}).ToList();
			

			if (newSamplesFile == null)
				BinarySerialization.Serialize(newSamples, "samples3.bin");

			int maxVertexCount = samples.Max(s => s.input.VertexCount);

			int maxFieldHeigth = newSamples.Max(s => s.originalHeight);
			double avgFieldHeigth = newSamples.Average(s => s.originalHeight);
			int minFieldHeigth = newSamples.Min(s => s.originalHeight);

			int maxFieldWidth = newSamples.Max(s => s.originalWidth);
			double avgFieldWidth = newSamples.Average(s => s.originalWidth);
			int minFieldWidth = newSamples.Min(s => s.originalWidth);

			int nnWidth = (int)Math.Ceiling(avgFieldWidth);
			int nnHeight = /*(int)Math.Ceiling(avgFieldHeigth);*/ maxFieldHeigth;

			samples.Clear();
			return trainNNFromSamples(newSamples, configFile, NormalizationSettings.Variance, new int[] { nnHeight, nnWidth }, evaluateOnInputFile: true, visualizeNet: visualizeNet);
		}

		#endregion

		#region Support methods

		private GraphConvolutionalLayer getGraphConvLayersParams(NNConfiguration nnConfig)
		{
			return (GraphConvolutionalLayer)nnConfig.layers.Where(layer => layer is GraphConvolutionalLayer).Single();
		}

		private bool isRecurentNetworkArchitecture(NNConfiguration nnConfig)
		{
			return nnConfig.layers.Where(layer =>
					layer is LSTMLayer
				||
					layer is GRULayer
			).Any();
		}

		private bool isConvolutionalNetworkArchitecture(NNConfiguration nnConfig)
		{
			return nnConfig.layers.Where(layer => layer is ConvolutionalLayer).Any();
		}

		private Convolutional getFirstConvLayer(INode node)
		{
			if (node is Convolutional)
				return (Convolutional)node;
			if (node.Output.Count > 0)
				return getFirstConvLayer(node.Output.First().SendTo);
			return null;
		}
		
		#endregion

		private void onEpochStartMethod(IGraphEngine engine, GraphModel g)
		{
			if (this.onEpochStartAction != null)
			{
				List<(float[,] weights, float bias)> convParameters = new List<(float[,] weights, float bias)>();
				var convLayer = getFirstConvLayer(engine.Start);
				int filterWidth = convLayer.FilterWidth;
				for (int i = 0; i < convLayer._filter.ColumnCount; i++)
				{
					convParameters.Add((convLayer._filter.Column(i).Data.Data.Reshape(filterWidth), convLayer._bias.Data.Data[i]));
				}
				onEpochStartAction(convParameters);
			}
		}

		#region creating network architecture and configuration

		private WireBuilder createNetworkArchitecture(NNConfiguration nnConfig, WireBuilder builder, GraphFactory graph, IGraphTrainingEngine engine)
		{
			bool wasConvLayerAdded = false;
			NNLayer lastItem = null;
			foreach (var item in nnConfig.layers)
			{
				addLayer(item, builder, graph, engine, ref wasConvLayerAdded);
				lastItem = item;
			}
			// This check might be outdated and unneccecarry, consider deliting it.
			if (lastItem is ActivationFunctionLayer &&
				(lastItem as ActivationFunctionLayer).ActivationFunction == ActivationFunction.Identity)
				throw new ArgumentException("Last layer should not be specified explicitly. It will be added automatically based on number of targets.");
			if (wasConvLayerAdded && !wasFlatteningLayerAdded)
				Console.WriteLine("WARNING: You added convolutional layer but not the flattening layer to the network!");
			return builder;
		}

		private void addLayer(NNLayer layer, WireBuilder builder, GraphFactory graph, IGraphTrainingEngine engine, ref bool wasConvLayerAdded)
		{
			int size = 0;
			switch(layer)
			{
				case NNDenseLayer feedForwardLayer:
					builder.AddFeedForward(feedForwardLayer.OutputSize);
					break;
				case ConvolutionalLayer convolutionalLayer:
					{
						int filtersCount = convolutionalLayer.FiltersCount;
						int[] padding = convolutionalLayer.Padding;
						int[] filterSizes = convolutionalLayer.FilterSizes;
						int[] stride = convolutionalLayer.Stride;

						if (padding.Length == 0 || padding.Length > 2 || (padding.Length == 2 && padding[0] != padding[1]))
							throw new NotImplementedException("Padding has to be the same in all dimensions and there must be 2 dimensions");
						if (filterSizes.Length != 2)
							throw new NotImplementedException("Dimension of filters has to be 2");
						//if (stride.Length == 0 || stride.Length > 2 || (stride.Length == 2 && stride[0] != stride[1]))
						//	throw new NotImplementedException("Stride has to be the same in all dimensions and thre must be 2 dimensions");

						builder.AddConvolutional(filtersCount, padding[0], filterSizes[1], filterSizes[0], stride[0], stride[1],
							shouldBackpropagate: wasConvLayerAdded);
						wasConvLayerAdded = true;
						break;
					}
				case GraphConvolutionalLayer graphConvolutionalLayer:
					{
						int filtersCount = graphConvolutionalLayer.filtersCount;
						int graphFilterSize = graphConvolutionalLayer.graphFilterSize;
						int graphNodeLabelSize = graphConvolutionalLayer.graphNodeLabelSize;
						int filterPositions = graphConvolutionalLayer.filterPositions;

						int convFilterWidth = graphFilterSize + graphNodeLabelSize;
						int convFilterHeight = graphFilterSize;
						int strideWidth = convFilterWidth;
						int strideHeight = convFilterHeight;
						int padding = 0;

						builder.AddConvolutional(filtersCount, padding, convFilterWidth, convFilterHeight, strideWidth, strideHeight, false);
						wasConvLayerAdded = true;
						break;
					}
				/*case "GraphConvolutionalWithReLUAndPooling":
					{
						int filtersCount = int.Parse(splitted[1]);
						int graphFilterSize = int.Parse(splitted[2]);
						int graphNodeLabelSize = int.Parse(splitted[3]);
						int filterPositions = int.Parse(splitted[4]);

						int convFilterWidth = graphFilterSize + graphNodeLabelSize;
						int convFilterHeight = graphFilterSize;
						int strideWidth = convFilterWidth;
						int strideHeight = convFilterHeight;
						int padding = 0;

						builder.AddConvolutional(filtersCount, padding, convFilterWidth, convFilterHeight, strideWidth, strideHeight, false);
						wasConvLayerAdded = true;

						builder.Add(graph.ReluActivation());

						builder.AddMaxPooling(filterPositions, 1, filterPositions, 1);
						break;
					}*/

				case LSTMLayer lstmLayer:
					builder.AddLstm(new float[lstmLayer.memorySize]);
					break;
				case DropOutLayer dropOutLayer:
					builder.AddDropOut((float)dropOutLayer.DropOutProbability);
					break;
				case FlatteningLayer flatteningLayer:
					builder.Transpose();
					wasFlatteningLayerAdded = true;
					break;
				case ActivationFunctionLayer activationFunctionLayer:
					{
						switch (activationFunctionLayer.ActivationFunction)
						{
							case ActivationFunction.Relu:
								builder.Add(graph.ReluActivation());
								break;
							case ActivationFunction.SoftMax:
								builder.Add(graph.SoftMaxActivation());
								break;
							case ActivationFunction.Sigmoid:
								builder.Add(graph.SigmoidActivation());
								break;
							case ActivationFunction.LeakyRelu:
								builder.Add(graph.LeakyReluActivation());
								break;
							case ActivationFunction.TanhA:
								builder.Add(graph.TanhActivation());
								break;
							case ActivationFunction.Identity:
								break;
							default:
								throw new NotImplementedException();
						}
						break;
					}
				default:
					throw new NotImplementedException();
			}
		}

		private void setConfigurationFromFile(NNConfiguration nnConfig, GraphFactory graph, out NNContinueConditionFactory nnContinueConditionFactory, ref float trainingRate, ref int batchSize)
		{
			if (nnConfig == null) //using default settings
			{
				graph.CurrentPropertySet
					//.Use(graph.L1(0.1f).Create(graph.CurrentPropertySet))
					//.Use(graph.L2(0.1f).Create(graph.CurrentPropertySet))
					.Use(graph.GradientDescent.RmsProp)
					.Use(graph.WeightInitialisation.Xavier);
				//.Use(graph.WeightInitialisation.GaussianWithStdDev(0.1));
				trainingRate = 0.1f;

				nnContinueConditionFactory = new NNContinueConditionFactory(new OrCondition(
					new NNMaxEpochs(10),
					new TestErrorCondition(0d)
					));
			}
			else
			{
				IPropertySet currentPropertySet;
				trainingRate = nnConfig.learningSettings.TrainingRate;

				nnContinueConditionFactory = nnConfig.learningSettings.continueConditionFactory;

				//configString = allLines.SkipWhile(line => line != "<LEARNING ALGORITHM>").Skip(1).First();  //reads the file and navigates to "LEARNING ALGORITHM" section
				//var parts = configString.Split(' ');
				switch (nnConfig.learningSettings.learningAlgorithm)
				{
					case L2Optimizer l2:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.L2(l2.lambda).Create(graph.CurrentPropertySet));
						break;
					case AdaGradOptimizer adaGradOptimizer:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.GradientDescent.AdaGrad);
						break;
					case AdamOptimizer adamOptimizer:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.GradientDescent.Adam);
						break;
					case MomentumOptimizer momentumOptimizer:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.GradientDescent.Momentum);
						break;
					case NesertovMomentum nesertov:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.GradientDescent.NesterovMomentum);
						break;
					case RMSPropOptimizer rmsPropOptimizer:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.GradientDescent.RmsProp);
						break;
					default:
						throw new ArgumentException("Unknown optimizer.");
				}

				if (nnConfig.learningSettings.learningAlgorithm is StochasticLearningAlgorithm)
				{
					var st = nnConfig.learningSettings.learningAlgorithm as StochasticLearningAlgorithm;
					batchSize = st.BatchSize;
				}

				switch (nnConfig.learningSettings.weightInitialization)
				{
					case Gaussian_WeightInitialization gaussian:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.WeightInitialisation.GaussianWithStdDev(gaussian.Stddev));
						break;
					case Identity_WeightInitialization identity:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.WeightInitialisation.Identity);
						break;
					case ConstantInitialization constantInitialization:
						currentPropertySet = graph.CurrentPropertySet.Use(
							constantInitialization.Weight == 1 ?
								graph.WeightInitialisation.Ones :
							constantInitialization.Weight == 0 ?
								graph.WeightInitialisation.Zeroes :
							throw new NotImplementedException()
						);
						break;
					case Xavier_WeightInitialization xavier:
						currentPropertySet = graph.CurrentPropertySet.Use(graph.WeightInitialisation.Xavier);
						break;
					default:
						throw new ArgumentException("Unknown weight initialization.");
				}
			}
		}

		#endregion

		#region Input transformation methods

		/// <summary>
		/// Transforms the data into a form suitable for specified type of network.
		/// </summary>
		/// <param name="data"></param>
		/// <param name="graphCreator"></param>
		/// <param name="samplesShapeWidth"></param>
		/// <returns></returns>
		public static IDataTable transformInputs2(IEnumerable<TrainingSample> data, bool isConvolutional, bool isRecurent, Func<int> samplesWidth, int samplesHeight, bool containsHugeData = true)
		{
			var fileName = Utils.IO.OpenFilesManager.GetInstance().GetNewFileNameToOpen();

			var dataTable = BrightWireProvider.CreateDataTableBuilder(new FileStream(fileName, FileMode.Create));
			if (isConvolutional)
				dataTable.AddColumn(ColumnType.Tensor, "Inputs");
			else
			{
				if (isRecurent)
				{
					dataTable.AddColumn(ColumnType.Matrix, "Inputs");	//recurent networks process sequences. Elements of such sequence are given in a form of a matrix, one element on each row.
				}
				else
					dataTable.AddColumn(ColumnType.Vector, "Inputs");
			}
				
			dataTable.AddColumn(ColumnType.Vector, "Targets", isTarget: true);

			foreach (var sample in data)
			{
				if (isConvolutional)
				{
					var (inputs, targets) = sample.Reshape(samplesHeight, samplesWidth());	//width and height are swaped here on purpose!! conv layers represent the data trasposed
					dataTable.Add(inputs, targets);
				}
				else
				{
					if (isRecurent)
					{
						dataTable.Add(FloatMatrix.Create(sample.inputs.ToFloats().Reshape(samplesWidth())), FloatVector.Create(sample.targets.ToFloats()));
					}
					else
					{
						float[] input = sample.inputs.ToFloats(),
						output = sample.targets.ToFloats();
						dataTable.Add(new FloatVector { Data = input }, new FloatVector { Data = output });
					}
				}
			}
			var built = dataTable.Build();
			//dataTable.cleanUp();
			return built;
		}

		[Obsolete]
		/// <summary>
		/// Transforms the data into a form suitable for specified type of network.
		/// </summary>
		/// <param name="data"></param>
		/// <param name="graphCreator"></param>
		/// <param name="samplesShapeWidth"></param>
		/// <returns></returns>
		public static IDataSource transformInputs(List<TrainingSample> data, ILinearAlgebraProvider provider, bool isConvolutional, Func<int> samplesWidth, int samplesHeight, bool containsHugeData = true)
		{
			var dataTable = BrightWireProvider.CreateDataTableBuilder();
			if (isConvolutional)
				dataTable.AddColumn(ColumnType.Tensor, "Inputs");
			else
				dataTable.AddColumn(ColumnType.Vector, "Inputs");
			dataTable.AddColumn(ColumnType.Vector, "Targets", isTarget: true);

			foreach (var sample in data)
			{
				if (isConvolutional)
				{
					var (inputs, targets) = sample.Reshape(samplesWidth(), samplesHeight);
					dataTable.Add(inputs, targets);
				}
				else
				{
					float[] input = sample.inputs.ToFloats(),
					output = sample.targets.ToFloats();
					dataTable.Add(new FloatVector { Data = input }, new FloatVector { Data = output });
				}
			}
			var built = dataTable.Build();
			return new GraphFactory(provider).CreateDataSource(built);
		}

		/// <summary>
		/// Transforms give datatable to vectors. First "inputColumnsCount" columns will be transformed to a single vector considered as input, 
		/// and the next "targetColumnsCount" columns will be transformed into a single vector considered as an output.
		/// The data should have precisesly "inputColumnsCount" + "targetColumnsCount" columns and an arbitrary number of rows. 
		/// </summary>
		/// <param name="inputColumnsCount"></param>
		/// <param name="targetColumnsCount"></param>
		/// <param name="data">List of data rows. Each row coresponds to a single sample.</param>
		/// <returns></returns>
		[Obsolete("Use method \"transformInputs\" instead")]
		public static IDataSource transformToVectors(int inputColumnsCount, int targetColumnsCount, List<float[]> data, GraphFactory graphCreator)
		{
			// feed forward neural networks expect a vector => vector mapping

			var dataTable = BrightWireProvider.CreateDataTableBuilder();

			dataTable.AddColumn(ColumnType.Vector, "Inputs");
			dataTable.AddColumn(ColumnType.Vector, "Targets", isTarget: true);

			foreach (var row in data)
			{
				float[] input = row.Take(inputColumnsCount).ToArray(),
					output = row.Skip(inputColumnsCount).Take(targetColumnsCount).ToArray();

				dataTable.Add(new FloatVector { Data = input }, new FloatVector { Data = output });
			}

			var built = dataTable.Build();
			return graphCreator.CreateDataSource(built);
		}

		/// <summary>
		/// Transforms the data into a form suitable for training a convolutional network.
		/// </summary>
		/// <param name="data"></param>
		/// <param name="graphCreator"></param>
		/// <param name="samplesShapeWidth"></param>
		/// <returns></returns>
		[Obsolete("Use method \"transformInputs\" instead")]
		public static IDataSource transformToTensors(List<TrainingSample> data, GraphFactory graphCreator, int samplesShapeWidth)
		{
			// convolutional neural networks expect a 3D tensor => vector mapping

			var dataTable = BrightWireProvider.CreateDataTableBuilder();
			dataTable.AddColumn(ColumnType.Tensor, "Inputs");
			dataTable.AddColumn(ColumnType.Vector, "Targets", isTarget: true);

			foreach (var sample in data)
			{
				var (inputs, targets) = sample.Reshape(samplesShapeWidth, samplesShapeWidth);
				dataTable.Add(inputs, targets);
			}

			var built = dataTable.Build();
			return graphCreator.CreateDataSource(built);
		}

		#endregion
	}

	/// <summary>
	/// Parameters of the network that the trainer object needs to know to properly run the inner Brightwire training procedure.
	/// </summary>
	[Serializable]
	public class NetworkParameters
	{
		public int[] inputShape;
		public bool isConvolutional;
		public bool isRecurent;
		public int targetsCount;

		public NetworkParameters(int[] inputShape, bool isConvolutional, bool isRecurent, int targetsCount)
		{
			this.inputShape = inputShape;
			this.isConvolutional = isConvolutional;
			this.isRecurent = isRecurent;
			this.targetsCount = targetsCount;
		}
	}

	/// <summary>
	/// Object used for serializing the network.
	/// </summary>
	[Serializable]
	public class NetworkSettings
	{
		public BrightWire.Models.ExecutionGraph executionGraph;
		public DataNormalizer normalizer;
		public NetworkParameters networkParameters;

		public NetworkSettings(ExecutionGraph executionGraph, DataNormalizer normalizer, NetworkParameters networkParameters)
		{
			this.executionGraph = executionGraph;
			this.normalizer = normalizer;
			this.networkParameters = networkParameters;
		}


		/*
		 * Models.ExecutionGraph executionGraph = model.Graph.
"inputShape", "isConvolutional", "isRecurent", "targetsCount"
		 */
	}

	/// <summary>
	/// Represents a trained neural network together with a data-normalization used. Can be evaluated or exported to an object independent on the Brightwire framework.
	/// </summary>
	public class Network
	{
		public IGraphEngine model { get; protected set; }
		int[] inputShape = null;
		int targetsCount = 0;
		bool isConvolutional = false;
		bool isRecurent = false;
		ILinearAlgebraProvider provider;

		public DataNormalizer normalizer;

		public static void copyTo(IGraphEngine from, IGraphEngine to, bool onlyAddToOriginal)
		{
			INode node1 = from.Start,
				node2 = to.Start;
			char[] separators = new char[] { ' ', '(', ')', ',' };

			while (node1.Output.Count > 0)
			{
				string type = node1.GetDescription().Split(separators).First();
				switch (type)
				{
					case "FF":
						var ffLayer1 = (node1 as IFeedForward);
						var ffLayer2 = (node2 as IFeedForward);
						ffLayer2.Weight.CopyFrom(ffLayer1.Weight, onlyAddToOriginal);          //sets new weights
						ffLayer2.Bias.CopyFromUniversal(ffLayer2.Bias);		//sets the new biases
						break;
					case "Convolutional":
						var convLayer1 = (node1 as Convolutional);
						var convLayer2 = (node2 as Convolutional);
						convLayer2._filter.CopyFrom(convLayer1._filter, onlyAddToOriginal);
						convLayer2._bias.CopyFromUniversal(convLayer1._bias);
						break;
					default:
						//nothing here
						break;
				}
				node1 = node1.Output.First().SendTo;
				node2 = node2.Output.First().SendTo;
			} 
		}

		static List<string> itemsKeys = new List<string>()
		{
			"inputShape", "isConvolutional", "isRecurent", "targetsCount"
		};

		public static Network Import(NetworkSettings networkSettings)
		{
			Network n = new Network();
			var graph = new GraphFactory(BrightWireProvider.CreateLinearAlgebra(false));
			ExecutionGraph executionGraphReloaded = null;


			executionGraphReloaded = networkSettings.executionGraph;
			n.model = graph.CreateEngine(executionGraphReloaded);

			n.normalizer = /*DataNormalizer.LoadFromBytes(*/networkSettings.normalizer/*)*/;
			//if (lodedData.Item1.Count != 0)
			if (networkSettings.networkParameters != null)
			{
				n.inputShape = networkSettings.networkParameters.inputShape;
				n.isConvolutional = networkSettings.networkParameters.isConvolutional;
				n.isRecurent = networkSettings.networkParameters.isRecurent;
				n.targetsCount = networkSettings.networkParameters.targetsCount;
			}
			return n;
		}

		public NetworkSettings Export()
		{
			Dictionary<string, string> keyValsMetadata = new Dictionary<string, string>();
			NetworkParameters networkParameters = null;
			if (inputShape != null && isConvolutional || isRecurent)
			{
				networkParameters = new NetworkParameters(
					inputShape,
					isConvolutional,
					isRecurent,
					targetsCount
				);
			}
			return new NetworkSettings(
				model.Graph,
				normalizer,
				networkParameters
			);
		}

		public static Network load(string filePath)
		{
			Network n = new Network();
			var graph = new GraphFactory(BrightWireProvider.CreateLinearAlgebra(false));
			ExecutionGraph executionGraphReloaded = null;

			using (var file = File.OpenRead(filePath))
			{
				var deserializedData = Serializer.Deserialize<ExecutionGraph>(file);
				executionGraphReloaded = deserializedData;
				
			}
			n.model = graph.CreateEngine(executionGraphReloaded);

			var lodedData = BinarySerialization.Deserialize<(Dictionary<string, string>, byte[])>(filePath + FileNames.MetaExtension);

			n.normalizer = DataNormalizer.LoadFromBytes(lodedData.Item2);
			if (lodedData.Item1.Count != 0)
			{
				n.inputShape = lodedData.Item1["inputShape"].Split(',').Select(d => int.Parse(d)).ToArray();
				n.isConvolutional = bool.Parse(lodedData.Item1["isConvolutional"]);
				n.isRecurent = bool.Parse(lodedData.Item1["isRecurent"]);
				n.targetsCount = int.Parse(lodedData.Item1["targetsCount"]);
			}
			return n;
		}

		public float[] getInnerActivations(int layerIndex, double[] inputs, bool useNormalization = true)
		{
			this.evaluate(inputs, useNormalization);
			var nodes = getNodes(this.model);
			int i = 0;
			foreach (var item in nodes)
			{
				if (item is FeedForward)
				{
					if (i != layerIndex)
					{
						i++;
						continue;
					}
					FeedForward f = (item as FeedForward);
					return f.GetLastOutput();
				}
			}
			throw new ArgumentException();
		}

		public List<double[]> evaluateMany(List<double[]> inputs, bool useNormalization = true)
		{
			if (useNormalization && normalizer != null)
			{
				inputs = inputs.Select(q => normalizer.Transform(MathNet.Numerics.LinearAlgebra.CreateMatrix.DenseOfRows(q.Select(f => (double)f).ToArray().Yield()), isInputData: true).EnumerateRows().Single().ToArray()).ToList();
			}

			if (inputShape != null && (isConvolutional || isRecurent))
			{
				List<TrainingSample> samples = inputs.Select(q => new TrainingSample(q, new double[targetsCount])).ToList();
				var dataSource = new GraphFactory(provider).CreateDataSource(NNTrainer.transformInputs2(samples, isConvolutional, isRecurent, () => inputShape[0], inputShape[1]));
				var result1 = model.Execute(dataSource, batchSize: 1);
				if (useNormalization && normalizer != null)
				{
					return result1.Select(q => normalizer.ReverseTransform(q.Output.First().Data.ToDoubles(), false)).ToList();
				}
				return result1.Select(q => q.Output.First().Data.ToDoubles()).ToList();
			}
			var results = model.ExecuteSequential(inputs.Select(q => q.ToFloats()).ToList());
			if (useNormalization && normalizer != null)
			{
				return results.Select(q => normalizer.ReverseTransform(q.Output.First().Data.ToDoubles(), false)).ToList();
			}
			return results.Select(q => q.Output.First().Data.ToDoubles()).ToList();
		}

		public double[] evaluate(double[] inputs, bool useNormalization = true)
		{
			if (useNormalization && normalizer != null)
			{
				inputs = normalizer.Transform(MathNet.Numerics.LinearAlgebra.CreateMatrix.DenseOfRows(inputs.Select(f => (double)f).ToArray().Yield()), isInputData: true).EnumerateRows().Single().ToArray();
			}

			if (inputShape != null && (isConvolutional || isRecurent))
			{
				TrainingSample s = new TrainingSample(inputs, new double[targetsCount]);
				var dataSource = new GraphFactory(provider).CreateDataSource(NNTrainer.transformInputs2(new List<TrainingSample>() { s }, isConvolutional, isRecurent, () => inputShape[0], inputShape[1]));
				var result1 = model.Execute(dataSource, batchSize: 1);
				if (useNormalization && normalizer != null)
				{
					return normalizer.ReverseTransform(result1.Single().Output.First().Data.ToDoubles(), false);
				}
				return result1.Single().Output.First().Data.ToDoubles();
			}
			var result = model.Execute(inputs.ToFloats());
			if (useNormalization && normalizer != null)
			{
				return normalizer.ReverseTransform(result.Output.First().Data.ToDoubles(), false);
			}
			return result.Output.First().Data.ToDoubles();
		}

		public List<float[]> evaluateMany(List<TrainingSample> s, bool useNormalization = true)
		{
			List<float[]> inputs = s.Select(q => q.inputs.ToFloats()).ToList();
			if (useNormalization && normalizer != null)
			{
				inputs = inputs.Select(i => normalizer.Transform(MathNet.Numerics.LinearAlgebra.CreateMatrix.DenseOfRows(i.ToDoubles().Yield()), isInputData: true).EnumerateRows().Single().Select(d => (float)d).ToArray()).ToList();
			}

			if (inputShape != null && (isConvolutional || isRecurent))
			{
				var dataSource = new GraphFactory(provider).CreateDataSource(NNTrainer.transformInputs2(
						inputs.Select(q => new TrainingSample(q.ToDoubles(), new double[this.targetsCount])).ToList(),
						isConvolutional, isRecurent, () => inputShape[0], inputShape[1]));

				var result1 = model.Execute(dataSource, batchSize: 1);
				if (useNormalization && normalizer != null)
				{
					return result1.Select(q => normalizer.ReverseTransform(q.Output.First().Data.ToDoubles(), false).ToFloats()).ToList();
				}
				return result1.Select(q => q.Output.First().Data).ToList();
			}
			var result = model.ExecuteSequential(inputs);
			if (useNormalization && normalizer != null)
			{
				return result.Select(q => normalizer.ReverseTransform(q.Output.First().Data.ToDoubles(), false).ToFloats()).ToList();
			}
			return result.Select(q => q.Output.First().Data).ToList();
		}

		public float[] evaluate(TrainingSample s, bool useNormalization = true)
		{
			float[] inputs = s.inputs.ToFloats();
			if (useNormalization && normalizer != null)
			{
				inputs = normalizer.Transform(MathNet.Numerics.LinearAlgebra.CreateMatrix.DenseOfRows(inputs.Select(f => (double)f).ToArray().Yield()), isInputData: true).EnumerateRows().Single().Select(d => (float)d).ToArray();
			}

			if (inputShape != null && (isConvolutional || isRecurent))
			{
				var dataSource = new GraphFactory(provider).CreateDataSource(NNTrainer.transformInputs2(
					new List<TrainingSample>() {
						new TrainingSample(inputs.ToDoubles(), new double[this.targetsCount])
					}, isConvolutional, isRecurent, () => inputShape[0], inputShape[1]));

				var result1 = model.Execute(dataSource, batchSize: 1);
				if (useNormalization && normalizer != null)
				{
					return normalizer.ReverseTransform(result1.Last().Output.First().Data.ToDoubles(), false).ToFloats();
				}
				return result1.Last().Output.First().Data;
			}
			var result = model.Execute(inputs);
			if (useNormalization && normalizer != null)
			{
				return normalizer.ReverseTransform(result.Output.First().Data.ToDoubles(), false).ToFloats();
			}
			return result.Output.First().Data;
		}

		public Network(IGraphEngine model, int[] inputShape = null, int targetsCount = 0, bool isConvolutional = false, bool isRecurent = false, DataNormalizer normalizer = null)
		{
			this.provider = BrightWireProvider.CreateLinearAlgebra(false);
			var graph = new GraphFactory(provider);
			this.model = graph.CreateEngine(model.Graph);
			this.inputShape = inputShape;
			this.targetsCount = targetsCount;
			this.isConvolutional = isConvolutional;
			this.isRecurent = isRecurent;
			this.normalizer = normalizer != null ? normalizer : DataNormalizer.CreateIdentityNormalizer(inputShape.Product(), targetsCount);
		}

		public void printTestResults(TrainingSamplesGenerator gen, int samplesCount, Random r)
		{
			var samples = gen.GenerateSamples(samplesCount, r);
			foreach (var item in samples)
			{
				var res = this.evaluate(item);
				Console.WriteLine($"target: {string.Join(",", item.targets)}, output: {string.Join(",", res)}");
			}
		}

		private Network()
		{
			this.provider = BrightWireProvider.CreateLinearAlgebra();

		}

		public void save(string filePath)
		{
			using (var fs = File.Create(filePath))
			{
				Serializer.Serialize(fs, model.Graph);
			}

			if (File.Exists(filePath + FileNames.MetaExtension))
				File.Delete(filePath + FileNames.MetaExtension);

			Dictionary<string, string> keyValsMetadata = new Dictionary<string, string>();

			if (inputShape != null && isConvolutional || isRecurent)
			{
				keyValsMetadata = new Dictionary<string, string>()
				{
					{ itemsKeys[0], string.Join(",", inputShape) },
					{ itemsKeys[1], isConvolutional.ToString() },
					{ itemsKeys[2], isRecurent.ToString() },
					{ itemsKeys[3], targetsCount.ToString() },
				};
			}
			BinarySerialization.Serialize((keyValsMetadata, normalizer.ToByteArray()), filePath + FileNames.MetaExtension);
		}

		public void saveAsParams(string filePath)
		{
			var parms = ExportParams();
			BinarySerialization.Serialize(parms, filePath);
		}

		/// <summary>
		/// This only works for FF networks with ReLU activations and identity as the last activation function. Does not work for networks containing convolutional layers.
		/// </summary>
		/// <returns></returns>
		public (List<(float[,] weights, float[] biases)> result, byte[])
			ExportParams()
		{
			if (this.isConvolutional || this.isRecurent)
				throw new NotImplementedException();
			var nodes = getNodes(this.model);
			List<(float[,] weights, float[] biases)> result = new List<(float[,] weights, float[] biases)>();

			foreach (var item in nodes)
			{
				if (item is FeedForward)
				{
					FeedForward f = (item as FeedForward);
					var bias = f.Bias.Data.Data;
					var weightsIndexable = f.Weight.AsIndexable();
					float[,] weights = new float[weightsIndexable.RowCount, weightsIndexable.ColumnCount];
					for (int i = 0; i < weights.GetLength(0); i++)
					{
						for (int j = 0; j < weights.GetLength(1); j++)
						{
							weights[i, j] = weightsIndexable[i, j];
						}
					}
					result.Add((weights, bias));
				}
			}
			return (result, normalizer.ToByteArray());
		}

		/// <summary>
		/// Takes net params previously exported by ExportParams() and an input and produces output of the net without using brightwire.
		/// </summary>
		/// <param name="net"></param>
		/// <param name="input"></param>
		/// <returns></returns>
		public static float[] executeByParams(List<(float[,] weights, float[] biases)> net, float[] input)
		{
			float[] previous = input;
			float[] next = null;
			for (int i = 0; i < net.Count-1; i++)
			{
				var layer = net[i];
				next = multiply(previous, layer.weights);
				next = addVectorAndReLU(next, layer.biases);
				previous = next;
			}
			next = multiply(next, net[net.Count - 1].weights);
			return addVector(next, net[net.Count - 1].biases);
		}

		protected static float[] multiply(float[] leftVector, float[,] rightMatrix)
		{
			if (leftVector.Length != rightMatrix.GetLength(0))
				throw new ArgumentException();
			float[] result = new float[rightMatrix.GetLength(1)];
			for (int i = 0; i < rightMatrix.GetLength(1); i++)
			{
				for (int j = 0; j < rightMatrix.GetLength(0); j++)
				{
					result[i] += leftVector[j] * rightMatrix[j, i];
				}
			}
			return result;
		}

		protected static float[] addVector(float[] vector1, float[] vector2)
		{
			if (vector1.Length != vector2.Length)
				throw new ArgumentException();
			float[] result = new float[vector1.Length];
			for (int i = 0; i < vector1.Length; i++)
			{
				result[i] = vector1[i] + vector2[i];
			}
			return result;
		}

		/// <summary>
		/// Adds the given two vector and applies ReLU on the result. Doesn't modify the inputs.
		/// </summary>
		/// <param name="vector1"></param>
		/// <param name="vector2"></param>
		/// <returns></returns>
		protected static float[] addVectorAndReLU(float[] vector1, float[] vector2)
		{
			if (vector1.Length != vector2.Length)
				throw new ArgumentException();
			float[] result = new float[vector1.Length];
			System.Threading.Tasks.Parallel.For(0, vector1.Length, i =>
			//for (int i = 0; i < vector1.Length; i++)
			{
				var res = vector1[i] + vector2[i];
				result[i] = res > 0 ? res : 0;
			});
			return result;
		}

		protected static List<INode> getNodes(IGraphEngine model)
		{
			List<INode> result = new List<INode>();
			var t = model.Start;
			do
			{
				result.Add(t);
				if (t.Output.Count == 0)
					break;
				t = t.Output.First().SendTo;
			} while (true);
			return result;
		}
	}
}
