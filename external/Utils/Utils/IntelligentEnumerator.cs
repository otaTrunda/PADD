using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils
{
	/// <summary>
	/// Wrapper to the standard enumerator that adds a new property "hasReachedEnd". This property is set to TRUE when the "moveNext" method returns false.
	/// This allows you for example to pass the enumerator object through several methods, where every method calls "moveNext" several times. Those method would otherwise have no clue whether
	/// the end was already reached (i.e. the "moveNext" already returned false sometimes before) or not.
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public class IntelligentEnumerator<T> : IEnumerator<T>
	{
		IEnumerator<T> innerEnumerator;
		public bool HasReachedEnd
		{
			get;
			private set;
		}

		public T Current => innerEnumerator.Current;

		object IEnumerator.Current => innerEnumerator.Current;

		public void Dispose()
		{
			innerEnumerator.Dispose();
		}

		public bool MoveNext()
		{
			bool res = innerEnumerator.MoveNext();
			if (res == false)
				HasReachedEnd = true;
			return res;
		}

		public void Reset()
		{
			HasReachedEnd = false;
			innerEnumerator.Reset();
		}

		public IntelligentEnumerator(IEnumerator<T> originalEnumerator)
		{
			this.innerEnumerator = originalEnumerator;
			HasReachedEnd = false;
		}
	}
}
