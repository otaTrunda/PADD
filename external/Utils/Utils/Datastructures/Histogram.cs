using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	public class Histogram<T>
	{
		public T MostFrequent { get; private set; }
		public (int, T) MaxFrequency => (maxFrequency, MostFrequent);
		private int maxFrequency = 0;
		FilledDictionary<T, WrappedInt> data = new FilledDictionary<T, WrappedInt>(() => new WrappedInt());
		public void Add(T item)
		{
			WrappedInt count = data.Get(item);
			count.Increment();
			if (count.Value > maxFrequency)
			{
				maxFrequency = count.Value;
				MostFrequent = item;
			}
		}
		public int GetCount(T item)
			=> data.Get(item).Value;
	}
}
