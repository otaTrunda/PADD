using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using System.IO;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.TimeSeries
{
	//TODO there is probably some already existing implementation  of this functionality - maybe in sharpStats or SharpNumeric that will most likely be faster, have more functions etc. It might be worth to replace this class by such implementation.
	[Serializable]
	public class TimeSerie<T> : IEnumerable<ValueRecord<T>>
	{
		public string Name { get; set; }

		public List<DateTime> Dates { get; protected set; }
		public IList<T> Values { get; protected set; }
		private IList<ValueRecord<T>> serie;
		private HashSet<DateTime> datesPresent;

		protected void init(IList<ValueRecord<T>> series)
		{
			this.serie = series;
			this.Dates = series.Map(rec => rec.timeStamp).ToList();
			this.Values = series.Map(rec => rec.value);
			this.datesPresent = new HashSet<DateTime>();
		}

		public static TimeSerie<T> CreateEmpty(string name)
		{
			var res = new TimeSerie<T>(name);
			res.init(new List<ValueRecord<T>>());
			return res;
		}

		/// <summary>
		///		It is nececcary to call init after calling this.
		/// </summary>
		protected TimeSerie(string name)
		{
			this.Name = name;
		}

		/// <summary>
		/// If entry with <paramref name="date"/> is not present in the structure, it is added together with <paramref name="valueIfNotPresent"/>.
		/// Otherwise the present item is modified using <paramref name="valueModificationIfPresent"/>.
		/// </summary>
		/// <param name="date"></param>
		/// <param name="valueIfNotPresent"></param>
		/// <param name="valueModificationIfPresent"></param>
		public void AddModify(DateTime date, T valueIfNotPresent, Func<T, T> valueModificationIfPresent)
		{
			if (!this.datesPresent.Contains(date))
			{
				var newItem = new ValueRecord<T>(date, valueIfNotPresent);
				serie.Append(newItem);
				serie = serie.OrderBy(q => q.timeStamp).ToList();
				var indexOfNew = serie.IndexOf(newItem);
				Values.Insert(indexOfNew, valueIfNotPresent);
				Dates.Insert(indexOfNew, date);
				datesPresent.Add(date);
			}
			else
			{
				var index = GetIndexOfExactOrOlder(date);
				serie[index].value = valueModificationIfPresent(serie[index].value);
				Values[index] = valueModificationIfPresent(Values[index]);
			}

		}

		public TimeSerie(IList<ValueRecord<T>> series, string name)
		{
			this.Name = name;
			init(series);
		}

		public int NRecords => Dates.Count;

		public TimeSerie<T> Resample(IList<DateTime> dates, MisingValuesPolicy<T> policy)
		=> new TimeSerie<T>(dates.Select(date => new ValueRecord<T>(
			date, policy.GetValue(date, this)
		)).ToList(), this.Name);

		public List<DateTime> DateRange()
		{
			var endDate = Dates[Dates.Count - 1];
			if (!Dates[0].IsMidnight() || !endDate.IsMidnight())
				throw new ArgumentException();
			var date = Dates[0];
			var res = new List<DateTime>();
			while (date <= endDate)
			{
				res.Add(date);
				date = date.AddDays(1);
			}
			return res;
		}

		private static double parseDoubleRobust(string input, System.Globalization.CultureInfo culture)
		{
			if (input == null)
				throw new ArgumentException();
			if (input.Contains("\""))
				return parseDoubleRobust(input.Replace("\"", ""), culture);
			if (double.TryParse(input, out var res))
				return res;
			if (input == "" || string.IsNullOrWhiteSpace(input))
				return 0d;

			return double.Parse(input.Replace(" ", ""), culture);
		}

		public static TimeSerie<double> LoadFromTsv(string tsvFile, int dateColumn, int valueColumn, DateTime start, DateTime end, string name, Func<string, DateTime> dateParser = null, 
			int rowsToSkip = 1, bool removeZeros = false, bool useLogging = true)
		{
			var culture = System.Globalization.CultureInfo.CurrentCulture;
			if (useLogging)
			{
				return Log.Global.Func("loading tsv file", tsvFile, ()
					=> new TimeSerie<double>(
						File.ReadLines(tsvFile).Skip(rowsToSkip)
							.Where(s => !string.IsNullOrWhiteSpace(s))
							.Select(line => line.Split('\t')).Select(tokens =>
								new ValueRecord<double>(dateParser == null ? DateTime.Parse(tokens[dateColumn], culture) : dateParser(tokens[dateColumn]),
									parseDoubleRobust(tokens[valueColumn], culture)
								)
							)
							.Where(rec => !removeZeros || rec.value != 0d)
							.Where(rec => (rec.timeStamp >= start) && (rec.timeStamp <= end))
							.ToList(),
							name
						)
					);
			}
			else
				return new TimeSerie<double>(
						File.ReadLines(tsvFile).Skip(rowsToSkip)
							.Where(s => !string.IsNullOrWhiteSpace(s))
							.Select(line => line.Split('\t')).Select(tokens =>
								new ValueRecord<double>(dateParser == null ? DateTime.Parse(tokens[dateColumn], culture) : dateParser(tokens[dateColumn]),
									parseDoubleRobust(tokens[valueColumn], culture)
								)
							)
							.Where(rec => !removeZeros || rec.value != 0d)
							.Where(rec => (rec.timeStamp >= start) && (rec.timeStamp <= end))
							.ToList(),
							name
						);
		}

		public static TimeSerie<double> LoadFromTsv(string tsvFile, int dateColumn, int valueColumn, string name, Func<string, DateTime> dateParser = null, int rowsToSkip = 1, bool removeZeros = false, bool useLogging = true)
			=> LoadFromTsv(tsvFile, dateColumn, valueColumn, DateTime.MinValue, DateTime.MaxValue, name, dateParser, rowsToSkip, removeZeros, useLogging);

		public IEnumerator<ValueRecord<T>> GetEnumerator()
			=> serie.GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator()
			=> ((IEnumerable)serie).GetEnumerator();

		public ValueRecord<T> this[int index]
			=> serie[index];

		public int GetIndexOfExactOrOlder(DateTime historyEnd)
		=> Dates.ExactOrSmaller(historyEnd);

		public int GetIndexOfExactOrNewer(DateTime startDate)
		=> Dates.ExactOrGreater(startDate);

		public T GetExactOrOlder(DateTime previousDate)
			=> Values[Dates.ExactOrSmaller(previousDate)];

		public T GetExactOrClosest(DateTime previousDate)
			=> Values[Dates.ExactOrClosest(previousDate)];

		public T GetExactOrNewer(DateTime startDate)
		=> Values[Dates.ExactOrGreater(startDate)];

		public T GetAverageOfExactOrNewer(DateTime dateTime, int averagingWindow)
		=> throw new NotImplementedException();

		/*/// <summary>
		/// Returns average of <paramref name="averageOver"/> entries that are directly before date <paramref name="t"/>.
		/// </summary>
		/// <param name="t"></param>
		/// <param name="averageOver"></param>
		/// <returns></returns>
		public double GetAverageOfExactOrNewer(DateTime t, int averageOver)
		{
			int index = GetIndexOfExactOrNewer(t);
			if (index >= 0 && index < serie.Count)
			{
				double sum = 0;f
				int prev = 0;
				while (prev < averageOver && index - prev >= 0)
				{
					sum += serie[index - prev].value;
					prev++;
				}
				return sum / prev;
			}
			return double.NaN;
		}*/

		private IEnumerable<int> range(DateTime start, DateTime end)
		{
			int startIndex = Dates.ExactOrGreater(start);
			int endIndex = Dates.ExactOrSmaller(end);
			int count = endIndex - startIndex + 1;
			return Enumerable.Range(startIndex, count);
		}

		public IEnumerable<ValueRecord<T>> RecordsInRange(DateTime start, DateTime end)
		{
			return range(start,end).Select(i => serie[i]);
		}

		public IEnumerable<T> ValuesInRange(DateTime start, DateTime end)
		{
			return range(start, end).Select(i => Values[i]);
		}

		/*public virtual TimeSerie<T> TakeLastN(int count)
		{
			return new TimeSerie<T>(serie.TakeLastN(count).ToList());
		}*/

		public TimeSerie<T> Between(DateTime start, DateTime end)
		{
			/*
			throw new NotImplementedException(
				"MissingValuePolicy should be also an argument.?"
			);
			*/
			return new TimeSerie<T>(serie.Where(rec => rec.timeStamp.IsBetween(start, end)).ToArray(), Name);
		}

		public void Export(string file)
		{
			File.WriteAllLines(file, this.serie.Select(x => x.timeStamp.ToString() + "\t" + x.value));
		}

		/// <summary>
		/// Returns time series whose value on date D-M is a result of <paramref name="accumulationFunction"/> over all elements in this serie whose day is D and month is M
		/// </summary>
		/// <param name="yearStartInclusive"></param>
		/// <param name="yearFinishExclusive"></param>
		/// <returns></returns>
		public TimeSerie<T> AccumulateByMonth_Day(int yearStartInclusive, int yearFinishExclusive, Func<List<T>, T> accumulationFunction)
		{
			Dictionary<(int, int), T> res = new Dictionary<(int, int), T>();
			foreach (var date in this.Dates)
			{
				if (res.ContainsKey((date.Day, date.Month)))
					continue;
				if (date.Day == 29 && date.Month == 2)
					continue;
				var correspondingDates = Enumerable.Range(yearStartInclusive, yearFinishExclusive - yearStartInclusive).Select(y => new DateTime(y, date.Month, date.Day)).ToList();
				var correspondingValues = correspondingDates.Select(q => this.GetExactOrClosest(q)).ToList();
				var cumulated = accumulationFunction(correspondingValues);
				res.Add((date.Day, date.Month), cumulated);
			}
			var ts = res.Select(q => (new DateTime(2000, q.Key.Item2, q.Key.Item1), q.Value)).OrderBy(q => q.Item1).Select(q => new ValueRecord<T>(q.Item1, q.Value)).ToList();
			var toReturn = new TimeSerie<T>(ts, "accumulated");
			return toReturn;
		}

		public TimeSerie<T> SubtractPeriodicSerie(TimeSerie<T> year_PeriodicSerie, Func<T, T, T> subtractFunc)
		{
			var res = new List<ValueRecord<T>>();
			int year = year_PeriodicSerie.First().timeStamp.Year;
			foreach (var item in this)
			{
				var periodicValue = year_PeriodicSerie.GetExactOrClosest(new DateTime(year, item.timeStamp.Month, item.timeStamp.Day));
				var newVal = subtractFunc(item.value, periodicValue);
				res.Add(new ValueRecord<T>(item.timeStamp, newVal));
			}
			return new TimeSerie<T>(res, "subtracted");
		}

		/// <summary>
		/// At position "x" it has a combination of all values at indices [x-radius, x-radius + 1, ..., x, x + 1, ...,  x + radius] (using the <paramref name="combinator"/>)
		/// </summary>
		/// <param name="radius"></param>
		/// <returns></returns>
		public TimeSerie<T> SmoothOut(int radius, Func<List<T>, T> combinator)
		{
			var res = new List<ValueRecord<T>>();
			for (int i = 0; i < this.Dates.Count; i++)
			{
				var values = GetAt(this.Values, i - radius, i + radius).ToList();
				var newVal = combinator(values);
				res.Add(new ValueRecord<T>(Dates[i], newVal));
			}
			return new TimeSerie<T>(res, "subtracted");
		}

		/// <summary>
		/// Returns values whose indices are between <paramref name="minIndex"/> and <paramref name="maxIndex"/> (both exclusive)
		/// </summary>
		/// <param name="values"></param>
		/// <param name="minIndex"></param>
		/// <param name="maxIndex"></param>
		/// <returns></returns>
		private IEnumerable<T> GetAt(IList<T> values, int minIndex, int maxIndex)
		{
			for (int i = minIndex; i <= maxIndex; i++)
			{
				if (i >= 0 && i < values.Count)
					yield return values[i];
			}
		}
	}

	public static class DateTimeParsers
	{
		static string[] separators = new string[] { "/", " ", "." };

		public static DateTime ParseDateOnlyStyle_MM_DD_YYYY(string s)
		{
			var split = s.Split(separators, StringSplitOptions.RemoveEmptyEntries);

			int day = int.Parse(split[1]);
			int month = int.Parse(split[0]);
			int year = int.Parse(split[2]);

			return new DateTime(year, month, day);
		}

		public static DateTime ParseDateOnlyStyle_DD_MM_YYYY(string s)
		{
			var split = s.Split(separators, StringSplitOptions.RemoveEmptyEntries);

			int day = int.Parse(split[0]);
			int month = int.Parse(split[1]);
			int year = int.Parse(split[2]);

			return new DateTime(year, month, day);
		}

		public static DateTime ParseDateOnlyStyle_YYYYMMDD(string s)
		{
			int day = int.Parse(s.Substring(6, 2));
			int month = int.Parse(s.Substring(4, 2));
			int year = int.Parse(s.Substring(0, 4));

			return new DateTime(year, month, day);
		}
	}

}
