using MathNet.Numerics.LinearAlgebra;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;
using Utils.ExtensionMethods;
using Utils.Transformations;

namespace Utils.MachineLearning
{
	[Serializable]
	public class TrainingSample
	{
		/// <summary>
		/// Splits the given list into two disjoint lists randomly. The parameter <paramref name="firstListPercentage"/> determines the percentage of items that will go to the first list. The rest will go to the second one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="allData">Data to split</param>
		/// <param name="firstListPercentage">Percentage of item that will go to the first list. Must be in [0, 1], where 0 means all items go to the second list, 1 means all items go to the first list.</param>
		/// <param name="r">Random number generator that selects which items will go to which list</param>
		/// <returns></returns>
		public static (List<TrainingSample> training, List<TrainingSample> test) SplitData(List<TrainingSample> allData, Random r, double firstListPercentage = 0.8)
		{
			List<TrainingSample> first = new List<TrainingSample>();
			List<TrainingSample> second = new List<TrainingSample>();
			int firstListCount = (int)Math.Round(allData.Count * firstListPercentage);
			int nToFirst = firstListCount;
			int nToBoth = allData.Count;
			foreach (var sample in allData) //this should be replaced by AllData.Randomly()
			{
				double p = (nToFirst + 0.0) / nToBoth;
				var willGoToFirst = r.NextDouble() < p;
				if (willGoToFirst)
				{
					nToFirst--;
					first.Add(sample);
				}
				else
				{
					second.Add(sample);
				}
				nToBoth--;
			}
			return (first, second);
		}

		/// <summary>
		/// Randomly creates two lists of indices such that the lists are disjoint, their union forms a set {0, 1, ..., <paramref name="dataCount"/>} and size of the first list is as close as possible to <paramref name="dataCount"/> * <paramref name="firstListPercentage"/>
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="data"></param>
		/// <param name="r"></param>
		/// <param name="firstListPercentage"></param>
		/// <returns></returns>
		public static (List<int> firstIndices, List<int> secondIndices) SplitToIndices(int dataCount, Random r, double firstListPercentage = 0.8)
		{
			List<int> allIndices = Enumerable.Range(0, dataCount).ToList();

			int firstListCount = (int)Math.Round(dataCount * firstListPercentage);
			var randOrder = allIndices.Randomly(r).ToList();

			return (randOrder.Take(firstListCount).OrderBy(q => q).ToList(), randOrder.Skip(firstListCount).OrderBy(q => q).ToList());
		}

		/// <summary>
		/// Same as SplitToIndices but indices moved to the second list are not selected uniformly randomly, but rather a given number of continuous sections is moved to the second list. 
		/// I.e. elements in the second list will form several sections such that each section looks like x, x+1, x+2, x+3, ..., x+k. Number of sections equals to <paramref name="sectionsCount"/> and number of elements in each section 
		/// will be the same and will be calculated such that the total number of elements in the first list is close to <paramref name="firstListPercentage"/> * <paramref name="dataCount"/>.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="data"></param>
		/// <param name="r"></param>
		/// <param name="firstListPercentage"></param>
		/// <returns></returns>
		public static (List<int> firstIndices, List<int> secondIndices) SplitToIndicesForSeries(int dataCount, Random r, int sectionsCount = 4, double firstListPercentage = 0.8)
		{
			List<int> second = new List<int>();
			List<int> allIndices = Enumerable.Range(0, dataCount).ToList();

			int firstListCount = (int)Math.Round(dataCount * firstListPercentage);
			int secondListCount = dataCount - firstListCount;
			double sectionsLength = (double)secondListCount / sectionsCount;

			HashSet<int> usedIndices = new HashSet<int>();

			List<HashSet<int>> indicesInSections = new List<HashSet<int>>();
			List<bool> isFinished = new List<bool>();

			for (int i = 0; i < sectionsCount; i++)
			{
				var selectedIndex = r.Next(allIndices.Count);
				var selectedVal = allIndices[selectedIndex];
				allIndices.RemoveAt(selectedIndex);

				usedIndices.Add(selectedVal);
				isFinished.Add(false);
				indicesInSections.Add(new HashSet<int>());
				indicesInSections[i].Add(selectedVal);
			}

			while (usedIndices.Count < secondListCount)
			{
				if (isFinished.All(q => q))
				{
					sectionsCount++;
					var selectedIndex = r.Next(allIndices.Count);
					var selectedVal = allIndices[selectedIndex];
					allIndices.RemoveAt(selectedIndex);

					usedIndices.Add(selectedVal);
					isFinished.Add(false);
					indicesInSections.Add(new HashSet<int>());
					indicesInSections.Last().Add(selectedVal);
					continue;
				}

				var nonFinishedSectionsIndices = Enumerable.Range(0, sectionsCount).Where(q => !isFinished[q]).ToList();
				var selectedSectionIndex = nonFinishedSectionsIndices[r.Next(nonFinishedSectionsIndices.Count)];
				if (indicesInSections[selectedSectionIndex].Count > sectionsLength)
				{
					isFinished[selectedSectionIndex] = true;
					continue;
				}
				var nextElementToAdd = indicesInSections[selectedSectionIndex].Max() + 1;
				if (usedIndices.Contains(nextElementToAdd) || nextElementToAdd >= dataCount)
				{
					isFinished[selectedSectionIndex] = true;
					continue;
				}
				indicesInSections[selectedSectionIndex].Add(nextElementToAdd);
				usedIndices.Add(nextElementToAdd);
			}
			return (Enumerable.Range(0, dataCount).Where(q => !usedIndices.Contains(q)).ToList(), usedIndices.OrderBy(q => q).ToList());
		}

		public static DataNormalizer trainNormalizer(List<TrainingSample> samples, NormalizationSettings dataNormalization)
		{
			return new DataNormalizer(
				dataNormalization.InputTransformationType.Learn(samples.Select(sa => sa.inputs)),
				dataNormalization.OutputTransformationType.Learn(samples.Select(sa => sa.targets))
			);
		}

		/// <summary>
		/// Applies a linear transformation on the data such that after the transformation, the average value for every feature over the whole set is zero and a standard deviation is one.
		/// It also decorelates the features by transforming the original space into a principal-components-space.
		/// It returns transformed data as well as functions that can transform future data in the same way.
		/// </summary>
		/// <param name=""></param>
		/// <returns></returns>
		public static (IEnumerable<TrainingSample> transformedSamples, DataNormalizer normalizer) normalizeSamples(List<TrainingSample> samples, NormalizationSettings dataNormalization)
		{
			throw new NotImplementedException("This method is no longer used and maintained. Consider deleting it or double check everythink before marking this method obsolate and use it.");
			var normalizer = trainNormalizer(samples, dataNormalization);
			var transformedSamples = normalizer.TransformTrainingSamples(samples);
			return (transformedSamples, normalizer);
		}

		public static void testSamplesNormalization()
		{
			/*
			TrainingSample s1 = new TrainingSample(new double[] { 2, 150, 4555 }, new double[] { 8 });
			TrainingSample s2 = new TrainingSample(new double[] { 4, 130, 3874 }, new double[] { 10 });
			TrainingSample s3 = new TrainingSample(new double[] { 1, 220, 5545 }, new double[] { 18 });
			TrainingSample s4 = new TrainingSample(new double[] { 8, 170, 4012 }, new double[] { 2 });

			List<TrainingSample> data = new List<TrainingSample>() { s1, s2, s3, s4 };

			var transformed = normalizeSamples(data);
			*/

			TrainingSample s1 = new TrainingSample(new double[] {150, 150 + 4555, 4555 }, new double[] { 8 });
			TrainingSample s2 = new TrainingSample(new double[] {130, 130 + 3874, 3874 }, new double[] { 10 });
			TrainingSample s3 = new TrainingSample(new double[] {220, 220 + 5545, 5545 }, new double[] { 18 });
			TrainingSample s4 = new TrainingSample(new double[] {170, 170 + 4012, 4012 }, new double[] { 2 });

			List<TrainingSample> data = new List<TrainingSample>() { s1, s2, s3, s4 };

			var dataAsText = data.Select(d => string.Join(" ", d.inputs)).ToList();
			NormalizationSettings dataNormalization = new NormalizationSettings(NormalizationType.Covariance, TargetTransformationType.none, NormalizationType.Covariance, TargetTransformationType.none);
			var transformed = normalizeSamples(data, dataNormalization);

			var transformedDataAsText = transformed.transformedSamples.Select(d => string.Join(" ", d.inputs)).ToList();
		}

		/// <summary>
		/// Returns the error that a blind model could achieve (without looking at the inputs at all) if it allways predicted the average target.
		/// </summary>
		/// <param name="list"></param>
		/// <returns></returns>
		public static double getBlindErrorSquared(List<TrainingSample> list)
		{
			int targetsCount = list.First().targets.Length;

			var targetsColumns = Enumerable.Range(0, targetsCount).Select(i => list.Select(sample => sample.targets[i]).ToList()).ToList();
			var averages = targetsColumns.Select(c => c.Average()).ToList();
			var squaredErrors = targetsColumns.Select((c, i) => c.Select(val => (val - averages[i]) * (val - averages[i])).ToList()).ToList();
			var squaredErrAverages = squaredErrors.Select(c => c.Average()).ToList();
			return squaredErrAverages.Average();
		}

		public string userData;

		public double[] inputs, targets;
		
		/// <summary>
		/// Object that generated this sample.
		/// </summary>
		//public TrainingSamplesGenerator generator { get; private set; }

		public int originalWidth = -1,
			originalHeight = -1;

		public TrainingSample(double[] inputs, double[] targets)
		{
			this.inputs = inputs;
			this.targets = targets;

			if (inputs.Any(x => double.IsNaN(x)))
				throw new ArgumentException();

			if (targets.Any(x => double.IsNaN(x)))
				throw new ArgumentException();

			//this.generator = generator;
		}

		public TrainingSample(double[] inputs, double[] targets, string userData)
			:this(inputs, targets)
		{
			this.userData = userData;
		}

		public TrainingSample(double[] inputs, double[] targets, int originalWidth, int originalHeigth)
		{
			this.inputs = inputs;
			this.targets = targets;

			if (inputs.Any(x => double.IsNaN(x)))
				throw new ArgumentException();

			if (targets.Any(x => double.IsNaN(x)))
				throw new ArgumentException();

			this.originalWidth = originalWidth;
			this.originalHeight = originalHeigth;
		}

		public override string ToString()
		{
			//if (generator != null)
			//	return generator.TransformToString(this);
			return base.ToString();
		}

		public string ToTSVString()
		{
			return inputs.ToStringValues("\t") + "\t" + userData + "\t" + targets.ToStringValues("\t");
		}

	}

}
