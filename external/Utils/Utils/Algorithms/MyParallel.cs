using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Utils.Algorithms
{
	public static class MyParallel
	{
		private static bool myMoveNext<T>(IEnumerator<T> enumerator, out T current)
		{
			lock (enumerator)
			{
				if (!enumerator.MoveNext())
				{
					current = default(T);
					return false;
				}
				else {
					current = enumerator.Current;
					return true;
				}
			}
		}

		/// <summary>
		///	An alternative to Parallel.ForEach which does not enumerate
		///	unncececarry items from input enumerable. Each worker thread calls
		///	enumerator.MoveNext() only when it is neccessary to do work on item.
		///	The drawback when comapared to Parallel.ForEach is that items to
		///	process are not precomputed and if more working threads need to get
		///	next elemnent then other threads are blocked and have to wait.
		/// </summary>
		/// <typeparam name="T">T is type of elements which should be processed
		/// parallely
		/// </typeparam>
		/// <param name="enumerable">Collections of items to process.</param>
		/// <param name="nThreads">Number of threads</param>
		/// <param name="action">Action to do with each item</param>
		public static void ForEach<T>(IEnumerable<T> enumerable, int nThreads, Action<T> action)
		{
#if DEBUG
			foreach (var item in enumerable)
			{
				action(item);
			}
#else
			var tokenSource2 = new CancellationTokenSource();
			CancellationToken ct = tokenSource2.Token;

			var enumerator = enumerable.GetEnumerator();
			List<Task> tasks = new List<Task>();
			for (int i = 0; i < nThreads; i++)
			{
				tasks.Add(Task.Run(() => {
					while (true) {
						try
						{
							if (!myMoveNext<T>(enumerator, out T current))
								break;
							action(current);
						}
						catch
						{
							tokenSource2.Cancel();
							throw;
						}
						ct.ThrowIfCancellationRequested();
					}
				}));
			}
			foreach (var task in tasks)
			{
				task.Wait();
			}
#endif
		}
	}
}
