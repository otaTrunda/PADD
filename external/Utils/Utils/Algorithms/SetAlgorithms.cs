using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils.Algorithms
{
	public class SetAlgorithms
	{
		public static void TestMerge()
		{
			var test1 = new int[][] {
				new int[] { 1,3,5},
				new int[] { 1,4,6},
				new int[] { 5,6,7}
			};
			var res = UnionMerge<int>(test1);
			var expected = new[] { 1, 3, 4, 5, 6, 7 };
			var expected2 = new[] { 1, 1, 3, 4, 5, 5, 6, 6, 7 };
			var res2 = Merge(test1, x => x);

			System.Diagnostics.Debug.Assert(res.SequenceEqual(expected));
			System.Diagnostics.Debug.Assert(res2.SequenceEqual(expected2));
		}

		/// <summary>
		///		Merges an array of ordered sets to new ordered set.
		///		Example: {1,3,5}, {1, 4, 6}, {5,6,7} => {1,3,4,5,6,7}
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="arrays"></param>
		/// <returns></returns>
		public static List<T> UnionMerge<T>(IList<T>[] arrays) where T : IComparable<T>
		{
			int[] positions = new int[arrays.Length];
			List<T> res = new List<T>();
			int nFinished = 0;
			// until finished
			while (nFinished < arrays.Length)
			{
				// Finding the first set which was not merged to the end:
				int i = 0;
				for (; true; i++)
					if (positions[i] < arrays[i].Count)
						break;
				// min temporarily equals to first element of this set.
				T min = arrays[i][positions[i]];
				// Going through first elements of ther sets:
				i++;
				for (; i < arrays.Length; i++)
				{
					// skipping the finished ones:
					if (positions[i] == arrays[i].Count) continue;
					// Trying to find an element which is smaller than temporary min
					if (arrays[i][positions[i]].CompareTo(min) < 0)
						min = arrays[i][positions[i]];
				}
				// Adding min to result and advancing positions in all sets which contain this min
				res.Add(min);
				for (int j = 0; j < arrays.Length; j++)
				{
					if (positions[j] < arrays[j].Count && arrays[j][positions[j]].CompareTo(min) == 0)
					{
						positions[j]++;
						if (positions[j] == arrays[j].Count) nFinished++;
					}
				}
			}
			return res;
		}

		/// <summary>
		///		Merges ordered collection. Duplicate elements are kept.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <typeparam name="Key"></typeparam>
		/// <param name="orderedCollections">
		/// </param>
		/// <param name="selector">
		///		selects attribure by which were elements sorted
		/// </param>
		/// <returns></returns>
		public static IEnumerable<T> Merge<T,Key>(IEnumerable<IEnumerable<T>> orderedCollections, Func<T, Key> selector)
			where Key : IComparable<Key>
		{
			HashSet<IEnumerator<T>> enumerators = new HashSet<IEnumerator<T>>(
				orderedCollections.Select(collection => collection.GetEnumerator())
			);
			enumerators.RemoveWhere(e => !e.MoveNext());
			while (enumerators.Count > 0)
			{
				var minEnum = enumerators.ArgMin<IEnumerator<T>,Key>(e => selector(e.Current));
				yield return minEnum.Current;
				if (!minEnum.MoveNext()) enumerators.Remove(minEnum);
			}
		}

		/// <summary>
		///		Takes two sequences and pairs them to one sequence of pairs
		///		while ommiting some elements of the first collection.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <typeparam name="S"></typeparam>
		/// <param name="superSet">
		///		Only some elements of this sequence are used.
		/// </param>
		/// <param name="subSet">
		///		All elements of this collection are used
		/// </param>
		/// <param name="condition">
		///		Creates pair when this condition is true.
		/// </param>
		/// <returns></returns>
		public static IEnumerable<(T,S)> MergeOn<T,S>(IEnumerable<T> superSet, IEnumerable<S> subSet, Func<T,S, bool> condition)
		{
			var superSetEnumerator = superSet.GetEnumerator();
			foreach (var item in subSet)
			{
				do
				{
					if (!superSetEnumerator.MoveNext())
						throw new ArgumentException("SuperSet should never be exhausted.");
				} while (!condition(superSetEnumerator.Current, item));
				yield return (superSetEnumerator.Current, item);
			}
		}

		/// <summary>
		///	Computes intersection of two sorted ILists.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="arrays"></param>
		/// <returns></returns>
		public static List<T> Intersection<T>(IList<T> set1, IList<T> set2) where T : IComparable<T>
		{
			List<T> res = new List<T>();
			int p1 = 0;
			int p2 = 0;
			while (p1 < set1.Count && p2 < set2.Count)
			{
				int cmp = set1[p1].CompareTo(set2[p2]);
				if (cmp == 0)
				{
					res.Add(set1[p1]);
					p1++;
					p2++;
				}
				else if (cmp < 0) p1++;
				else p2++;
			}
			return res;
		}
	}
}
