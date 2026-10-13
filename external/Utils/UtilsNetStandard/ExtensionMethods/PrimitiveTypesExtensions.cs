using System;
using System.Collections.Generic;
using System.Text;

namespace UtilsNetStandard.ExtensionMethods
{
	public static class PrimitiveTypesExtensions
	{
		public static bool IsProblematic(this double value)
		{
			return double.IsNaN(value) || double.IsInfinity(value);
		}

		public static void ThrowIfInfiniteOrNan(this double value)
		{
			if (value.IsProblematic())
				throw new ArgumentException();
		}
	}
}
