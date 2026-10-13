using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Utils.ExtensionMethods
{
	class CachedEnumerator<T> : IEnumerator<T>
	{
		int index = -1;
		private CachedEnumerable<T> cachedEnumerable;

		public CachedEnumerator(CachedEnumerable<T> cachedEnumerable)
		{
			this.cachedEnumerable = cachedEnumerable;
		}

		public T Current => cachedEnumerable.cache[index];

		object IEnumerator.Current => Current;

		public void Dispose()
		{
			
		}

		public bool MoveNext()
		{
			index++;
			if (index >= cachedEnumerable.cache.Count)
				return cachedEnumerable.MoveNext();
			else
				return true;
		}

		public void Reset()
		{
			index = -1;
		}
	}

	/// <summary>
	///		Allows to store all the values of IEnumerable<T> similarly as
	///		extension methods ToList() and ToArray() but this method doesn't
	///		evaluate the IEnumerable<T> in advance.
	///		Wrapping some IEnumerable<T> in this class ensures that the inner
	///		GetEnumerator() is called only once.
	///		This is usefull when evaluating the inner enumerable is time
	///		demanding, but the lazy on demand evaluation need to be preserved.
	/// </summary>
	/// <typeparam name="T">Type argument of inner IEnumerable<T></typeparam>
	public class CachedEnumerable<T> : IEnumerable<T>, IDisposable
	{
		public static IEnumerable<int> DemoCollection()
		{
			foreach (var number in Enumerable.Range(0, 5))
			{
				Console.WriteLine($"Generating:\t{number}");
				yield return number;
			}
		}

		public static void Demo()
		{
			var cachedCollection = DemoCollection().Cache();
			foreach (var number in cachedCollection)
				Console.WriteLine($"Processing:\t{number}");
			foreach (var number in cachedCollection)
				Console.WriteLine($"Processing:\t{number}");
		}

		private IEnumerator<T> enumerator;
		internal List<T> cache;

		public CachedEnumerable(IEnumerable<T> enumerable)
		{
			this.cache = new List<T>();
			this.enumerator = enumerable.GetEnumerator();
		}

		public IEnumerator<T> GetEnumerator()
		{
			return new CachedEnumerator<T>(this);
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		internal bool MoveNext()
		{
			if (enumerator.MoveNext())
			{
				cache.Add(enumerator.Current);
				return true;
			}
			else
				return false;
		}

		public T this[int index]
		{
			get {
				while (index >= cache.Count)
				{
					if (!MoveNext()) throw new IndexOutOfRangeException();
				}
				return cache[index];
			}
		}

		public bool HasLength(int length)
		{
			while (length > cache.Count)
			{
				if (!MoveNext()) return false;
			}
			return true;
		}

		public void Dispose()
		{
			enumerator.Dispose();
		}
	}
}