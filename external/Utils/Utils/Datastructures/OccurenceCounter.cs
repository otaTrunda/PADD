using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	/// <summary>
	/// Allows adding elements, for each element it counts how many times it was added.
	/// </summary>
	public class OccurenceCounter<T>
	{
		Dictionary<T, int> data;
		int totalAdditions;

		public OccurenceCounter()
		{
			this.data = new Dictionary<T, int>();
			this.totalAdditions = 0;
		}

		public void Add(T val)
		{
			if (data.ContainsKey(val))
				data[val]++;
			else
				data.Add(val, 1);
			totalAdditions++;
		}

		public int GetTotalAdditions()
		{
			return totalAdditions;
		}

		public int GetCount(T val)
		{
			if (data.ContainsKey(val))
				return data[val];
			return 0;
		}

		public IEnumerable<(T element, int count)> GetElementsWithNonZeroCount()
		{
			return data.Select(q => (q.Key, q.Value));

		}

	}
}
