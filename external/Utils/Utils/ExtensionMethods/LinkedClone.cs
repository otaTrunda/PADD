using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.ExtensionMethods
{
	/// <summary>
	///		This class is not public. It is needed only for extension method Once.
	///		See comments for extension method Once to find out more.
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public class LinkedClone<T> : IEnumerable<T>, IDisposable
	{
		// TODO only enumerators should be disposable
		// call to innerEnumerator.Dispose() should be made
		// either when last LinkedCloneEnumerator is disposed
		// and index > 1 or (in case index <= 0) when
		// LinkedCloneEnumerator is finalized and hence
		// nothing can be ever enumerated.

		// Note that this would matter only in case when inner enumerator
		// holds some resources.
		class LinkedCloneEnumerator : IEnumerator<T>
		{
			private int index = -1;
			private LinkedClone<T> parent;

			public LinkedCloneEnumerator(LinkedClone<T> parent)
			{
				this.parent = parent;
			}

			public T Current => parent.GetCurrentAt(index);

			object IEnumerator.Current => Current;

			public void Dispose()
			{
			}

			public bool MoveNext()
			{
				index++;
				return parent.MoveTo(index);
			}

			public void Reset()
			{
				index = -1;
			}
		}

		private int index = -1;
		private bool beforeEnd = true;
		private IEnumerator<T> innerEnumerator;
		public T Last { get; private set; }
		
		public LinkedClone(IEnumerable<T> innerEnumerable)
		{
			this.innerEnumerator = innerEnumerable.GetEnumerator();
		}

		public T GetCurrentAt(int index)
		{
			if (index != this.index)
				throw new InvalidOperationException();
			Last = innerEnumerator.Current;
			return innerEnumerator.Current;
		}

		public bool MoveTo(int index)
		{
			if (this.index == index) return beforeEnd;
			else if (this.index == index - 1)
			{
				beforeEnd = innerEnumerator.MoveNext();
				this.index++;
				return beforeEnd;
			}
			else
				throw new InvalidOperationException(
					$"Trying to read enumerable at index {index} even though it should be read only once and it is already advanced to index {this.index}."
				);
		}

		public IEnumerator<T> GetEnumerator()
		{
			return new LinkedCloneEnumerator(this);
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return this.GetEnumerator();
		}

		public void Dispose()
		{
			innerEnumerator.Dispose();
		}
	}
}
