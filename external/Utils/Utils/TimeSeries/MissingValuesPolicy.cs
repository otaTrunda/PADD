using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils.TimeSeries
{
	public abstract class MisingValuesPolicy<T>
	{
		/*public static MisingValuesPolicy<double> ReplaceByAverageOfAllPrevious
			=> throw new NotImplementedException();
		public static MisingValuesPolicy<double> ReplaceByAverageOfSurounding
			=> throw new NotImplementedException();
		public static MisingValuesPolicy<T> ReplaceByNearestPrevious
			=> throw new NotImplementedException();
		public static MisingValuesPolicy<T> ReplaceByZero
			=> throw new NotImplementedException();
		public static MisingValuesPolicy<T> Nothing
			=> throw new NotImplementedException();*/

		public abstract T GetValue(DateTime date, TimeSerie<T> serie);
	}

	public class ReplaceByNearestPrevious<T> : MisingValuesPolicy<T>
	{
		private static ReplaceByNearestPrevious<T> singleton = null;
		public static ReplaceByNearestPrevious<T> Singleton
		{
			get {
				if (singleton == null) singleton = new ReplaceByNearestPrevious<T>();
				return singleton;
			}
		}

		public override T GetValue(DateTime date, TimeSerie<T> serie)
		{
			int index = serie.Dates.ExactOrSmaller(date);
			if (index == -1) index = 0;
			return serie.Values[index];
		}
	}

	public class ForceExactDates<T> : MisingValuesPolicy<T>
	{
		private static ForceExactDates<T> singleton = null;
		public static ForceExactDates<T> Singleton
		{
			get
			{
				if (singleton == null) singleton = new ForceExactDates<T>();
				return singleton;
			}
		}

		public override T GetValue(DateTime date, TimeSerie<T> serie)
		{
			int index = serie.Dates.ExactOrSmaller(date);
			if (index == -1 || serie.Dates[index] != date)
				throw new ArgumentException();
			else return serie.Values[index];
		}
	}
}
