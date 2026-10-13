using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.ExtensionMethods
{
	public static class DateTimeExtensions
	{
		public static TimeSpan Multiply(this TimeSpan time, double f)
		{
			return new TimeSpan((long)(time.Ticks * f));
		}

		public static string PrettyFormat(this TimeSpan interval)
		{
			var str = interval.ToString();
			int pos = str.LastIndexOf('.');
			int posColon = str.LastIndexOf(':');
			if (pos == -1) pos = str.Length;
			return posColon > pos ? str : str.Substring(0, pos);
		}

		public static bool IsBusinessDay(this DateTime d)
		{
#warning TODO this should also consider holidays!
			return d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday;
		}

		/// <summary>
		/// Returns the Date of the first business day that is after the specified date. It will always return date larger than <paramref name="d"/> even if <paramref name="d"/> was a business day.
		/// I.e. if <paramref name="d"/> is Friday, Saturday or Sunday, this will return date of the next Monday.
		/// </summary>
		/// <param name="d"></param>
		/// <returns></returns>
		public static DateTime GetNextBusinessDay(this DateTime d)
		{
			DateTime result = d.AddDays(1);
			while (!result.IsBusinessDay())
			{
				result = result.AddDays(1);
			}
			return result;
		}

		public static DateTime GetPreviousBusinessDay(this DateTime d)
		{
			DateTime result = d.AddDays(-1);
			while (!result.IsBusinessDay())
			{
				result = result.AddDays(-1);
			}
			return result;
		}

		public static bool IsMidnight(this DateTime date)
		{
			return date.TimeOfDay.TotalSeconds == 0;
		}

		public static int TotalQuartals(this DateTime date)
		{
			return date.Year * 4 + (date.Month - 1) / 3;
		}
		public static int TotalMonths(this DateTime date)
		{
			return date.Year * 12 + date.Month;
		}
		private static DateTime referenceDate = new DateTime(1800, 1, 1);
		public static int TotalDays(this DateTime date)
		{
			return (int)Math.Ceiling((date - referenceDate).TotalDays);
		}

		public static bool IsBetween(this DateTime date, DateTime start, DateTime end)
			=> date >= start && date < end;

		/// <summary>
		/// Enumerates datetime objects starting with <paramref name="start"/> and ending <paramref name="days"/> after that.
		/// The i-th DataTime returned has i days added from <paramref name="start"/>. Returns exactly <paramref name="days"/> items.
		/// </summary>
		/// <param name="start"></param>
		/// <param name="days"></param>
		/// <returns></returns>
		public static IEnumerable<DateTime> EnumerateDays(this DateTime start, int days)
		{
			DateTime s = start;
			for (int i = 0; i < days; i++)
			{
				yield return s;
				s = s.AddDays(1);
			}
		}

		/// <summary>
		/// Enumerates datetime objects starting with <paramref name="start"/> and ending with <paramref name="end"/> (inclusive).
		/// The i-th DataTime returned has i days added from <paramref name="start"/>.
		/// </summary>
		/// <param name="start"></param>
		/// <param name="days"></param>
		/// <returns></returns>
		public static IEnumerable<DateTime> EnumerateDays(this DateTime start, DateTime end)
		{
			for (DateTime i = start; i <= end; i=i.AddDays(1))
			{
				yield return i;
			}
		}

	}
}
