using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Datastructures;
using UtilsNetStandard;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.ExtensionMethods
{
	public static class CollectionsExtenstensions
	{
		#region Demos
		public static void LinkedCloneDemo()
		{
			var numbers = Enumerable.Range(0, 11).Select(n =>
			{
				System.Threading.Thread.Sleep(300);
				Console.WriteLine($"Generating: {n}");
				return n;
			}).Once();

			var squares = numbers.Select(x => x * x);

			foreach (var pair in numbers.Zip(squares, (a, b) => (a, b)))
			{
				Console.WriteLine($"{pair.a} {pair.b}");
			}

			try
			{
				foreach (var number in numbers)
				{
					Console.WriteLine(number);
				}
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine("This enumerable cannot be enumerated twice.");
			}
		}

		public static void ParallelSelectDemo()
		{
			new[] { "a", "b", "c", "d", "e", "f"}.ParallelSelect((a) =>
			{
				for (int i = 0; i < 4; i++)
				{
					Console.WriteLine($"{i + 1}. {a}");
					System.Threading.Thread.Sleep(1000);
					// Task.Delay(1000); Task.Delay doesn't work
				}
				return a;
			}).ToArray();
		}

		#endregion

		public static IEnumerable<List<T>> ToBatches<T>(this IEnumerable<T> source, int batchSize)
		{
			return BatchGenerator<T>.Split(batchSize, source);
		}

		public static IEnumerable<T> ParallelSelect<S, T>(
			this IEnumerable<S> seq1,
			Func<S, T> func,
			int nTasksToPrecompute = 4
		)
		{
#if DEBUG
			return seq1.Select(func);
#else
			var tasks = seq1.Select(elem => new Task<T>(() => func(elem))).Cache();
			for (int j = 0; j < nTasksToPrecompute; j++)
				if (tasks.HasLength(j+1))
					tasks[j].Start();
			int i = 0;
			foreach (var task in tasks)
			{
				if (tasks.HasLength(i + nTasksToPrecompute+1))
					tasks[i + nTasksToPrecompute].Start();
				tasks[i].Wait();
				yield return tasks[i].Result;
				i++;
			}
#endif
		}

		public static IEnumerable<(T, S)> Pair<T, S>(this (IEnumerable<T>, IEnumerable<S>) tuple)
		=> tuple.Item1.Zip(tuple.Item2);

		public static IEnumerable<(V, U, T, S)> Pair<V, U, T, S>(this (IEnumerable<V>, IEnumerable<U>, IEnumerable<T>, IEnumerable<S>) tuple)
		{
			var x12 = tuple.Item1.Zip(tuple.Item2);
			var x34 = tuple.Item3.Zip(tuple.Item4);
			return x12.Zip(x34, (pair1, pair2) => (pair1.Item1, pair1.Item2, pair2.Item1, pair2.Item2));
		}

		/// <summary>
		/// Splits the given IEnumerable into two parts based on given condition. The first part contains elements that satisfy the condition, the second one contains elements that don't satisfy it.
		/// Sum of counts of the two parts equals to count of the source. Order of elements is preserved.
		/// Time complexity is O(source.count)*time complexity of <paramref name="condition"/>.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="condition"></param>
		/// <returns></returns>
		public static (List<T> satisfy, List<T> dontSatisfy) SplitOn<T>(this IEnumerable<T> source, Func<T, bool> condition)
		{
			List<T> satisfy = new List<T>(),
				dontSatisfy = new List<T>();
			foreach (var item in source)
			{
				if (condition(item))
					satisfy.Add(item);
				else dontSatisfy.Add(item);
			}
			return (satisfy, dontSatisfy);
		}

		/// <summary>
		/// Returns true if the two numbers are closer to each other than 1e-10
		/// </summary>
		/// <param name="a"></param>
		/// <param name="b"></param>
		/// <returns></returns>
		public static bool AboutEqual(this double a, double b)
		{
			return Math.Abs(a - b) < 1e-10;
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
		public static CachedEnumerable<T> Cache<T>(this IEnumerable<T> enumerable)
		=> new CachedEnumerable<T>(enumerable);

		/// <summary>
		///		Prevents an enumerable from being enumerated twice without using
		///		a cache. Creating multiple enumerators is allowed but they must 
		///		be enumerated synchronously. Synchronously enumerating these
		///		uncached enumerables is supported. Eg: numbers.Zip(numbers.Select(),)
		///		For more details see CollectionsExtenstensions.LinkedCloneDemo();
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="enumerable"></param>
		/// <returns></returns>
		public static LinkedClone<T> Once<T>(this IEnumerable<T> enumerable)
		=> enumerable as LinkedClone<T> ?? new LinkedClone<T>(enumerable);

		/// <summary>
		/// Allows an enumerable to be enumerated exactly n-times.
		/// You can create n-enumerators from this enumerable.
		/// All elements are stored in a queue until last enumerator reads it.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="enumerable"></param>
		/// <returns></returns>
		public static IEnumerable<T> AsQueue<T>(this IEnumerable<T> enumerable, int nConsumers)
		{
			return new QueueEnumerable<T>(enumerable, nConsumers);
		}

		public static IEnumerable<T> WhereOther<T>(this IEnumerable<T> enumerable, IEnumerable<bool> predicate)
		{
			foreach (var (item, condition) in enumerable.Zip(predicate))
				if (condition)
					yield return item;
		}

		public static InteractiveEnumerable<T> AllowInserting<T>(this IEnumerable<T> enumerable)
		=> new InteractiveEnumerable<T>(enumerable);

		/// <summary>
		/// Returns elements from the collection that are located at specified indices. The returned elements are in the same order as the indices were.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static IEnumerable<T> ElementsAt<T>(this IList<T> source, IEnumerable<int> indices)
		{
			return indices.Select(x => source[x]);
		}

		/// <summary>
		/// Returns index of maximum element in the sequence. If the sequence is empty, it returns -1. If there are more maximal elements, it returns index of the first one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static int IndexOfMax<T>(this IEnumerable<T> source)
			where T : IComparable
		{
			IComparer<T> comparer = Comparer<T>.Default;
			using (var iterator = source.GetEnumerator())
			{
				if (!iterator.MoveNext())
				{
					return -1;
				}
				int maxIndex = 0;
				T maxElement = iterator.Current;
				int index = 0;
				while (iterator.MoveNext())
				{
					index++;
					T element = iterator.Current;
					if (comparer.Compare(element, maxElement) > 0)
					{
						maxElement = element;
						maxIndex = index;
					}
				}
				return maxIndex;
			}
		}

		/// <summary>
		/// Enumerates elements in specified part of a collection. If the requested range is out of bounds of the collection, it will be truncated. 
		/// (I.e. if <paramref name="startIndex"/> is less than zero, it will be replaced by zero.)
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="startIndex"></param>
		/// <param name="count"></param>
		/// <returns></returns>
		public static IEnumerable<T> TakeRange<T>(this IList<T> source, int startIndex, int count)
		{
			int start = startIndex >= 0 ? startIndex : 0;
			int end = startIndex + count < source.Count ? startIndex + count : source.Count;
			for (int i = start; i < end; i++)
			{
				yield return source[i];
			}
		}

		/// <summary>
		/// Returns index of minimum element in the sequence. If the sequence is empty, it returns -1. If there are more minimal elements, it returns index of the first one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static int IndexOfMin<T>(this IEnumerable<T> source)
			where T : IComparable
		{
			IComparer<T> comparer = Comparer<T>.Default;
			using (var iterator = source.GetEnumerator())
			{
				if (!iterator.MoveNext())
				{
					return -1;
				}
				int minIndex = 0;
				T minElement = iterator.Current;
				int index = 0;
				while (iterator.MoveNext())
				{
					index++;
					T element = iterator.Current;
					if (comparer.Compare(element, minElement) < 0)
					{
						minElement = element;
						minIndex = index;
					}
				}
				return minIndex;
			}
		}

		/// <summary>
		/// Returns indices of minimum and maximum elements in the sequence. If the sequence is empty, it returns -1. If there are more minimal or maximal elements, it returns indices of the first ones.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static (int minIndex, int maxIndex) IndexOfMinMax<T>(this IEnumerable<T> source)
			where T : IComparable
		{
			IComparer<T> comparer = Comparer<T>.Default;
			using (var iterator = source.GetEnumerator())
			{
				if (!iterator.MoveNext())
				{
					return (-1, -1);
				}
				int minIndex = 0, maxIndex = 0;
				T minElement = iterator.Current;
				T maxElement = iterator.Current;
				int index = 0;
				while (iterator.MoveNext())
				{
					index++;
					T element = iterator.Current;
					if (comparer.Compare(element, minElement) < 0)
					{
						minElement = element;
						minIndex = index;
					}
					if (comparer.Compare(element, maxElement) > 0)
					{
						maxElement = element;
						maxIndex = index;
					}
				}
				return (minIndex, maxIndex);
			}
		}

		/// <summary>
		/// Returns true if <paramref name="array"/> contains all elements in <paramref name="elements"/>.
		/// Passes once through the <paramref name="array"/> and once through the <paramref name="elements"/>.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <param name="elements"></param>
		/// <returns></returns>
		public static bool ContainsAll<T>(this T[] array, List<T> elements)
		{
			var notContained = elements.ToHashSet();
			foreach (var item in array)
			{
				notContained.Remove(item);
				if (notContained.Count == 0)
					return true;
			}
			return false;
		}

		/// <summary>
		/// Returns minimum element in the sequence according to given comparer. If the sequence is empty, it returns default. If there are more minimal elements, it returns the first one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static T ArgMin<T, Q>(this IEnumerable<T> source, Func<T, Q> selector)
			where Q : IComparable<Q>
		{
			IComparer<Q> comparer = Comparer<Q>.Default;
			using (var iterator = source.GetEnumerator())
			{
				if (!iterator.MoveNext())
				{
					return default;
				}
				int minIndex = 0;
				T minElement = iterator.Current;
				int index = 0;
				while (iterator.MoveNext())
				{
					index++;
					T element = iterator.Current;
					if (comparer.Compare(selector(element), selector(minElement)) < 0)
					{
						minElement = element;
						minIndex = index;
					}
				}
				return minElement;
			}
		}

		/// <summary>
		/// Returns maximum element in the sequence according to given comparer. If the sequence is empty, it returns default. If there are more maximal elements, it returns the first one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <typeparam name="Q"></typeparam>
		/// <param name="source"></param>
		/// <param name="comparationCriterion"></param>
		/// <returns></returns>
		public static T ArgMax<T, Q>(this IEnumerable<T> source, Func<T, Q> selector) where Q : IComparable<Q>
		{
			IComparer<Q> comparer = Comparer<Q>.Default;
			using (var iterator = source.GetEnumerator())
			{
				if (!iterator.MoveNext())
				{
					return default;
				}
				int maxIndex = 0;
				T maxElement = iterator.Current;
				int index = 0;
				while (iterator.MoveNext())
				{
					index++;
					T element = iterator.Current;
					if (comparer.Compare(selector(element), selector(maxElement)) > 0)
					{
						maxElement = element;
						maxIndex = index;
					}
				}
				return maxElement;
			}
		}

		/// <summary>
		/// Returns a minimal element from given sequence together with its index. If there are more minimal elements, it returns index of the first one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="sequence"></param>
		/// <returns></returns>
		public static (T element, int index) MinWithIndex<T>(this IEnumerable<T> sequence)
			where T : IComparable<T>
		{
			if (!sequence.Any())
				return (default, -1);

			T minElement = sequence.First();
			int minIndex = 0;
			int index = 0;
			foreach (var item in sequence.Skip(1))
			{
				index++;
				if (item.CompareTo(minElement) < 0)
				{
					minElement = item;
					minIndex = index;
				}
			}
			return (minElement, minIndex);
		}

		/// <summary>
		/// Returns a maximal element from given sequence together with its index. If there are more maximal elements, it returns index of the first one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="sequence"></param>
		/// <returns></returns>
		public static (T element, int index) MaxWithIndex<T>(this IEnumerable<T> sequence)
			where T : IComparable<T>
		{
			if (!sequence.Any())
				return (default, -1);

			T maxElement = sequence.First();
			int maxIndex = 0;
			int index = 0;
			foreach (var item in sequence.Skip(1))
			{
				index++;
				if (item.CompareTo(maxElement) > 0)
				{
					maxElement = item;
					maxIndex = index;
				}
			}
			return (maxElement, maxIndex);
		}

		/// <summary>
		/// Returns all minimal elements from the sequence. Will give the same result as source.Where(q => selector(q) == source.Min(t => selector(t))) but this will be faster.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <typeparam name="Q"></typeparam>
		/// <param name="source"></param>
		/// <param name="selector"></param>
		/// <returns></returns>
		public static List<T> MinElements<T, Q>(this IEnumerable<T> source, Func<T, Q> selector)
			where Q : IComparable<Q>
		{
			IComparer<Q> comparer = Comparer<Q>.Default;
			using (var iterator = source.GetEnumerator())
			{
				if (!iterator.MoveNext())
				{
					return default;
				}
				List<T> minElements = new List<T>() { iterator.Current };
				while (iterator.MoveNext())
				{
					T element = iterator.Current;
					var comaprisonResult = comparer.Compare(selector(element), selector(minElements.First()));
					if (comaprisonResult < 0)	//new smaller element found
					{
						minElements.Clear();
						minElements.Add(element);
					}
					if (comaprisonResult == 0)	//another minimal element found
					{
						minElements.Add(element);
					}
				}
				return minElements;
			}
		}

		/// <summary>
		/// Returns and enumerator that also has property "hasReachedEnd". Might be usefull in situations where you need to find out if "moveNext" has already returned false before without calling it.
		/// Should not be used to automatically replace the standard enumerator every time.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="collection"></param>
		/// <returns></returns>
		public static IntelligentEnumerator<T> GetIntelligentEnumerator<T>(this IEnumerable<T> collection)
		{
			return new IntelligentEnumerator<T>(collection.GetEnumerator());
		}

		/// <summary>
		/// Returns true if <paramref name="source"/> contains all elements from <paramref name="elements"/>. Should be faster than calling Contains multiple times.
		/// Requires time O(source.count + elements.count).
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="elements"></param>
		/// <returns></returns>
		public static bool ContainsAll<T>(this IList<T> source, IList<T> elements)
		{
			if (elements.Count == 0) return true;
			if (source.Count == 0) return false;

			var remaining = new HashSet<T>(elements);
			foreach (var item in source)
			{
				remaining.Remove(item);
				if (remaining.Count == 0)
					return true;
			}
			return false;
		}

		/*
		 * No longer nedded. This is now part of System.Linq
		 
		/// <summary>
		/// Returns a HashSet containing all unique elements in the given IEnumerable. Duplicated elements are present in the hashSet just once.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source)
		{
			HashSet<T> hashSet = new HashSet<T>();
			foreach (var item in source)
			{
				if (!hashSet.Contains(item))
					hashSet.Add(item);
			}
			return hashSet;
		}
		*/

		/// <summary>
		/// Returns the last <paramref name="n"/> elements from the IEnumerable. (In the same order as they appear in the <paramref name="source"/>. Goes through the <paramref name="source"/> two times!)
		/// </summary>
		/// <param name="source"></param>
		/// <param name="n"></param>
		/// <returns></returns>
		public static IEnumerable<T> TakeLastN<T>(this IEnumerable<T> source, int n)
		{
			int count = source.Count();
			return source.SkipWhile((t, index) => index < count - n);
		}

		/// <summary>
		/// Iterates through the indexable collection backwards. Doesn't modify the original.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static IEnumerable<T> Backwards<T>(this IList<T> source)
		{
			for (int i = source.Count - 1; i >= 0; i--)
			{
				yield return source[i];
			}
		}

		/// <summary>
		/// Strips the last <paramref name="n"/> elements from the IEnumerable. Only terates through the <paramref name="source"/> once.
		/// </summary>
		/// <param name="source"></param>
		/// <param name="n"></param>
		/// <returns></returns>
		public static IEnumerable<T> TakeAllExceptLastN<T>(this IEnumerable<T> source, int n)
		{
			LinkedList<T> currentElements = new LinkedList<T>();

			foreach (var item in source)
			{
				currentElements.AddLast(item);
				if (currentElements.Count > n)
				{
					var elementToReturn = currentElements.First.Value;
					currentElements.RemoveFirst();
					yield return elementToReturn;
				}
			}
		}

		/// <summary>
		/// Performs the given action on each element of the collection.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="action"></param>
		public static void Foreach<T>(this IEnumerable<T> source, Action<T> action)
		{
			foreach (var item in source)
			{
				action(item);
			}
		}

		/// <summary>
		/// Enumerates the given sequence from given start point. It will do the same as source.Skip(startIndex), but should be faster for lists.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="startIndex"></param>
		/// <returns></returns>
		public static IEnumerable<T> EnumerateFrom<T>(this List<T> source, int startIndex)
		{
			for (int i = startIndex; i < source.Count; i++)
			{
				yield return source[i];
			}
		}

		/// <summary>
		/// Enumerates the given sequence from given start point and performs selection on the result. It will do the same as source.Skip(startIndex).Select(selector), but should be faster for lists.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="startIndex"></param>
		/// <returns></returns>
		public static IEnumerable<R> EnumerateSelectFrom<T, R>(this List<T> source, int startIndex, Func<T, R> selector)
		{
			for (int i = startIndex; i < source.Count; i++)
			{
				yield return selector(source[i]);
			}
		}

		/// <summary>
		/// Zips two sequences together. Works also when length of the two sequences is not the same. Length of the result will be the same as the length of the longer sequences. 
		/// Once the shorter sequence runs out, this will be returning "default" values instead. I.e., for sequence first = { "a", "b", "c", "d" } and second = { "1", "2" }, this will return { ("a", "1"), ("b", "2"), ("c", null), ("d", null) }
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <typeparam name="Q"></typeparam>
		/// <param name="first"></param>
		/// <param name="second"></param>
		/// <returns></returns>
		public static IEnumerable<(T, Q)> ZipEnumerablesWithDifferentSizes<T, Q>(this IEnumerable<T> first, IEnumerable<Q> second)
		{
			var firstEnumerator = first.GetIntelligentEnumerator();
			var secondEnumerator = second.GetIntelligentEnumerator();

			firstEnumerator.MoveNext(); //moves to the first element
			secondEnumerator.MoveNext();

			while(!firstEnumerator.HasReachedEnd || !secondEnumerator.HasReachedEnd)
			{
				T firstVal = default(T);
				Q secondVal = default(Q);

				if (!firstEnumerator.HasReachedEnd)
				{
					firstVal = firstEnumerator.Current;
					firstEnumerator.MoveNext();
				}

				if (!secondEnumerator.HasReachedEnd)
				{
					secondVal = secondEnumerator.Current;
					secondEnumerator.MoveNext();
				}

				yield return (firstVal, secondVal);
			}

		}

		public static IEnumerable<(A,B,C)> Zip<A,B,C>(this IEnumerable<A> first, IEnumerable<B> second, IEnumerable<C> third)
		{
			return first.Zip(second).Zip(third).Select(q => (q.Item1.Item1, q.Item1.Item2, q.Item2));
		}

		public static IEnumerable<(A, B, C, D)> Zip<A, B, C, D>(this IEnumerable<A> first, IEnumerable<B> second, IEnumerable<C> third, IEnumerable<D> fourth)
		{
			return first.Zip(second).Zip(third).Zip(fourth).Select(q => (q.Item1.Item1.Item1, q.Item1.Item1.Item2, q.Item1.Item2, q.Item2));
		}

		/// <summary>
		/// Takes sequence of sequences and returns elements successively from all of them one by one.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static IEnumerable<T> InterleaveSequences<T>(this IEnumerable<IEnumerable<T>> source)
		{
			var enumerators = source.Select(q => q.GetIntelligentEnumerator()).ToList();

			enumerators.Foreach(e => e.MoveNext()); //moves to the first element
			int i = 0;
			while (enumerators.Count() > 0)
			{
				if (enumerators[i].HasReachedEnd)
				{
					enumerators.RemoveAt(i);
					if (enumerators.Count == 0)
						yield break;
					i = i % enumerators.Count;
					continue;
				}
				var val = enumerators[i].Current;
				yield return val;
				enumerators[i].MoveNext();
				i = (i + 1) % enumerators.Count;
			}
		}

		/// <summary>
		/// Returns Cartesian product of the <paramref name="source"/> with itself, i.e. for source = {A, B, C}, this return {(A,A),(A,B),(A,C),(B,A),(B,B),(B,C),(C,A),(C,B),(C,C)}. 
		/// If <paramref name="ignoreDiagonal"/> is set to true, items {(A,A),(B,B),(C,C)} are not returned.
		/// If <paramref name="unorderedPairsOnly"/> is set to true, then (B,A) will not be returned if (A,B) was already returned earlier.
		/// E.g. if both params are set to true, on the previous example it will just return {(A,B),(A,C),(B,C)}. 
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="unorderedPairsOnly"></param>
		/// <param name="ignoreDiagonal"></param>
		/// <returns></returns>
		public static IEnumerable<(T, T)> EnumerateAllPairs<T>(this IList<T> source, bool unorderedPairsOnly = true, bool ignoreDiagonal = true)
		{
			for (int i = 0; i < source.Count; i++)
			{
				for (int j = (unorderedPairsOnly ? i : 0); j < source.Count; j++)
				{
					if (ignoreDiagonal && i == j)
						continue;
					yield return (source[i], source[j]);
				}
			}
		}

#region Actions

		/// <summary>
		/// Performes given action on all elements of the list. The action can also access index of the element that it works with.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="action"></param>
		public static void ForEach<T>(this IList<T> source, Action<int, T> action)
		{
			for (int i = 0; i < source.Count; i++)
			{
				action(i, source[i]);
			}
		}

		/// <summary>
		/// Performs a given action on all elements of a 2D array. The element as well as its indices can be parameters of the action.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name=""></param>
		public static void For2D<T>(this T[,] source, Action<int, int, T> action)
		{
			for (int i = 0; i < source.GetLength(0); i++)
			{
				for (int j = 0; j < source.GetLength(1); j++)
				{
					action(i, j, source[i, j]);
				}
			}
		}

#endregion
		/// <summary>
		/// Returns the second largest value in the given collection. It doesn't matter how many times the largest element is present in the collection.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static T GetSecondLargest<T>(this IEnumerable<T> source)
			where T : IComparable<T>
		{
			T first, second;

			first = second = default;
			foreach (var item in source)
			{
				// If current element is smaller than 
				// first then update both first and second
				if (item.CompareTo(first) > 0)
				{
					second = first;
					first = item;
				}

				// If current element is in between first  
				// and second then update second 
				else if (item.CompareTo(second) > 0 && item.CompareTo(first) < 0)
					second = item;
			}

			throw new NotImplementedException("Following line was there but doesn't compile.");
			//if (second == default) return first;
			//return second;
		}

		/// <summary>
		/// Adds several items to the hashset.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="toAdd"></param>
		public static void AddRange<T>(this HashSet<T> source, IEnumerable<T> toAdd)
		{
			foreach (var item in toAdd)
			{
				source.Add(item);
			}
		}

		public static S[] Map<T, S>(this IList<T> array, Func<T, int, S> func)
		{
			var res = new S[array.Count];
			for (int i = 0; i < array.Count; i++)
				res[i] = func(array[i], i);
			return res;
		}

		public static S[,] Map<T, S>(this T[,] array, Func<T, S> func)
		{
			var res = new S[array.GetLength(0), array.GetLength(1)];
			for (int i = 0; i < array.GetLength(0); i++)
				for (int j = 0; j < array.GetLength(1); j++)
					res[i,j] = func(array[i,j]);
			return res;
		}

#region Reshaping

		/// <summary>
		/// Flattens the matrix into an array by reading it line-by-line. Doesn't modify the original.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="matrix"></param>
		/// <returns></returns>
		public static T[] Flatten<T>(this T[,] matrix)
		{
			T[] result = new T[matrix.GetLength(0) * matrix.GetLength(1)];
			int resIndex = 0;
			for (int i = 0; i < matrix.GetLength(0); i++)
			{
				for (int j = 0; j < matrix.GetLength(1); j++)
				{
					result[resIndex] = matrix[i, j];
					resIndex++;
				}
			}
			return result;
		}

		/// <summary>
		/// Returns a transposition of the given matrix. Doesn't modify the original.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="matrix"></param>
		/// <returns></returns>
		public static T[,] Transpose<T>(this T[,] matrix)
		{
			T[,] result = new T[matrix.GetLength(1), matrix.GetLength(0)];
			for (int i = 0; i < result.GetLength(0); i++)
			{
				for (int j = 0; j < result.GetLength(1); j++)
				{
					result[i, j] = matrix[j, i];
				}
			}
			return result;
		}

		/// <summary>
		/// Returns a transposition of the given vector. Doesn't modify the original.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="matrix"></param>
		/// <returns></returns>
		public static T[,] Transpose<T>(this T[] vector)
		{
			T[,] result = new T[vector.Length, 1];
			for (int i = 0; i < result.GetLength(0); i++)
			{
				result[i, 0] = vector[i];
			}
			return result;
		}

		/// <summary>
		/// Reshapes the given array to a 2D matrix with given width. If the length of the array is not divisible by the new width, part of the last row of the matrix will be filled with zeros.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <param name="newWidth"></param>
		/// <returns></returns>
		public static T[,] Reshape<T>(this T[] array, int newWidth)
		{
			int newHeigth = (array.Length % newWidth == 0 ? array.Length / newWidth : array.Length / newWidth + 1);
			T[,] matrix = new T[newHeigth, newWidth];
			int originalArrayIndex = 0;
			//Parallel.For(0, newHeigth, i =>
			for (int i = 0; i < newHeigth; i++)
			{
				for (int j = 0; j < newWidth; j++)
				{
					if (originalArrayIndex >= array.Length)
						matrix[i, j] = default;
					else matrix[i, j] = array[originalArrayIndex++];
				}
			}
			//);
			return matrix;
		}

		/// <summary>
		/// Reshapes the given array to a 2D matrix with given width. If the length of the array is not divisible by the new width, part of the last row of the matrix will be filled with zeros.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <param name="newWidth">The new width of the array</param>
		/// <param name="newHeigth">New height of the array. If it is set too small, some elements of the input array will be left out, if it is set too large, new rows with default values will be appended to the resulting array</param>
		/// <returns></returns>
		public static T[,] Reshape<T>(this T[,] array, int newWidth, int newHeigth)
		//	where T  :IEquatable<T>
		{
			T[,] result = new T[newHeigth, newWidth];
			Parallel.For(0, newHeigth, i =>
			//for (int i = 0; i < newHeigth; i++)
			{
				for (int j = 0; j < newWidth; j++)
				{
					var originalCoords = GetReshapedCoordinates(newWidth, newHeigth, array.GetLength(1), array.GetLength(0), i, j);
					if (originalCoords.x < array.GetLength(0) && originalCoords.y < array.GetLength(1))
						result[i, j] = array[originalCoords.x, originalCoords.y];
					else result[i, j] = default;
				}
			}
			);

			//System.Diagnostics.Debug.Assert(areArrayEqual(result, array.Reshape2(newWidth, newHeigth)));
			return result;
		}


		/// <summary>
		/// Reshapes the given array to a 2D matrix with given width. If the length of the array is not divisible by the new width, part of the last row of the matrix will be filled by zeros.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <param name="newWidth">The new width of the array</param>
		/// <param name="newHeigth">New height of the array. If it is set too small, some elements of the input array will be left out, if it is set too large, new rows with default values will be appended to the resulting array</param>
		/// <returns></returns>
		private static T[,] Reshape2<T>(this T[,] array, int newWidth, int newHeigth)
		{
			//this is very inefficient. Just for testing purposes.

			var reshaped = array.Flatten().Reshape(newWidth);
			T[,] result = new T[newHeigth, newWidth];
			Parallel.For(0, newHeigth, i =>
			//for (int i = 0; i < newHeigth; i++)
			{
				for (int j = 0; j < newWidth; j++)
				{
					if (i < reshaped.GetLength(0) && j < reshaped.GetLength(1))
						result[i, j] = reshaped[i, j];
					else result[i, j] = default;
				}
			}
			);
			return result;
		}

		/// <summary>
		/// Returns coordinates that an element would have in the new, reshaped array. I.e. if there is an array T[,] with dimensions [originalWidth, originalHeight] 
		/// that has some element at [elementOriginalPositionX, elementOriginalPositionY], then if we called Reshape(newWidth, newHeigth) on that array a new array with the same elements would be produced 
		/// and this method returns position of the original element in the new array.
		/// </summary>
		/// <param name="originalWidth"></param>
		/// <param name="originalHeight"></param>
		/// <param name="newWidth"></param>
		/// <param name="newHeigth"></param>
		/// <param name="elementOriginalPositionX"></param>
		/// <param name="elementOriginalPositionY"></param>
		/// <returns></returns>
		public static (int x, int y) GetReshapedCoordinates(int originalWidth, int originalHeight, int newWidth, int newHeigth, int elementOriginalPositionX, int elementOriginalPositionY)
		{
			int flattCoord = elementOriginalPositionX * originalWidth + elementOriginalPositionY;
			return (flattCoord / newWidth, flattCoord % newWidth);
		}


#endregion
		/// <summary>
		/// Returns the transformed to a colelction of rows. Doesn't modify the original.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <returns></returns>
		public static IEnumerable<T[]> GetRows<T>(this T[,] array)
		{
			for (int i = 0; i < array.GetLength(0); i++)
			{
				T[] row = new T[array.GetLength(1)];
				for (int j = 0; j < row.Length; j++)
				{
					row[j] = array[i, j];
				}
				yield return row;
			}
		}

#region Equality comparers

		public static bool AreArraysEqual<T>(T[] array1, T[] array2)
			where T : IEquatable<T>
		{
			if (array1.Length != array2.Length)
				return false;
			for (int i = 0; i < array1.GetLength(0); i++)
			{
				if (!array1[i].Equals(array2[i]))
				{
					return false;
				}
			}
			return true;
		}

		public static bool AreArraysEqual<T>(T[,] array1, T[,] array2)
			where T : IEquatable<T>
		{
			if (array1.GetLength(0) != array2.GetLength(0) || array1.GetLength(1) != array2.GetLength(1))
				return false;
			for (int i = 0; i < array1.GetLength(0); i++)
			{
				for (int j = 0; j < array1.GetLength(1); j++)
				{
					if (!array1[i, j].Equals(array2[i, j]))
					{
						return false;
					}
				}
			}
			return true;
		}

		public static bool ListEquals<T>(this List<T> array1, List<T> otherArray)
		{
			if (array1.Count != otherArray.Count)
				return false;
			else
				for (int i = 0; i < array1.Count; i++)
					if (!array1[i].Equals(otherArray[i]))
						return false;
			return true;
		}

		//TODO possible duplicity
		public static bool ArrayEquals<T>(this T[] array1, T[] otherArray)
		{
			if (array1.Length != otherArray.Length)
				return false;
			else
				for (int i = 0; i < array1.Length; i++)
					if (!array1[i].Equals(otherArray[i]))
						return false;
			return true;
		}

		public static bool ByteArrayEquals(byte[] obj1, byte[] obj2)
		{
			if (obj1.Length != obj2.Length)
				return false;
			for (int i = 0; i < obj1.Length; i++)
			{
				if (obj1[i] != obj2[i])
					return false;
			}
			return true;
		}

		#endregion

		/// <summary>
		///		Map on a 2D array with indices selector
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <typeparam name="S"></typeparam>
		/// <param name="array"></param>
		/// <param name="func"></param>
		/// <returns></returns>
		public static S[,] Map<T, S>(this T[,] array, Func<T, int, int, S> func)
		{
			var res = new S[array.GetLength(0), array.GetLength(1)];
			for (int i = 0; i < array.GetLength(0); i++)
				for (int j = 0; j < array.GetLength(1); j++)
					res[i, j] = func(array[i, j], i, j);
			return res;
		}

		public static int Product(this IEnumerable<int> numbers)
		{
			return numbers.Aggregate(1, (acc, number) => acc * number);
		}

		/// <summary>
		/// Returns product of all elements in the given IEnumerable
		/// </summary>
		/// <param name="numbers"></param>
		/// <returns></returns>
		public static double Product(this IEnumerable<double> numbers)
		{
			return numbers.Aggregate(1d, (acc, number) => acc * number);
		}

		/// <summary>
		/// Fixes a dimension given by <paramref name="dimension"/> on a value given by <paramref name="fixedValue"/> and returns the resulting cut as an array that has one less dimensions than the original.
		/// E.g. for a 2x2 array G = [[10, 20], [30, 40]] the method produces: G.Projection(0, 0) = [10, 20]; G.Projection(0, 1) = [30, 40]; G.Projection(1, 0) = [10, 30]; G.Projection(1, 1) = [20, 40];
		/// Doesn't modify the original.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="matrix"></param>
		/// <param name="dimension"></param>
		/// <param name="fixedValue"></param>
		/// <returns></returns>
		public static T[] Projection<T>(this T[,] matrix, int dimension, int fixedValue)
		{
			T[] result = new T[(dimension == 0 ? matrix.GetLength(1) : matrix.GetLength(0))];
			for (int i = 0; i < result.Length; i++)
			{
				if (dimension == 0)
					result[i] = matrix[fixedValue, i];
				else
					result[i] = matrix[i, fixedValue];
			}
			return result;
		}

		/// <summary>
		/// Concatenates several arrays of the same size together into a single array. Arrays can be concatenated either horizontally (left to right) if <paramref name="concatVertically"/> is true, or vertically (top to bottom) is it is set to false.
		/// Doesn't modify the original arrays.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="arrays"></param>
		/// <param name="concatVertically"></param>
		/// <returns></returns>
		public static T[,] ConcatArrays<T>(IList<T[,]> arrays, bool concatVertically)
		{
			int singleArraySizeX = arrays.First().GetLength(0);
			int singleArraySizeY = arrays.First().GetLength(1);

			T[,] result;
			if (concatVertically)
				result = new T[singleArraySizeX, arrays.Count * singleArraySizeY];
			else
				result = new T[arrays.Count * singleArraySizeX, singleArraySizeY];

			int offsetX = 0, offsetY = 0;
			for (int c = 0; c < arrays.Count; c++)
			{
				for (int i = 0; i < singleArraySizeX; i++)
				{
					for (int j = 0; j < singleArraySizeY; j++)
					{
						result[offsetX + i, offsetY + j] = arrays[c][i, j];
					}
				}
				if (concatVertically)
					offsetY += singleArraySizeY;
				else offsetX += singleArraySizeX;
			}
			return result;
		}

		public static T GetOrDefault<T>(this List<T> array, int i, T defaultValue)
		{
			if (i < 0 || i >= array.Count) return defaultValue;
			return array[i];
		}

		/// <summary>
		/// Executes given action for all values starting from zero (inclusive) and ending with <paramref name="count"/> (exclusive).
		/// Same as for-loop. Returns results of all actions.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="count"></param>
		/// <param name="action"></param>
		/// <returns></returns>
		public static IEnumerable<T> ForAll<T>(this int count, Func<T> action)
		{
			return Enumerable.Range(0, count).Select(x => action());
		}

		/// <summary>
		/// Executes given action for all values starting from zero (inclusive) and ending with <paramref name="count"/> (exclusive).
		/// Same as for-loop. Returns results of all actions.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="count"></param>
		/// <param name="action"></param>
		/// <returns></returns>
		public static IEnumerable<T> ForAll<T>(this int count, Func<int, T> action)
		{
			return Enumerable.Range(0, count).Select(x => action(x));
		}

		/// <summary>
		/// Takes a list of lists and a collection of values with the same count as the number of lists. 
		/// This method adds i-th value from <paramref name="newElements"/> to i-th list in <paramref name="source"/>.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="newElements"></param>
		public static void AddToEach<T>(this List<List<T>> source, IList<T> newElements)
		{
			if (newElements.Count != source.Count)
				throw new ArgumentException();
			Parallel.For(0, newElements.Count, i =>
			 {
				 source[i].Add(newElements[i]);
			 });
		}

		/// <summary>
		///		Finds the index of specified element in sorted list or index
		///		of the first smaller element
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="list"></param>
		/// <param name="item"></param>
		/// <returns>Returns the index of the last element which is smaller or
		/// equal to specified item. The return value is -1 if all ements of the
		/// list are greater than specified item.</returns>
		/// <exception cref="T:System.InvalidOperationException">
		/// The default comparer System.Collections.Generic.Comparer`1.Default
		/// cannot find an implementation of the System.IComparable`1 generic 
		/// interface or the System.IComparable interface for type T.
		/// </exception>
		public static int ExactOrSmaller<T>(this List<T> list, T item)
		{
			var res = list.BinarySearch(item);
			if (res >= 0) return res;
			return -res - 2;
		}

		public static int ExactOrClosest<T>(this List<T> list, T item)
		{
			var res = list.BinarySearch(item);
			if (res >= 0) return res;
			var index = -res - 2;
			if (index >= 0) return index;
			return index + 1; 
		}

		public static int ExactOrGreater<T>(this List<T> list, T item)
		{
			var res = list.BinarySearch(item);
			if (res >= 0) return res;
			return -res - 1;
		}

		public static IEnumerable<T> WhereInRange<T>(this IEnumerable<T> items, T min, T max)
			where T : IComparable<T>
		=> items.Where(item => item.CompareTo(min) >= 0 && item.CompareTo(max) <= 0);

		public static IEnumerable<T> AssertOrderBy<T,Key>(this IEnumerable<T> items, Func<T, Key> selector)
			where Key : IComparable<Key>
		{
			Key prevKey = default(Key);
			bool first = true;
			foreach (var item in items)
			{
				Key newKey = selector(item);
				if (first)
					first = false;
				else
					if (prevKey.CompareTo(newKey) > 0)
					{ 
						throw new ArgumentException("Input enumerable is required to be sorted.");
					}
				prevKey = newKey;
				yield return item;
			}
		}

		/// <summary>
		/// Creates a histogram of values stored in the dictionary. In the result, result[v] = "number of occurences of v as value in the original dictionary". 
		/// </summary>
		/// <typeparam name="K"></typeparam>
		/// <typeparam name="V"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static Dictionary<V, int> ValueHistogram<K, V>(this Dictionary<K, V> source)
		{
			Dictionary<V, int> result = new Dictionary<V, int>();

			foreach (var item in source)
			{
				result.AddModify(item.Value, 1, (a, b) => a + b);
			}
			return result;
		}

		/// <summary>
		/// Applies the given mapping on all values in the dictionary and returns the resulting dictionary. The original collection is not modified. Modified values are stored in the new dictionary with the same keys they originally had.
		/// </summary>
		/// <typeparam name="K"></typeparam>
		/// <typeparam name="V1"></typeparam>
		/// <typeparam name="V2"></typeparam>
		/// <param name="source"></param>
		/// <param name="mapping"></param>
		/// <returns></returns>
		public static Dictionary<K, V2> MapValues<K,V1, V2>(this Dictionary<K, V1> source, Func<V1, V2> mapping)
		{
			Dictionary<K, V2> result = source.Select(q => (q.Key, mapping(q.Value))).ToDictionary(q => q.Key, q => q.Item2);
			return result;
		}

		/// <summary>
		/// Normalizes given weights to have a sum of 1, interprets them as probabilities and draws an index from [0, <paramref name="weights"/>.Count - 1] randomly with those probabilities. 
		/// I.e. if <paramref name="weights"/>[1] = 2 * <paramref name="weights"/>[2] then number 1 will be returned twice as often as number 2 by this method.
		/// All elements of <paramref name="weights"/> must be non negative and at least one of them must be positive. Elements whose value is 0 will never be selected.
		/// </summary>
		/// <param name="weights"></param>
		/// <returns></returns>
		public static int RouletteWheelSelection(this List<double> weights, Random r)
		{
			var sum = weights.Sum();
			var ordered = weights.Select((val, i) => (val, i)).OrderByDescending(q => q.val);
			var rand = r.NextDouble() * sum;
			double cumulative = 0;
			foreach (var item in ordered)
			{
				cumulative += item.val;
				if (rand <= cumulative)
					return item.i;
			}
			throw new Exception();
		}

		/// <summary>
		///		This method returns enumerable containing the same elements as innerEnumerable.
		///		In release mode InnerEnumerable is enumerated as soon as possible (in other thread)
		///		The resulting enumerable can enumerate items slower.
		///		Optioonaly one can specify the finished action. Which is started as soon as inner enumerable reached its end.
		///		Consumer can take the items of outer enumerable later.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="innerEnumerable"></param>
		/// <param name="finishedAction"></param>
		/// <returns></returns>
		public static IEnumerable<T> Prefetch<T>(this IEnumerable<T> innerEnumerable, Action<IList<T>> finishedAction = null)
		{
#if DEBUG
			//var res = innerEnumerable.ToArray();
			var res = new List<T>();
			foreach (var item in innerEnumerable)
			{
				res.Add(item);
				yield return item;
			}
			if (finishedAction != null)
				finishedAction(res);
#else
			/*var res = innerEnumerable.ToArray();
			finishedAction(res);
			return res;*/
			Exception exception = null;
			using (BlockingCollection<T> bc = new BlockingCollection<T>())
			{
				using (Task t1 = Task.Factory.StartNew(() =>
				{
					List<T> list = new List<T>();
					try
					{
						foreach (var item in innerEnumerable)
						{
							bc.Add(item);
							list.Add(item);
						}
						finishedAction(list);
					}
					catch (Exception e)
					{
						exception = e;
					}
					bc.CompleteAdding();
				}))
				{
					foreach (var item in bc.GetConsumingEnumerable())
					{
						yield return item;
					}
					t1.Wait();
					if (exception != null) throw exception;
				}
			}
#endif
		}

		/// <summary>
		/// Concatenates all values in the given IEnumerable to a single string. Values are separated by <paramref name="delimiter"/>.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="delimiter"></param>
		/// <returns></returns>
		public static string ToStringValues<T>(this IEnumerable<T> source, string delimiter = ",")
		{
			return string.Join(delimiter, source.Select(q => q.ToString()));
		}

		public static IEnumerable<S> Transform<T, S, Seed>(this IEnumerable<T> sequence, Seed seed, Func<T, Seed, (Seed, S)> func)
		{
			foreach (var item in sequence)
			{
				S res;
				(seed, res) = func(item, seed);
				yield return res;
			}
		}

		private static async Task<T> GetTaskComponent<T>(this Task<List<T>> task, int index)
		{
			return (await task)[index];
		}

		public static Task<T>[] WaitSeparately<T>(this Task<List<T>> task, int count)
		{
			return count.Array(i => task.GetTaskComponent(i));
		}

		/// <summary>
		///		Enumerates specified enumerable sooner than it is used.
		///		Typical use is with input enumerable generating tasks. 
		///		Default behavior of task object is that the created task is also started.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="tasks"></param>
		/// <param name="lookAhead">Number of unncececcarily consumed items stored in a queue</param>
		/// <returns></returns>
		public static IEnumerable<T> LookAhead<T>(this IEnumerable<T> tasks, int lookAhead)
		{
			if (lookAhead == 0)
				throw new NotImplementedException(); //return tasks;
			if (lookAhead < 0) throw new ArgumentException();
			var taskQueue = new T[lookAhead];
			int nSaved = 0;
			int nReturned = 0;
			foreach (var task in tasks)
			{
				if (nSaved >= lookAhead)
					yield return taskQueue[nReturned++ % lookAhead];
				taskQueue[nSaved++ % lookAhead] = task;
			}
			while (nReturned < nSaved)
				yield return taskQueue[nReturned++ % lookAhead];
		}

		public static IEnumerable<T> Switch<T>(this IEnumerable<int> indexes, params IEnumerable<T>[] enumerables)
		{
			var enumerators = enumerables.Map(enumerable => enumerable.GetEnumerator());
			foreach (int index in indexes)
			{
				if (!enumerators[index].MoveNext())
					throw new ArgumentException();
				yield return enumerators[index].Current;
			}
			foreach (var enumerator in enumerators)
			{
				if (enumerator.MoveNext())
					throw new ArgumentException();
			}
		}
	}
}
