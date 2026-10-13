using BrightWire.ExecutionGraph;
using BrightWire.ExecutionGraph.Engine.Helper;
using BrightWire.ExecutionGraph.Helper;
using BrightWire.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using BrightWire.Source.Helper;

namespace BrightWire
{
    public static partial class ExtensionMethods
    {
        /// <summary>
        /// Trains a graph for a fixed number of iterations
        /// </summary>
        /// <param name="engine">The graph training engine</param>
        /// <param name="numIterations">The number of iterations to train for</param>
        /// <param name="testData">The test data source to use</param>
        /// <param name="errorMetric">The error metric to evaluate the test data against</param>
        /// <param name="onImprovement">Optional callback for when the test data score has improved against the error metric</param>
        /// <param name="testCadence">Determines how many epochs elapse before the test data is evaluated</param>
        public static void Train(this IGraphTrainingEngine engine, int numIterations, IDataSource testData, IErrorMetric errorMetric, Action<GraphModel> onImprovement = null, int testCadence = 1)
        {
            var executionContext = new ExecutionContext(engine.LinearAlgebraProvider);
            engine.Test(testData, errorMetric, out float currentTestError, 128, percentage => Console.Write("\rTesting... ({0:P})    ", percentage));
            int count = 0;
            for (var i = 0; i < numIterations; i++) {
                engine.Train(executionContext, percentage => Console.Write("\rTraining... ({0:P})    ", percentage));
                if (++count == testCadence) {
                    if (engine.Test(testData, errorMetric, out float currentTestError2, 128, percentage => Console.Write("\rTesting... ({0:P})    ", percentage)) && onImprovement != null) {
                        var bestModel = new GraphModel {
                            Graph = engine.Graph
                        };
                        if (engine.DataSource is IAdaptiveDataSource adaptiveDataSource)
                            bestModel.DataSource = adaptiveDataSource.GetModel();
                        onImprovement(bestModel);
                    }
                    count = 0;
                }
            }
        }

		/// <summary>
		/// Trains a graph for a fixed number of iterations. Has less verbose outputs, shows estimated time to finish.
		/// </summary>
		/// <param name="engine">The graph training engine</param>
		/// <param name="numIterations">The number of iterations to train for</param>
		/// <param name="testData">The test data source to use</param>
		/// <param name="errorMetric">The error metric to evaluate the test data against</param>
		/// <param name="onImprovement">Optional callback for when the test data score has improved against the error metric</param>
		/// <param name="testCadence">Determines how many epochs elapse before the test data is evaluated</param>
		public static void Train2(this IGraphTrainingEngine engine, int numIterations, IDataSource testData, IErrorMetric errorMetric, Action<GraphModel> onImprovement = null, int testCadence = 1)
		{
			var executionContext = new ExecutionContext(engine.LinearAlgebraProvider);
			float currentTestError = 0f;
			engine.Test(testData, errorMetric, out currentTestError, 128, PrintProgress);
			int count = 0;
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			for (var i = 0; i < numIterations; i++)
			{
				engine.Train(executionContext, PrintProgress);
				if (++count == testCadence)
				{
					if (engine.Test(testData, errorMetric, out currentTestError, 128, PrintProgress) && onImprovement != null)
					{
						var bestModel = new GraphModel
						{
							Graph = engine.Graph
						};
						if (engine.DataSource is IAdaptiveDataSource adaptiveDataSource)
							bestModel.DataSource = adaptiveDataSource.GetModel();
						onImprovement(bestModel);
					}
					count = 0;
				}
				if (i % 100 == 0)
					Console.WriteLine("Estimated time to finish: " + ((((double)numIterations - i) / i) * watch.ElapsedMilliseconds / 60000).ToString("0.00") + " min,\tspeed: " +
						(i / (watch.ElapsedMilliseconds * 1000d)).ToString("0.00") + " epochs per sec");
			}
		}

		/// <summary>
		/// Main method for training the network.
		/// </summary>
		/// <param name="engine">The graph training engine</param>
		/// <param name="batchSize">Batch size to use when testing</param>
		/// <param name="nnContinueConditionFactory">Stopping criterion</param>
		/// <param name="testData">The test data source to use</param>
		/// <param name="errorMetric">The error metric to evaluate the test data against</param>
		/// <param name="onImprovement">Optional callback for when the test data score has improved against the error metric</param>
		/// <param name="testCadence">Determines how many epochs elapse before the test data is evaluated</param>
		public static void Train3(
			this IGraphTrainingEngine engine,
			Utils.NNContinueConditionFactory nnContinueConditionFactory,
			IDataSource testData,
			IErrorMetric errorMetric,
			int batchSize = 128,
			Action<IGraphEngine, GraphModel, double, double> onImprovement = null,
			Action<IGraphEngine, GraphModel> onEpochStart = null,
			int testCadence = 1,
			string trainingProgressLogFile = null
		)
		{
			var nnContinueCondition = nnContinueConditionFactory.GetNewCondition();

			var executionContext = new ExecutionContext(engine.LinearAlgebraProvider);
			float currentTestError = float.MaxValue;
			engine.Test(testData, errorMetric, out currentTestError, batchSize, PrintProgress);
			int count = 0;
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			int iter = 0;

			double previousTrainingError = double.MaxValue, currentTrainingError = double.MaxValue;

			onEpochStart?.Invoke(engine, new GraphModel { Graph = engine.Graph });

			double bestTrainErr = double.MaxValue;
			double bestTestErr = double.MaxValue;
			while (nnContinueCondition.Continue())
			{
				iter++;
				onEpochStart?.Invoke(engine, new GraphModel { Graph = engine.Graph });
				nnContinueCondition.NextIteration();
				previousTrainingError = currentTrainingError;
				currentTrainingError = engine.Train(executionContext, PrintProgress);

				if (++count == testCadence)
				{
					bool testErrorDecreased = engine.Test(testData, errorMetric, out currentTestError, batchSize, PrintProgress);
					//testErrorDecreased = engine.Test(testData, errorMetric, out currentTestError, batchSize, PrintProgress);

					nnContinueCondition.AddTestErrorValue(currentTestError);
					if (testErrorDecreased)
					{
						nnContinueCondition.ErrorImproved();
						Console.WriteLine("--- Test error improved.");
						if (onImprovement != null)
						{
							var bestModel = new GraphModel
							{
								Graph = engine.Graph
							};
							bestTestErr = Math.Min(bestTestErr, currentTestError);
							bestTrainErr = currentTrainingError;
							if (engine.DataSource is IAdaptiveDataSource adaptiveDataSource)
								bestModel.DataSource = adaptiveDataSource.GetModel();
							onImprovement(engine, bestModel, bestTrainErr, bestTestErr);
						}
					}
					//updateLearningRate(engine);
					engine.getLog().addRecord(iter, currentTrainingError, currentTestError, engine.LearningContext.LearningRate);
					count = 0;
				}
				if (iter % 100 == 0)
				{
					//Console.WriteLine(
					//	/*"Estimated time to finish: " + ((((double)iterationsToPerform - iter) / iter) * watch.ElapsedMilliseconds / 60000).ToString("0.00") +*/ " min,\tspeed: " +
					//	(iter / (watch.ElapsedMilliseconds / 1000d)).ToString("0.00") + " epochs per sec");

					if (trainingProgressLogFile != null)
						engine.getLog().writeToFile(trainingProgressLogFile);
				}
			}
		}

		/// <summary>
		/// Updates the learning rate according to progress of the optimization. Doesn't have to be called after every epoch, it is sufficient to call it after several epochs (like 10 or 100).
		/// </summary>
		/// <param name="engine"></param>
		public static void updateLearningRate(IGraphTrainingEngine engine)
		{
			float maximalIncreaseInOneStep = 0.05f;

			if (!engine.getLog().progressByEpoch.Any()) //there are not enought data to adjust learning rate
				return;

			float currentLearningRate = engine.LearningContext.LearningRate,
				newLearningRate = currentLearningRate;

			var last5Entries = engine.getLog().getRecentEntries(5);
			var currentTrainingError = last5Entries.Last().trainingError;
			var currentTestError = last5Entries.Last().testError;
			last5Entries = last5Entries.Take(4).ToList();   //strips the last entry
			var trainingErrMovingAverage = last5Entries.Select(e => e.trainingError).Average();
			var testErrMovingAverage = last5Entries.Select(e => e.testError).Average();
			var learningRateMovingAverage = last5Entries.Select(e => e.learningRate).Average();

			var trainingErrChangeRatio = Convert.ToSingle(trainingErrMovingAverage / currentTrainingError);
			if (trainingErrChangeRatio > 1.5f) trainingErrChangeRatio = 1.5f;
			if (trainingErrChangeRatio < 0.5f) trainingErrChangeRatio = 0.5f;

			var trainingErrChangeDiff = Convert.ToSingle(trainingErrMovingAverage - currentTrainingError);

			bool trainingErrIncreased = trainingErrMovingAverage < currentTrainingError,
				testErrIncreased = testErrMovingAverage < currentTestError;

			if (testErrIncreased && trainingErrIncreased)
				newLearningRate = currentLearningRate / (2f / trainingErrChangeRatio);
			else if (!trainingErrIncreased)
				newLearningRate = currentLearningRate + trainingErrChangeRatio / 100;

			if (newLearningRate != currentLearningRate)
			{
				newLearningRate = (learningRateMovingAverage * 4 + newLearningRate) / 5;
				if (newLearningRate - currentLearningRate > maximalIncreaseInOneStep)
					newLearningRate = currentLearningRate + maximalIncreaseInOneStep;
				Console.ForegroundColor = ConsoleColor.Green;
				Console.WriteLine("\tLearning rate changed to " + newLearningRate);
				Console.ResetColor();
				engine.LearningContext.LearningRate = newLearningRate;
			}
		}

		/// <summary>
		/// Prints progress of training
		/// </summary>
		/// <param name="percentage"></param>
		private static void PrintProgress(float percentage)
		{
			//nothing here
			//Console.Write("\rTraining... ({0:P})    ", percentage)
		}

		/// <summary>
		/// Classifies each row of the data table
		/// </summary>
		/// <param name="classifier"></param>
		/// <param name="dataTable"></param>
		/// <returns>A list of rows with their corresponding classifications</returns>
		public static IReadOnlyList<(IRow Row, string Classification)> Classifiy(this IRowClassifier classifier, IDataTable dataTable)
        {
            return dataTable.Classify(classifier, percentage => Console.Write("\r({0:P}) ", percentage));
        }

        /// <summary>
        /// Serialises the node and any other connected nodes to an execution graph
        /// </summary>
        /// <param name="input"></param>
        /// <param name="name">Name of the graph (optional)</param>
        /// <returns></returns>
        public static Models.ExecutionGraph GetGraph(this INode input, string name = null)
        {
            var connectedTo = new List<Models.ExecutionGraph.Node>();
            var wireList = new HashSet<Models.ExecutionGraph.Wire>();
            var existing = new HashSet<INode>();
            var data = input.SerialiseTo(existing, connectedTo, wireList);

            return new Models.ExecutionGraph {
                Name = name,
                InputNode = data,
                OtherNodes = connectedTo.ToArray(),
                Wires = wireList.ToArray()
            };
        }

        /// <summary>
        /// Creates a node and any other connected nodes from a serialised execution graph
        /// </summary>
        /// <param name="factory"></param>
        /// <param name="graph">Serialised graph</param>
        public static INode CreateFrom(this GraphFactory factory, Models.ExecutionGraph graph)
        {
            // create the input node
            var nodeTable = new Dictionary<string, INode>();
            var ret = factory.Create(graph.InputNode);
            nodeTable.Add(ret.Id, ret);

            // create the other nodes
            foreach (var node in graph.OtherNodes) {
                var n = factory.Create(node);
                if (!nodeTable.ContainsKey(n.Id))
                    nodeTable.Add(n.Id, n);
            }

            // let each node know it has been deserialised and access to the entire graph
            foreach(var item in nodeTable)
                item.Value.OnDeserialise(nodeTable);

            // create the wires between nodes
            foreach (var wire in graph.Wires) {
                var from = nodeTable[wire.FromId];
                var to = nodeTable[wire.ToId];
                from.Output.Add(new WireToNode(to, wire.InputChannel));
            }
            return ret;
        }

        internal static void Write(this BinaryWriter writer, IGradientDescentOptimisation optimisation)
        {
            writer.Write(optimisation.GetType().AssemblyQualifiedName);
            optimisation.WriteTo(writer);
        }

        internal static IGradientDescentOptimisation CreateGradientDescentOptimisation(this GraphFactory factory, BinaryReader reader)
        {
            var updaterType = TypeLoader.LoadType(reader.ReadString());
            var ret = (IGradientDescentOptimisation)FormatterServices.GetUninitializedObject(updaterType);
            ret.ReadFrom(factory, reader);
            return ret;
        }

		/// <summary>
		/// Aligns the output of sequential graph execution into an ordered list of results
		/// </summary>
		/// <param name="results">Output from sequential graph execution</param>
	    public static IReadOnlyList<FloatVector[]> OrderSequentialOutput(this IReadOnlyList<ExecutionResult> results)
	    {
		    var ret = new Dictionary<(int RowIndex, int SequenceIndex), FloatVector>();
		    foreach (var result in results) {
			    var sequenceIndex = result.MiniBatchSequence.SequenceIndex;
			    var rows = result.MiniBatchSequence.MiniBatch.Rows;
			    for (var i = 0; i < result.Output.Count; i++) {
				    var rowIndex = rows[i];
				    ret.Add((rowIndex, sequenceIndex), result.Output[i]);
			    }
		    }
		    return ret.GroupBy(d => d.Key.RowIndex)
				.Select(g => (g.Key, g.OrderBy(d => d.Key.SequenceIndex).Select(d => d.Value).ToArray()))
				.OrderBy(d => d.Item1)
				.Select(d => d.Item2)
				.ToList()
			;
	    }
	}
}
