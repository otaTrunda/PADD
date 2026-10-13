using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace UtilsNetStandard.ExtensionMethods
{
	public static class CollectionExtensions {

		/// <summary>
		/// Gets the minimal and maximal value in the array.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <returns></returns>
		public static (T min, T max) GetValuesRange<T>(this T[] array)
			where T : IComparable
		{
			if (array.Length == 0)
				throw new ArgumentException();
			T min = array[0];
			T max = array[0];
			for (int i = 1; i < array.Length; i++)
			{
				if (array[i].CompareTo(min) < 0)
					min = array[i];
				if (array[i].CompareTo(max) > 0)
					max = array[i];
			}
			return (min, max);
		}

		/// <summary>
		/// Gets the minimal and maximal value in the array.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <returns></returns>
		public static (T min, T max) GetValuesRange<T>(this T[,] array)
			where T : IComparable
		{
			if (array.Length == 0)
				throw new ArgumentException();
			T min = array[0, 0];
			T max = array[0, 0];
			for (int i = 0; i < array.GetLength(0); i++)
			{
				for (int j = 0; j < array.GetLength(1); j++)
				{
					if (array[i, j].CompareTo(min) < 0)
						min = array[i, j];
					if (array[i, j].CompareTo(max) > 0)
						max = array[i, j];
				}
			}
			return (min, max);
		}

		/// <summary>
		/// Returns min and max values from given sequence using only a single pass.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static (T min, T max) GetMinMax<T>(this IEnumerable<T> source)
			where T : IComparable
		{
			if (!source.Any())
				return (default(T), default(T));
			T min = source.First();
			T max = source.First();
			foreach (var item in source)
			{
				if (item.CompareTo(min) < 0)
					min = item;
				if (item.CompareTo(max) > 0)
					max = item;
			}
			return (min, max);
		}

		/// <summary>
		/// Returns min and max values from given list using only a single pass.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static (Q min, Q max) GetMinMax<T, Q>(this IList<T> source, Func<T, Q> minSelector, Func<T, Q> maxSelector)
			where Q : IComparable
		{
			if (source.Count == 0)
				return (default, default);
			Q min = minSelector(source[0]);
			Q max = maxSelector(source[0]);
			for (int i = 1; i < source.Count; i++)
			{
				var minCandidate = minSelector(source[i]);
				var maxCandidate = maxSelector(source[i]);
				if (minCandidate.CompareTo(min) < 0)
					min = minCandidate;
				if (maxCandidate.CompareTo(max) > 0)
					max = maxCandidate;
			}
			return (min, max);
		}

		/// <summary>
		/// Normalizes the given data such that they have zero mean and unit stdDev. Returns those normalized data (doesn't modify the source).
		/// </summary>
		/// <param name="source"></param>
		/// <returns></returns>
		public static List<double> NormalizeToUnit(this List<double> source)
		{
			var average = source.Average();
			var stdDev = source.StdDev(average);
			if (stdDev == 0)
				stdDev = 1;

			var newVals = source.Select(v => (v - average) / stdDev + 1).ToList();
			return newVals;
		}

		/// <summary>
		/// Clasical Select with possibility of cancelation.
		/// </summary>
		/// <typeparam name="Q"></typeparam>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="selector"></param>
		/// <param name="token"></param>
		/// <returns></returns>
		public static IEnumerable<Q> SelectWithCancelation<Q, T>(this IEnumerable<T> source, Func<T, Q> selector, System.Threading.CancellationToken token)
		{
			foreach (var item in source)
			{
				token.ThrowIfCancellationRequested();
				yield return selector(item);
			}
		}

		/// <summary>
		/// Normalizes the given data such that they have zero mean and unit stdDev. Returns those normalized data (doesn't modify the source).
		/// </summary>
		/// <param name="source"></param>
		/// <returns></returns>
		public static double[] Normalize(this IList<double> source)
		{
			var average = source.Average();
			var stdDev = source.StdDev(average);
			if (stdDev == 0)
				stdDev = 1;

			var newVals = source.Map(v => (v - average) / stdDev);
			return newVals;
		}

		public static S[] Map<T, S>(this IList<T> array, Func<T, S> func)
		{
			var res = new S[array.Count];
			for (int i = 0; i < array.Count; i++)
				res[i] = func(array[i]);
			return res;
		}

		/// <summary>
		/// Returns min and max values from given list using only a single pass.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static (T min, T max) GetMinMax<T, Q>(this IList<Q> source, Func<Q, T> selector)
			where T : IComparable
		{
			if (source.Count == 0)
				return (default, default);
			T min = selector(source[0]);
			T max = selector(source[0]);
			for (int i = 1; i < source.Count; i++)
			{
				var val = selector(source[i]);
				if (val.CompareTo(min) < 0)
					min = val;
				if (val.CompareTo(max) > 0)
					max = val;
			}
			return (min, max);
		}

		/// <summary>
		/// Creates an IEnumberable containing a single element
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="obj"></param>
		/// <returns></returns>
		public static IEnumerable<T> Yield<T>(this T obj)
		{
			yield return obj;
		}

		#region Statistics

		/// <summary>
		/// Returns a standard deviation of given data.
		/// </summary>
		/// <param name="source"></param>
		/// <returns></returns>
		public static double StdDev(this List<double> source)
		{
			if (source.Count == 0 || source.Count == 1)
				return 0;

			double mean = source.Average();
			double sum = 0;
			foreach (var item in source)
			{
				sum += Math.Pow(item - mean, 2);
			}
			sum /= (source.Count - 1);
			return Math.Sqrt(sum);
		}

		/// <summary>
		/// Returns a standard deviation of given data.
		/// </summary>
		/// <param name="source"></param>
		/// <returns></returns>
		public static double StdDev(this IList<double> source, double mean)
		{
			if (source.Count == 0 || source.Count == 1)
				return 0;

			double sum = 0;
			foreach (var item in source)
			{
				sum += Math.Pow(item - mean, 2);
			}
			sum /= (source.Count - 1);
			return Math.Sqrt(sum);
		}

		#endregion

		#region Dictionary extensions

		/// <summary>
		/// If <paramref name="key"/> is not present in the dictionary then it is added with value <paramref name="newValue"/>.
		/// If it was already present then its value will be modified using <paramref name="modificator"/>. The <paramref name="modificator"/> function will be called with arguments (current value, <paramref name="newValue"/>) 
		/// and the result of this call will be stored with key <paramref name="key"/>.
		/// Returns true if something was added, i.e. if size of the dictioanry changed after calling this method.
		/// </summary>
		/// <typeparam name="K"></typeparam>
		/// <typeparam name="V"></typeparam>
		/// <param name="source"></param>
		/// <param name="key"></param>
		/// <param name="newValue"></param>
		/// <param name="modificator"></param>
		/// <returns>Returns true if something was added, i.e. if size of the dictionary changed after calling this method.</returns>
		public static bool AddModify<K, V>(this Dictionary<K, V> source, K key, V newValue, Func<V, V, V> modificator)
		{
			if (!source.ContainsKey(key))
			{
				source.Add(key, newValue);
				return true;
			}

			var newVal = modificator(source[key], newValue);
			source[key] = newVal;
			return false;
		}
		#endregion

		/// <summary>
		/// Returns histogram of values stored in the collection, i.e. a dictionary where each value is assigned a value of how many times did it appear in the collection.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <returns></returns>
		public static Dictionary<T, int> HistogramOfValues<T>(this IEnumerable<T> source)
		{
			Dictionary<T, int> result = new Dictionary<T, int>();

			foreach (var item in source)
			{
				result.AddModify(item, 1, (a, b) => a + b);
			}
			return result;
		}

		/// <summary>
		/// Zips two sequences of the same length, producing a single sequence that contains pairs of elements.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <typeparam name="Q"></typeparam>
		/// <param name="source"></param>
		/// <param name="target"></param>
		/// <returns></returns>
		public static IEnumerable<(T, Q)> Zip<T, Q>(this IEnumerable<T> source, IEnumerable<Q> target)
		{
			return source.Zip(target, (s, t) => (s, t));
		}

		/// <summary>
		///		Warning do not ever change this method.
		///		It is not even possible to reimplement ToBytes and ToDoubles simultaneously.
		///		MLEngineDbManager in Ai4LabLibraries has its own copy of method ToDoubles
		///		and does not use the one bellow.
		/// </summary>
		/// <param name="values"></param>
		/// <returns></returns>
		public static byte[] ToBytes(this IEnumerable<double> values)
		{
			return values.SelectMany(value => BitConverter.GetBytes(value)).ToArray();
		}

		public static double[] ToDoubles(this byte[] bytes)
		{
			if (bytes.Length % sizeof(double) != 0)
				throw new ArgumentException();
			return Enumerable.Range(0, bytes.Length / sizeof(double))
				.Select(offset => BitConverter.ToDouble(bytes, offset * sizeof(double)))
				.ToArray();
		}

		public static IEnumerable<(U, T, S)> Pair<U, T, S>(this (IEnumerable<U>, IEnumerable<T>, IEnumerable<S>) tuple)
		=> tuple.Item1.Zip(tuple.Item2).Zip(tuple.Item3, (pair, s) => (pair.Item1, pair.Item2, s));

		public static T GetElemFromConstantSequence<T>(this IEnumerable<T> sequence)
		{
			T uniqueElem = default;
			bool firstIteration = true;
			foreach (var item in sequence)
			{
				if (firstIteration)
				{
					uniqueElem = item;
					firstIteration = false;
				}
				else
				{ 
					if (!item.Equals(uniqueElem))
						throw new ArgumentException("The sequence was supposed to be constant.");
				}
			}
			if (firstIteration) throw new ArgumentException();
			return uniqueElem;
		}
	}
}
