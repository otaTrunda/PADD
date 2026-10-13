using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace UtilsNetStandard.ExtensionMethods
{
	public class EnumerableWithCount<T> : IEnumerable<T>
	{
		long count;
		public long Count => count;
		IEnumerable<T> innerEnumerable;

		public EnumerableWithCount(long count, IEnumerable<T> innerEnumerable)
		{
			this.count = count;
			this.innerEnumerable = innerEnumerable;
		}

		IEnumerator<T> IEnumerable<T>.GetEnumerator()
		{
			return innerEnumerable.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return ((IEnumerable)innerEnumerable).GetEnumerator();
		}
	}
}
