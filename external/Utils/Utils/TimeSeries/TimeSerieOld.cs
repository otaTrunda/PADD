using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using Utils.Datastructures;
//using System.Runtime.InteropServices;
//using Excel = Microsoft.Office.Interop.Excel;

namespace Utils.TimeSeries
{
	[Obsolete]
	public class TimeSerieOld
	{
		/// <summary>
		/// Should always be sorted by date
		/// </summary>
		public List<ValueRecord<double>> serie;
		/*[Obsolete]
		public static TimeSerie loadFromExcel(string excelFile, int dateColumn, int valueColumn, int sheetNumber)
		{
			Console.WriteLine("loading Excel data..");
			TimeSerie result = new TimeSerie
			{
				serie = new List<ValueRecord<double>>()
			};
			Excel.Application xlApp = new Excel.Application();
			Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(excelFile);
			Excel._Worksheet xlWorksheet = xlWorkbook.Sheets[sheetNumber];
			Excel.Range xlRange = xlWorksheet.UsedRange;

			for (int i = 2; i < xlRange.Rows.Count; i++)
			{
				if (xlRange.Cells[valueColumn][i].Value2 == null || xlRange.Cells[dateColumn][i].Value2 == null)
					continue;
				DateTime timestamp = DateTimeTransformer.ToDateTime(int.Parse(xlRange.Cells[dateColumn][i].Value2.ToString()));
				double price = -1d;
				double.TryParse(xlRange.Cells[valueColumn][i].Value2.ToString(), out price);
				result.serie.Add(new ValueRecord<double>(timestamp, price));
			}

			GC.Collect();
			GC.WaitForPendingFinalizers();
			Marshal.ReleaseComObject(xlRange);
			Marshal.ReleaseComObject(xlWorksheet);
			xlWorkbook.Close();
			Marshal.ReleaseComObject(xlWorkbook);
			xlApp.Quit();
			Marshal.ReleaseComObject(xlApp);
			Console.WriteLine("done");
			return result;
		}*/

		public TimeSerieOld()
		{
			this.serie = new List<ValueRecord<double>>();
		}

		/// <summary>
		/// If the serie contains record with given date, this returns corresponding value. Otherwise this returns null.
		/// Uses binary search so it should be fast. Always use this for accessing the values based on date unless you know the exact index you want to access.
		/// Note that the serie doesn't contain every date. It typically only contains records for business days.
		/// </summary>
		/// <param name="t"></param>
		/// <returns></returns>
		public double? TryGetValue(DateTime t)
		{
			var index = serie.BinarySearch(new ValueRecord<double>(t.Date, 0));
			if (index < 0)
				return null;
			return serie[index].value;
		}

		/// <summary>
		/// If the serie contains record with given date, this returns the corresponding value. Otherwise this returns the nearest-left value, i.e value with the nearest smaller date. 
		/// E.g. if this contains stock-price and you call this with a sunday date, it will return friday's value. If there is no value "to the left", it returns NaN.
		/// Uses binary search so it should be fast. Always use this for accessing the values based on date unless you know the exact index you want to access.
		/// Note that the serie doesn't contain every date. It typically only contains records for business days.
		/// </summary>
		/// <param name="t"></param>
		/// <returns></returns>
		public double GetExactOrOlder(DateTime t)
		{
			int index = GetIndexOfExactOrOlder(t);
			if (index >= 0 && index < serie.Count)
				return serie[index].value;
			return double.NaN;
		}

		public int GetIndexOfExactOrOlder(DateTime t)
		{
			var index = serie.BinarySearch(new ValueRecord<double>(t.Date, 0));
			if (index > 0)      //value was found
				return index;
			if (index == -1)
				return 0;
			index = -index - 2; //value was not found. This is position where it should have been. It is also position of the nearest smaller
			return index;
		}

		/// <summary>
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
				double sum = 0;
				int prev = 0;
				while (prev < averageOver && index - prev >= 0)
				{
					sum += serie[index - prev].value;
					prev++;
				}
				return sum / prev;
			}
			return double.NaN;
		}

		/// <summary>
		/// If the serie contains record with given date, this returns the corresponding value. Otherwise this returns the nearest-right value, i.e value with the nearest greater date. 
		/// E.g. if this contains stock-price and you call this with a sunday date, it will return next monday's value. If there is no value "to the right", it returns NaN.
		/// Uses binary search so it should be fast. Always use this for accessing the values based on date unless you know the exact index you want to access.
		/// Note that the serie doesn't contain every date. It typically only contains records for business days.
		/// </summary>
		/// <param name="t"></param>
		/// <returns></returns>
		public double GetExactOrNewer(DateTime t)
		{
			int index = GetIndexOfExactOrNewer(t);
			if (index >= 0 && index < serie.Count)
				return serie[index].value;
			return double.NaN;
		}

		public int GetIndexOfExactOrNewer(DateTime t)
		{
			var index = serie.BinarySearch(new ValueRecord<double>(t.Date, 0));
			if (index > 0)      //value was found
				return index;
			if (index == -1)    //TODO is this correct??
				return 0;
			index = -index - 2; //value was not found. This is position where it should have been. It is also position of the nearest smaller
			return index;
		}

		/// <summary>
		/// Returns all records in the serie whose date is between <paramref name="start"/> (inclusive) and <paramref name="end"/> (exclusive)
		/// </summary>
		/// <param name="start"></param>
		/// <param name="end"></param>
		/// <returns></returns>
		public IEnumerable<ValueRecord<double>> RecordsInRange(DateTime start, DateTime end)
		{
			var index = serie.BinarySearch(new ValueRecord<double>(start, 0));
			if (index == -1)    //this means that the value "t" is smaller than all values in the collection
				index = 0;
			if (index < 0)
				index = -index; //value was not found. This is position of the nearest larger

			// now "index" points at the first element in the sequence whose date is larger or equals to "start".

			while (index < serie.Count && serie[index].timeStamp.Date < end.Date)
			{
				yield return serie[index++];
			}
		}

		/// <summary>
		/// Returns all values in the serie whose date is between <paramref name="start"/> (inclusive) and <paramref name="end"/> (exclusive)
		/// </summary>
		/// <param name="start"></param>
		/// <param name="end"></param>
		/// <returns></returns>
		public IEnumerable<double> ValuesInRange(DateTime start, DateTime end)
		{
			return RecordsInRange(start, end).Select(rec => rec.value);
		}
	}

	[Serializable]
	/// <summary>
	/// Contains a list of dated values. Is optimized for sequential queries, and for range queries with the same start.
	/// </summary>
	/// <typeparam name="Val"></typeparam>
	[Obsolete("Use TimeSerie<T> instead.")]
	public class ListOfDatedItems<Val>
	{
		protected List<ValueRecord<Val>> items;
		protected int indexOfLastDateQuery = 0,
			indexOfLastRangeQueryStart = 0;

		public ListOfDatedItems(IEnumerable<ValueRecord<Val>> items)
		{
			this.items = new List<ValueRecord<Val>>(items);
			this.items.Sort();
		}

		/// <summary>
		/// Returns all values whose timestamp has the same date as given <paramref name="date"/>
		/// </summary>
		/// <param name="date"></param>
		/// <returns></returns>
		public IEnumerable<ValueRecord<Val>> GetItemsByDate(DateTime date)
		{
			indexOfLastDateQuery = GetIndexOfFirstEqualOrNewer(date, indexOfLastDateQuery);

			while (indexOfLastDateQuery < items.Count && items[indexOfLastDateQuery].timeStamp.Date == date.Date)
			{
				yield return items[indexOfLastDateQuery];
				indexOfLastDateQuery++;
			}
			if (indexOfLastDateQuery >= items.Count)
				indexOfLastDateQuery = 0;
		}

		public IEnumerable<ValueRecord<Val>> GetItemsInRange(DateTime startInclusive, DateTime endExclusive)
		{
			indexOfLastRangeQueryStart = GetIndexOfFirstEqualOrNewer(startInclusive, indexOfLastRangeQueryStart);

			int index = indexOfLastRangeQueryStart;
			while (index < items.Count && items[index].timeStamp.Date < endExclusive.Date)
			{
				yield return items[index];
				index++;
			}
		}

		public IEnumerable<Val> GetValuesInRange(DateTime startInclusive, DateTime endExclusive)
		{
			return GetItemsInRange(startInclusive, endExclusive).Select(item => item.value);
		}

		public IEnumerable<Val> GetValuesByDate(DateTime date)
		{
			return GetItemsByDate(date).Select(item => item.value);
		}

		public Val GetExactOrOlder(DateTime timestamp)
		{
			int index = indexOfLastDateQuery;

			while (index > 0 && items[index].timeStamp.Date > timestamp.Date)
				index--;

			while (index < items.Count - 1 && items[index + 1].timeStamp.Date < timestamp.Date)
				index++;

			indexOfLastDateQuery = index;
			return items[index].value;
		}

		/// <summary>
		/// Finds index of the first occurence of item whose timestamp is greater of equal to the given <paramref name="requiredTimestamp"/>.
		/// Starts the search near the given point <paramref name="startOfsearch"/>. This should be very close to the real index for this to be efficient.
		/// 
		/// If there are no items with greater or equal timestamp, it returns the size of the inner collection.
		/// </summary>
		/// <param name="requiredTimestamp"></param>
		/// <param name="startOfsearch"></param>
		/// <returns></returns>
		protected int GetIndexOfFirstEqualOrNewer(DateTime requiredTimestamp, int startOfsearch)
		{
			int index = startOfsearch;
			while (index < items.Count && items[index].timeStamp.Date < requiredTimestamp.Date)
				index++;

			while (index > 0 && items[index - 1].timeStamp.Date >= requiredTimestamp.Date)
				index--;

			return index;
		}

		public IEnumerable<ValueRecord<Val>> GetAllItems()
		{
			foreach (var item in items)
			{
				yield return item;
			}
		}

		public IEnumerable<Val> GetAllValues()
		{
			return GetAllItems().Select(it => it.value);
		}
	}
}
