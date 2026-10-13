using System;
using System.Collections.Generic;
using System.Linq;
using Utils.ExtensionMethods;
using Utils.MachineLearning;

namespace Utils
{
	public class MatrixReader
	{
		char sep;
		public MatrixReader(char sep) { this.sep = sep; }

		/// <summary>
		/// Reads data form the file, one samples per line, columns are separated by "sep". The first <paramref name="featuresCount"/> columns are features, the last <paramref name="targetsCount"/> columns are targets. 
		/// Columns in between (if any) are ignored.
		/// </summary>
		/// <param name="trainingFile"></param>
		/// <param name="featuresCount"></param>
		/// <param name="targetsCount"></param>
		/// <returns></returns>
		public IEnumerable<TrainingSample> Read(string trainingFile, int featuresCount, int targetsCount)
		{
			foreach (var item in System.IO.File.ReadLines(trainingFile))
			{
				var splitted = item.Split(new string[] { sep.ToString() }, StringSplitOptions.RemoveEmptyEntries);
				if (splitted.Length < featuresCount + targetsCount)
					throw new ArgumentException();

				double[] features = splitted.Take(featuresCount).Select(s => double.Parse(s)).ToArray();
				double[] targets = splitted.Skip(splitted.Length - targetsCount).Take(targetsCount).Select(s => double.Parse(s)).ToArray();
				yield return new TrainingSample(features, targets);
			}
		}

		/// <summary>
		/// Reads data form the file, one samples per line, columns are separated by "sep". The first <paramref name="featuresCount"/> columns are features, the last <paramref name="targetsCount"/> columns are targets. 
		/// If there are any columns in between these, the first <paramref name="middleColumnsCount"/> of them is returned for each sample. These middle columns are not parsed.
		/// </summary>
		/// <param name="trainingFile"></param>
		/// <param name="featuresCount"></param>
		/// <param name="targetsCount"></param>
		/// <returns></returns>
		public IEnumerable<(double[] features, string[] middle, double[] targets)> Read(string trainingFile, int featuresCount, int middleColumnsCount, int targetsCount)
		{
			foreach (var item in System.IO.File.ReadLines(trainingFile))
			{
				var splitted = item.Split(new string[] { sep.ToString() }, StringSplitOptions.RemoveEmptyEntries);
				if (splitted.Length < featuresCount + targetsCount)
					throw new ArgumentException();

				double[] features = splitted.Take(featuresCount).Select(s => double.Parse(s)).ToArray();
				int middleColumnsToTake = Math.Min(splitted.Length - targetsCount - featuresCount, middleColumnsCount); //will take "middleColumnsCount" but only those that are not targets.
				string[] middle = splitted.Skip(featuresCount).Take(middleColumnsToTake).ToArray();
				double[] targets = splitted.Skip(splitted.Length - targetsCount).Take(targetsCount).Select(s => double.Parse(s)).ToArray();
				yield return (features, middle, targets);
			}
		}

		/// <summary>
		/// Reads data from a file, rows are separated by "sep". Returns an array of double. If <paramref name="hasHeader"/> is set to True, the first line is skipped.
		/// </summary>
		/// <param name="trainingFile"></param>
		/// <param name="featuresCount"></param>
		/// <param name="hasHeader"></param>
		/// <returns></returns>
		public IEnumerable<double[]> Read(string trainingFile, int featuresCount, bool hasHeader = false)
		{
			var allLines = System.IO.File.ReadLines(trainingFile);
			if (hasHeader)
				allLines = allLines.Skip(1);	//skipping the header line
			foreach (var item in allLines)
			{
				var splitted = item.Split(sep);
				yield return splitted.Take(featuresCount).Concat("0".Forever()).Take(featuresCount).Select(s => double.Parse(s)).ToArray();
			}
		}
		public static readonly MatrixReader TSV = new MatrixReader('\t');
		public static readonly MatrixReader SpaceSepareted = new MatrixReader(' ');
	}
}
