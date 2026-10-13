using System;
using System.Collections.Generic;
using System.Text;

namespace UtilsNetStandard
{
	[Serializable]
	public class ListInt_EqualityComparer : IEqualityComparer<List<int>>
	{
		public bool Equals(List<int> first, List<int> second)
		{
			if (first.Count != second.Count)
				return false;

			for (int i = 0; i < first.Count; i++)
			{
				if (first[i] != second[i])
					return false;
			}
			return true;
		}

		public int GetHashCode(List<int> list)
		{
			int multiplier = 31;
			int res = 7;
			unchecked
			{
				foreach (var item in list)
				{
					res += item * multiplier;
					multiplier *= 3;
				}
				return res;
			}
		}

		public static Lazy<ListInt_EqualityComparer> singleton = new Lazy<ListInt_EqualityComparer>(() => new ListInt_EqualityComparer());
	}
}
