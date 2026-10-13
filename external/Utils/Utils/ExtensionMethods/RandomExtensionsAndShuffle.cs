using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.ExtensionMethods
{
	public static class RandomExtensionsAndShuffle
	{
		/// <summary>
		/// Shuffles the collection in-place.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="array"></param>
		/// <param name="rand"></param>
		public static void Shuffle<T>(this IList<T> array, Random rand)
		{
			for (int i = array.Count - 1; i >= 1; i--)
			{
				int index = rand.Next(i + 1);
				T tmp = array[i];
				array[i] = array[index];
				array[index] = tmp;
			}
		}

		/// <summary>
		///		Returns random element of input list.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="r"></param>
		/// <returns></returns>
		public static T RandomElement<T>(this List<T> source, Random r)
		{
			if (source.Count <= 0)
				throw new IndexOutOfRangeException();
			return source[r.Next(source.Count)];
		}

		/// <summary>
		///		Returns random element of input set.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="r"></param>
		/// <returns></returns>
		public static T RandomElement<T>(this HashSet<T> source, Random r)
		{
			if (source.Count <= 0)
				throw new IndexOutOfRangeException();
			int randomIndex = r.Next(source.Count);
			return source.Skip(randomIndex).First();
		}

		/// <summary>
		/// Iterates throught all elements in the list in random order
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="source"></param>
		/// <param name="r"></param>
		/// <returns></returns>
		public static IEnumerable<T> Randomly<T>(this IReadOnlyList<T> source, Random r)
		{
			if (!source.Any())
				yield break;

			List<int> remainingIndices = Enumerable.Range(0, source.Count).ToList();
			int indexOfLast = remainingIndices.Count - 1;
#if DEBUG
			HashSet<int> alreadyUsedIndices = new HashSet<int>();
#endif

			while (indexOfLast > 0)
			{
				int randomIndex = r.Next(indexOfLast + 1);
				int selectedIndex = remainingIndices[randomIndex];
#if DEBUG
				if (alreadyUsedIndices.Contains(selectedIndex))
					throw new Exception();
				alreadyUsedIndices.Add(selectedIndex);
#endif
				T selectedElement = source[selectedIndex];
				remainingIndices[randomIndex] = remainingIndices[indexOfLast];
				indexOfLast--;
				yield return selectedElement;
			}
			yield return source[remainingIndices[0]];
#if DEBUG
			if (alreadyUsedIndices.Contains(remainingIndices[0]))
				throw new Exception();
			alreadyUsedIndices.Add(remainingIndices[0]);
			if (alreadyUsedIndices.Count != source.Count)
				throw new Exception();
#endif
		}

		/// <summary>
		/// Returns random double value that is greater or equal to given <paramref name="lowerBound"/> and less than given <paramref name="upperBound"/>, uniformly distributed.
		/// </summary>
		/// <param name="r"></param>
		/// <param name="lowerBound"></param>
		/// <param name="upperBound"></param>
		/// <returns></returns>
		public static double NextDouble(this Random r, double lowerBound, double upperBound)
		{
			return lowerBound + r.NextDouble() * (upperBound - lowerBound);
		}

		public static bool NextBool(this Random r)
		{
			return r.NextDouble() < 0.5d;
		}
	}
}
