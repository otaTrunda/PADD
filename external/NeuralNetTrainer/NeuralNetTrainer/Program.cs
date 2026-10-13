using System;
using System.Collections.Generic;
using System.Linq;
using ManyConsole;
using GraphUtils;
using Utils;
using Utils.ExtensionMethods;
using Utils.MachineLearning;

namespace NeuralNetTrainer
{
	class Program
	{
		public static int Main(string[] args)
		{
			//Utils.DataTransformations.ColumnFilterFactoryLinRes2.ColumnFilterTest();
			var commands = GetCommands();
			return ConsoleCommandDispatcher.DispatchCommand(commands, args, Console.Out);
		}

		public static IEnumerable<ConsoleCommand> GetCommands()
		{
			return ConsoleCommandDispatcher.FindCommandsInSameAssemblyAs(typeof(Program));
		}

		private static void splitTest()
		{
			var rand = new Random();
			for (int i = 0; i < 100; i++)
			{
				var (train,test) = TrainingSample.SplitData(
					new List<TrainingSample>(
						Enumerable.Range(0, 10).Select(j => new TrainingSample(new double[] { j }, null))
					),
					rand,
					0.73
				);
				//Console.WriteLine(string.Join(" ", train.Select(sample => sample.inputs[0])));
				Console.WriteLine(string.Join(" ", test.Select(sample => sample.inputs[0])));
				//Console.WriteLine();
			}
		}

		private static void permutationsPerformanceTests()
		{
			if (((Func<bool>)(() => false))())
			{
				// Test if it works
				var perms1 = Combinatorics.GetAllPermutations3<int>(Enumerable.Range(0, 4).ToArray()).Take(1000000);
				foreach (var perm in perms1)
				{
					Console.WriteLine(string.Join(" ", perm));
				}
			}
			var permutationAlgorithms = new Func<IList<int>, IEnumerable<List<int>>>[]
				{
					Combinatorics.GetAllPermutations<int>,
					Combinatorics.GetAllPermutations2<int>,
					Combinatorics.GetAllPermutations3<int>
				};
			TimeSpan[] totalTimes = permutationAlgorithms.Select(_ => new TimeSpan()).ToArray();

			for (int i = 0; true; i = i * 11 / 10 + 1)
			{
				Console.Write(i.ToString().PadLeft(3));
				for (int j = 0; j < permutationAlgorithms.Length; j++)
				{
					var time = TimeMeasurement.Measure(() =>
					{
						var perms = permutationAlgorithms[j](Enumerable.Range(0, i).ToArray()).Take(1000000);
						foreach (var perm in perms)
						{
						}
					});
					Console.Write(time.ToString().PadLeft(20));
					totalTimes[j] += time;
				}
				Console.WriteLine();
				Console.Write("".PadLeft(3));
				foreach (var totalTime in totalTimes)
					Console.Write(totalTime.ToString().PadLeft(20));
				Console.WriteLine();
			}
		}
	}

	//train -f XOMA_GeneratedFeatures.tsv -t 4 -e 500
	//evaluate -f trainedNet.bin -i 1 2 3 4 5 6 7 8 9 10
	//evalFile -f.\trainedNet.bin -i "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\LanguageProcessing\MachineLearningModels\bin\tempFile.txt" -c 2
	//evalFile -f "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\LanguageProcessing\MachineLearningModels\bin\Debug\trainedNet.bin" -i "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\LanguageProcessing\MachineLearningModels\bin\tempFile.txt" -c 2
	//train -f "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\LanguageProcessing\MachineLearningModels\bin\BrightWireTrainingFile.tsv" -t 1 -e 500
	//train -f "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\LanguageProcessing\MachineLearningModels\bin\merged_TrainingFile.tsv" -t 4 -e 500

	//train -f "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\LanguageProcessing\MarketSimulation\bin\BrightWireTrainingFile.tsv" -t 8 -e 500

	//train -f "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\GIT_REPOS\LanguageProcessing\PriceChangePrediction\workingDir\BrightWireTrainingFile.tsv" -t 128 -i 151 -r "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\GIT_REPOS\LanguageProcessing\PriceChangePrediction\workingDir\trainedNet.bin" -c C:\Users\Trunda_Otakar\AppData\Local\Temp\eu3svcse.0zl.config.txt
	//train -f "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\GIT_REPOS\LanguageProcessing\PriceChangePrediction\workingDir\BrightWireTrainingFile.tsv" -t 128 -i 151 -r "C:\Users\Trunda_Otakar\Documents\Visual Studio 2017\Projects\GIT_REPOS\LanguageProcessing\PriceChangePrediction\workingDir\trainedNet.bin" -c C:\Users\Trunda_Otakar\AppData\Local\Temp\tyxbkhin.cay.config.txt

	public class TrainNetworkCommand : ConsoleCommand
	{
		private const int successExitCode = 0;
		private const int failureExitCode = 2;

		public string inputFileLocation;
		public string configFileLocation;
		public string resultFileLocation = System.IO.Path.Combine(".", "trainedNet.bin");
		public int targetsCount = 1;
		public int[] inputDimensions;

		public TrainNetworkCommand()
		{
			IsCommand("train", "Trains a new network.");
			HasLongDescription("Trains neural network from given samples file.");

			HasRequiredOption("f|file=", "The full path of samples file. File should be delimited by \'\\t\' and contain one sample per line.", p => inputFileLocation = p);

			HasOption("c|config=", "The full path of config file.", p => configFileLocation = p);

			HasOption<int>("t|targetsCount=", "The number of target columns in the file. The last \"t\" columns will be considered targets, all the previous columns will be considered input features. Default value is 1",
				p => targetsCount = p);
			HasOption<string>("i|inputDimensions=", "Number of inputs if the input is one dimensional vector. If the input is multidimensional then this should be comma separated list of numbers.", 
				p => inputDimensions = p.Split(',').Select(int.Parse).ToArray());
			HasOption("r|result=", "The full path to file where trained network will be saved. Default value is \"\\.\\trainedNet.bin\"", p => resultFileLocation = p);
		}

		public override int Run(string[] remainingArguments)
		{
			NNTrainer t = new NNTrainer();
			string line = System.IO.File.ReadLines(inputFileLocation).First();
			var splited = line.Split(new string[] { "\t" }, StringSplitOptions.RemoveEmptyEntries);
			int columnsCount = splited.Length;
			int inputsCount = inputDimensions.Product();
			
			Network n = t.trainNNFromFile(inputFileLocation, inputDimensions, targetsCount, configFileLocation);
			Console.WriteLine("saving the network.");
			n.save(resultFileLocation);
			Console.WriteLine("network saved");
			return successExitCode;
		}
	}

	public class EvaluateNetworkCommand : ConsoleCommand
	{
		private const int successExitCode = 0;
		private const int failureExitCode = 2;

		public string networkFileLoc;
		public List<double> inputs = new List<double>();

		public EvaluateNetworkCommand()
		{
			IsCommand("evaluate", "Evaluates the network.");
			HasLongDescription("Evaluates previously trained network on given inputs.");

			HasRequiredOption("f|file=", "The full path to file where the network was stored", p => networkFileLoc = p);
			HasRequiredOption("i|inputs", "Inputs to the network", p => { });
			HasAdditionalArguments(null, "Inputs to the network");
		}

		public override int Run(string[] remainingArguments)
		{
			if (remainingArguments.Length > 0)
				inputs.AddRange(remainingArguments.Select(t => double.Parse(t)));
				
			Network n = Network.load(networkFileLoc);
			var result = n.evaluate(inputs.ToArray());
			foreach (var item in result)
				Console.Write(item + " ");
			Console.WriteLine();

			return successExitCode;
		}
	}

	public class EvaluateNetworkOnFile : ConsoleCommand
	{
		private const int successExitCode = 0;
		private const int failureExitCode = 2;

		public string networkFileLoc;
		public string evalFileLoc;
		public int featuresCount;
		public List<float> inputs = new List<float>();

		public EvaluateNetworkOnFile()
		{
			IsCommand("evalFile", "Evaluates the network on given file.");
			HasLongDescription("Evaluates previously trained network on given file containing inputs.");

			HasRequiredOption("f|file=", "The full path to file where the network was stored", p => networkFileLoc = p);
			HasRequiredOption("i|inputFile=", "The full path to file where the inputs are", p => evalFileLoc = p);
			HasRequiredOption<int>("c|featuresCount=", "The number of columns that are input features", p => featuresCount = p);
		}

		public override int Run(string[] remainingArguments)
		{
			Network n = Network.load(networkFileLoc);

			foreach (var line in System.IO.File.ReadAllLines(evalFileLoc).ToList())
			{
				var inputs = line.Split('\t').Take(featuresCount).Select(s=> double.Parse(s)).ToArray();
				var result = n.evaluate(inputs);

				Console.WriteLine(string.Join(" ", result));
			}
			return successExitCode;
		}
	}

}
