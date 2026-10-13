using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

namespace Utils.Datastructures
{
	/// <summary>
	///		Allows inserting to the end of enumerable>
	///		IEnumerable<T> list;
	/// var interactiveList = new InteractiveEnumerable(list);
	/// foreach(var item in interactiveList)
	/// {
	/// if (fail(item))
	///	interactiveList.Add(item);
	/// }
/// </summary>
/// <typeparam name="T"></typeparam>
public class InteractiveEnumerable<T> : IEnumerable<T>
	{
		private bool used = false;
		private IEnumerable<T> innerEnumerable;
		private ConcurrentQueue<T> additionalElements = new ConcurrentQueue<T>();
		public InteractiveEnumerable(IEnumerable<T> innerEnumerable)
		{
			this.innerEnumerable = innerEnumerable;
		}
		public void Insert(T element)
		{
			additionalElements.Enqueue(element);
		}
		private IEnumerable<T> enumerate()
		{
			T additionalElement;
			while (additionalElements.TryDequeue(out additionalElement))
				yield return additionalElement;
			foreach (var element in innerEnumerable)
			{
				yield return element;
				while (additionalElements.TryDequeue(out additionalElement))
					yield return additionalElement;
			}
		}

		public IEnumerable<T> ForgottenElements()
		{
			T additionalElement;
			while (additionalElements.TryDequeue(out additionalElement))
				yield return additionalElement;
		}

		public IEnumerator<T> GetEnumerator()
		{
			if (used) throw new NotSupportedException();
			used = true;
			return enumerate().GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return this.GetEnumerator();
		}
	}

	public static class InteractiveEnumerableDemo
	{
		public static void Run()
		{
			int even = 0;
			int odd = 0;
			var interactiveEnumerable = new InteractiveEnumerable<int>(
				Enumerable.Range(0,100000).Select(i => i*2)
			);
			Parallel.ForEach(interactiveEnumerable, i => {
				if (i % 2 == 0) interactiveEnumerable.Insert(i + 1);
				if (i % 2 == 0)
					Interlocked.Add(ref even, 1);
				else
					Interlocked.Add(ref odd, 1);
			});
			Console.WriteLine($"{even} {odd}");
			even = 0;
			odd = 0;
			Console.WriteLine("Forgotten elements:");
			foreach (var i in interactiveEnumerable.ForgottenElements())
			{
				if (i % 2 == 0)
					Interlocked.Add(ref even, 1);
				else
					Interlocked.Add(ref odd, 1);
			}
			Console.WriteLine($"{even} {odd}");
		}
	}
}
