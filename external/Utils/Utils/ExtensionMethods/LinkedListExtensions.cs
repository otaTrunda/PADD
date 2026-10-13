using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.ExtensionMethods
{
	public static class LinkedListExtensions
	{
		/// <summary>
		/// Merges two sorted lists. This adds elements of the second list into the first list.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="orderedList"></param>
		/// <param name="orederedNewItems"></param>
		public static void mergeInto<T>(this LinkedList<T> orderedList, List<T> orderedNewItems)
			where T : IComparable<T>
		{
			orderedList.mergeInto(orderedNewItems, (a, b) => a.CompareTo(b));
		}

		/// <summary>
		/// Merges two sorted lists. This adds elements of the second list into the first list.
		/// Items are compared using specified comparer.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="orderedList"></param>
		/// <param name="orederedNewItems"></param>
		public static void mergeInto<T>(this LinkedList<T> orderedList, List<T> orderedNewItems, Func<T, T, int> comparer)
		{
			if (orderedNewItems.Count == 0)
				return;
			var firstListElement = orderedList.First;
			var secondListEnumerator = orderedNewItems.GetIntelligentEnumerator();
			secondListEnumerator.MoveNext();    //moves to the first element
			var secondListElement = secondListEnumerator.Current;

			while (!secondListEnumerator.HasReachedEnd && firstListElement != null)
			{
				if (comparer(secondListElement, firstListElement.Value) < 0)
				{
					orderedList.AddBefore(firstListElement, new LinkedListNode<T>(secondListElement));
					secondListEnumerator.MoveNext();
					secondListElement = secondListEnumerator.Current;
					continue;
				}
				else
				{
					firstListElement = firstListElement.Next;
				}
			}
			while (!secondListEnumerator.HasReachedEnd)
			{
				orderedList.AddLast(secondListElement);
				secondListEnumerator.MoveNext();
				secondListElement = secondListEnumerator.Current;
			}
		}
	}
}
