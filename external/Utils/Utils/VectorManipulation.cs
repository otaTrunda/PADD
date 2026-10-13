using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;
using UtilsNetStandard;

namespace Utils
{
	public static class FilterModeHelper
	{
		public static FilterMode FromString(string s)
		{
			var q = Enum.GetValues(typeof(FilterMode)).Cast<FilterMode>();
			return q.Where(a => a.ToString() == s).Single();
		}

		public static List<FilterMode> GetAllValues()
		{
			var q = Enum.GetValues(typeof(FilterMode)).Cast<FilterMode>();
			return q.ToList();
		}
	}

	public static class VectorNormalizationTypeHelper
	{
		public static VectorNormalizationType FromString(string s)
		{
			var q = Enum.GetValues(typeof(VectorNormalizationType)).Cast<VectorNormalizationType>();
			return q.Where(a => a.ToString() == s).Single();
		}

		public static List<VectorNormalizationType> GetAllValues()
		{
			var q = Enum.GetValues(typeof(VectorNormalizationType)).Cast<VectorNormalizationType>();
			return q.ToList();
		}
	}

	public static class DistanceMeasureHelper
	{
		public static DistanceMeasure FromString(string s)
		{
			var q = Enum.GetValues(typeof(DistanceMeasure)).Cast<DistanceMeasure>();
			return q.Where(a => a.ToString() == s).Single();
		}

		public static List<DistanceMeasure> GetAllValues()
		{
			var q = Enum.GetValues(typeof(DistanceMeasure)).Cast<DistanceMeasure>();
			return q.ToList();
		}
	}

}
