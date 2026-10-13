using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.ExtensionMethods
{
	class QueueEnumerator<T> : IEnumerator<T>
	{
		internal int index = -1;
		private QueueEnumerable<T> parent;
		private int childNr;

		public QueueEnumerator(QueueEnumerable<T> parent, int childNr)
		{
			this.parent = parent;
			this.childNr = childNr;
		}

		private T current;
		public T Current => current;

		object IEnumerator.Current => Current;

		public void Dispose()
		{
		}

		public bool MoveNext()
		{
			return parent.GetAt(++index, childNr, out current);
		}

		public void Reset()
		{
			throw new ArgumentException();
		}
	}

	public class QueueEnumerable<T> : IEnumerable<T>
	{
		public static void Demo()
		{
			IEnumerable<int> numbers = Enumerable.Range(0,15).Select(i =>
			{
				Console.WriteLine("Generating: " + i);
				return i;
			});
			Func<char, int, int> f = (c, i) => { Console.WriteLine($"{c} used {i}"); return i; };
			numbers = numbers.AsQueue(3);
			var A = numbers.Select(i => f('A', i));
			var B = numbers.Select(i => f('B', i)).GetEnumerator();
			var C = numbers.Select(i => f('C', i)).GetEnumerator();
			int iA = 0;
			int iB = 0;
			int iC = 0;
			foreach (var a in A)
			{
				if (a != iA) throw new ArgumentException();
				if (iA <= 5)
				{
					for (int k = 0; k < iA; k++)
					{
						if (!B.MoveNext()) throw new ArgumentException();
						if (B.Current != iB) throw new ArgumentException();
						iB++;
					}
					for (int k = 0; k < 5-iA; k++)
					{
						if (!C.MoveNext()) throw new ArgumentException();
						if (C.Current != iC) throw new ArgumentException();
						iC++;
					}
				}
				iA++;
			}
			if (B.MoveNext()) throw new ArgumentException();
			if (C.MoveNext()) throw new ArgumentException();
		}

		private IEnumerator<T> parentEnumerator;
		private Queue<T> queue = new Queue<T>();
		int minIndex = 0;
		int maxIndex = -1;
		int parentLength = -1;
		int nConsumers;
		private int[] childPositions;
		private int nChilds = 0;
		public QueueEnumerable(IEnumerable<T> innerEnumerable, int nConsumers)
		{
			this.parentEnumerator = innerEnumerable.GetEnumerator();
			this.nConsumers = nConsumers;
			this.childPositions = nConsumers.Array(_ => -1);
		}

		public IEnumerator<T> GetEnumerator()
		{
			if (nChilds == nConsumers)
				throw new ArgumentException();
			return new QueueEnumerator<T>(this, nChilds++);
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return this.GetEnumerator();
		}
		private bool GetAt(int index, out T elem)
		{
			if (index == parentLength)
			{
				elem = default(T);
				return false;
			}
			while (maxIndex < index)
			{
				bool res = parentEnumerator.MoveNext();
				maxIndex++;
				if (!res)
				{
					parentLength = index;
					elem = default(T);
					return false;
				}
				queue.Enqueue(parentEnumerator.Current);
			}
			elem = queue.ElementAt(index - minIndex);
			return true;
		}
		internal bool GetAt(int index, int childNr, out T elem)
		{
			bool res = GetAt(index, out elem);
			childPositions[childNr] = index;
			int min = childPositions.Min();
			while (minIndex < min)
			{
				queue.Dequeue();
				minIndex++;
			}
			return res;
		}
	}
}
