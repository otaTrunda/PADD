using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using Utils.Algorithms;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.TimeSeries
{
	[Serializable]
	public class MultiSerie<T> : TimeSerie<T[]>
	{
		private TimeSerie<T>[] channels;
		private IList<string> channelNames;

		public MultiSerie(IList<ValueRecord<T[]>> records, string name, IList<string> channelNames)
			:this(records.Select(rec => rec.timeStamp), records.Map(rec => rec.value), name, channelNames)
		{
			this.channelNames = channelNames; // KRI - Is this line necessary? Done on line 27.
		}

		public MultiSerie(IEnumerable<DateTime> dates, IList<T[]> values, string name, IList<string> channelNames)
			: base(name)
		{
			this.channelNames = channelNames;
			int nChannels = values[0].Length;
			channels = Create.Array(nChannels, i => new TimeSerie<T>(
				dates.Zip(values, (date, vals) => new ValueRecord<T>(date, vals[i]))
				.ToList(),
				channelNames[i]
			));
			init(
				dates
				.Zip(values, (date, value) => new ValueRecord<T[]>(date, value))
				.ToList()
			);
		}

		public MultiSerie(IList<TimeSerie<T>> series, MisingValuesPolicy<T> policy, string name, IList<string> channelNames, DateTime? start = null, DateTime? end = null)
			:base (name)
		{
			this.channelNames = channelNames;
			DateTime min = start ?? DateTime.MinValue;
			DateTime max = end ?? DateTime.MaxValue;
			var dates = SetAlgorithms.UnionMerge(series.Select(serie =>
				serie.Dates.WhereInRange(min, max).ToList()
			).ToArray());
			channels = series.Map(serie => serie.Resample(dates, policy));
			init(Enumerable.Range(0, dates.Count).Select(i => new ValueRecord<T[]>(
				dates[i],
				channels.Map(serie => serie.Values[i])
			)).ToList());
		}

		public TimeSerie<T> GetChannel(int channel)
		=> channels[channel];

		public int ChannelsCount => channels.Length;

		public MultiSerie<T> TakeLastN(int count)
		=> new MultiSerie<T>(Dates.TakeLastN(count), Values.TakeLastN(count).ToList(), this.Name, this.channelNames);

		public T[] getFeatures(int predictionIndex, int historyWindow)
		{
			var res = Enumerable.Range(0, historyWindow).SelectMany(r => Values[predictionIndex + r - historyWindow]).ToArray();
			return res;
		}

		public T[] getFeatures(int predictionIndex, int historyWindow, int historyDataFrequency)
		{
			var res = Enumerable.Range(0, historyWindow).Where((q,i) => i % historyDataFrequency == 0).SelectMany(r => Values[predictionIndex + r - historyWindow]).ToArray();
			return res;
		}

		private static DateTime ParseDate(string date, System.Globalization.CultureInfo culture)
		{
			try
			{
				return DateTime.Parse(date, culture);
			}
			catch
			{
				Console.Error.WriteLine("Error parsing date: " + date);
				throw;
			}
		}

		private static double ParseDouble(string strNumber, System.Globalization.CultureInfo culture)
		{
			try
			{
				if (strNumber == "-") return double.NaN;
				return double.Parse(strNumber, culture);
			}
			catch
			{
				Console.Error.WriteLine("Error parsing double: " + strNumber);
				throw;
			}
		}

		public static MultiSerie<double> LoadFromTsv(string tsvFile, string multiSerieName)
		{
			var culture = System.Globalization.CultureInfo.CurrentCulture;
			return Log.Global.Func("loading tsv file as MultiSerie", tsvFile, () => {
				var lines = System.IO.File.ReadAllLines(tsvFile);
				return new MultiSerie<double>(
					lines
					.Where(s => !string.IsNullOrWhiteSpace(s)).Skip(1)  //skipping header !
					.Select(line => line.Split('\t')).Select(tokens =>
						new ValueRecord<double[]>(
							/*DateTime.Parse*/ParseDate(tokens[0], culture),
							tokens.Skip(1).Select(token =>
								/*double.Parse*/ParseDouble(token, culture)
							).ToArray()
						)
					)
					.ToList(), multiSerieName,
					lines[0].Split('\t').Skip(1)
					.Select(col => $"{multiSerieName} {col}").ToArray()
				);
			});
		}
	}
}
