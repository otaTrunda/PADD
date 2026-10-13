using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils.Visualisation
{
	class DateRange : Range
	{
		DateTime referenceDate;
		DateTime startDate;
		DateTime endDate;
		public DateRange(Range range, DateTime referenceDate)
			: base(range.Min, range.Max)
		{
			this.referenceDate = referenceDate;
			this.startDate = referenceDate.AddDays(range.Min);
			this.endDate = referenceDate.AddDays(range.Max);
		}
		private int yearBegins()
		{
			return endDate.Year - startDate.Year;
		}
		private int quartalBegins()
		{
			return endDate.TotalQuartals() - startDate.TotalQuartals();
		}
		private int monthBegins()
		{
			return endDate.TotalMonths() - startDate.TotalMonths();
		}
		private int dayBegins()
		{
			return endDate.TotalDays() - startDate.TotalDays();
		}
		private double intervalFits(TimeSpan interval)
		{
			var timeSpan = endDate - startDate;
			return timeSpan.TotalDays / interval.TotalDays;
		}
		private double toNumber(DateTime date)
		{
			return (date - referenceDate).TotalDays;
		}
		public List<double> WholeYears()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, 1, 1);
			if (date < startDate) date = date.AddYears(1);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddYears(1);
			}
			return res;
		}
		public List<double> WholeQuartals()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, (startDate.Month-1)/3*3+1, 1);
			if (date < startDate) date = date.AddMonths(3);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddMonths(3);
			}
			return res;
		}
		public List<double> WholeMonths()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, startDate.Month, 1);
			if (date < startDate) date = date.AddMonths(1);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddMonths(1);
			}
			return res;
		}
		public List<double> WholeDays()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, startDate.Month, startDate.Day);
			if (date < startDate) date = date.AddDays(1);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddDays(1);
			}
			return res;
		}
		public List<double> WholeQuaterDays()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, startDate.Month, startDate.Day);
			while (date < startDate) date = date.AddHours(6);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddHours(6);
			}
			return res;
		}
		public List<double> WholeHours()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, startDate.Month, startDate.Day);
			while (date < startDate) date = date.AddHours(1);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddHours(1);
			}
			return res;
		}
		public List<double> Whole10Minutes()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, startDate.Month, startDate.Day, startDate.Hour, 0, 0);
			while (date < startDate) date = date.AddMinutes(10);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddMinutes(10);
			}
			return res;
		}
		public List<double> WholeMinutes()
		{
			var res = new List<double>();
			var date = new DateTime(startDate.Year, startDate.Month, startDate.Day, startDate.Hour, startDate.Minute, 0);
			while (date < startDate) date = date.AddMinutes(1);
			while (date <= endDate)
			{
				res.Add(toNumber(date));
				date = date.AddMinutes(1);
			}
			return res;
		}
		public override double NicePoint()
		{
			if (yearBegins() >= 1) return WholeYears()[0];
			if (quartalBegins() >= 1) return WholeQuartals()[0];
			if (monthBegins() >= 1) return WholeMonths()[0];
			if (dayBegins() >= 1) return WholeDays()[0];
			if (intervalFits(hours6) >= 2) return WholeQuaterDays()[0];
			if (intervalFits(hour) >= 2) return WholeHours()[0];
			if (intervalFits(minutes10) >= 2) return Whole10Minutes()[0];
			if (intervalFits(minute) >= 2) return WholeMinutes()[0];
			throw new NotImplementedException();
		}
		public override List<double> NicePoints()
		{
			List<double> tmp;
			if (yearBegins() > 2) tmp = WholeYears();
			else if (quartalBegins() > 2) tmp = WholeQuartals();
			else if (monthBegins() > 2) tmp = WholeMonths();
			else if (dayBegins() > 2) tmp = WholeDays();
			else if (intervalFits(hours6) > 2) tmp = WholeQuaterDays();
			else if (intervalFits(hour) > 2) tmp = WholeHours();
			else if (intervalFits(minutes10) > 2) tmp = Whole10Minutes();
			else if (intervalFits(minute) > 2) tmp = WholeMinutes();
			else throw new NotImplementedException();
			if (tmp.Count >= 6)
			{
				int nTh = (tmp.Count-1) / 4;
				var res = new List<double>();
				int i = 0;
				while (i * nTh < tmp.Count)
				{
					res.Add(tmp[i * nTh]);
					i++;
				}

				return res;
			}
			else return tmp;
		}
		private static TimeSpan hours6 = new TimeSpan(6, 0, 0);
		private static TimeSpan hour = new TimeSpan(1, 0, 0);
		private static TimeSpan minutes10 = new TimeSpan(0, 10, 0);
		private static TimeSpan minute = new TimeSpan(0, 1, 0);
		public override List<double> MoreNicePoints()
		{
			List<double> tmp;
			if (yearBegins() > 6) tmp = WholeYears();
			else if (quartalBegins() > 6) tmp = WholeQuartals();
			else if (monthBegins() > 6) tmp = WholeMonths();
			else if (dayBegins() > 6) tmp = WholeDays();
			else if (intervalFits(hours6) >= 7) tmp = WholeQuaterDays();
			else if (intervalFits(hour) >= 7) tmp = WholeHours();
			else if (intervalFits(minutes10) >= 7) tmp = Whole10Minutes();
			else if (intervalFits(minute) >= 7) tmp = WholeMinutes();
			else throw new NotImplementedException();
			return tmp;
		}
		private string monthToName(int month)
		{
			switch (month) {
				case 1: return "Jan";
				case 2: return "Feb";
				case 3: return "Mar";
				case 4: return "Apr";
				case 5: return "May";
				case 6: return "Jun";
				case 7: return "Jul";
				case 8: return "Aug";
				case 9: return "Sep";
				case 10: return "Oct";
				case 11: return "Nov";
				case 12: return "Dec";
				default: throw new ArgumentException();
			}
		}
		public override string PointToString(double x)
		{
			DateTime date = referenceDate.AddDays(x);
			string tmp = $"{date.Year} {monthToName(date.Month)} {date.Day}  {date.Hour.ToString("00")}:{date.Minute.ToString("00")}:{date.Second.ToString("00")}$";
			tmp = tmp.Replace(":00$", "$");
			tmp = tmp.Replace(":00$", "$");
			tmp = tmp.Replace("  00$", "$");
			tmp = tmp.Replace(" 1$", "$");
			tmp = tmp.Replace(" Jan$", "$");
			tmp = tmp.Replace("$", "");
			return tmp;
		}
	}
}
