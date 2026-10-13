using System;
using System.Collections.Generic;
// ReSharper disable CommentTypo

namespace PAD.Planner.Heaps
{
    /// <summary>
    /// Implementation of a non-generic version of red-black heap, used in search algorithms.
    /// </summary>
    public class RedBlackTreeHeap : RedBlackTreeHeap<ISearchNode>, ISearchHeap
    {
    }

    /// <summary>
    /// Implementation of a red-black heap.
    /// </summary>
    /// <typeparam name="Value">Value type.</typeparam>
    public class RedBlackTreeHeap<Value> : IHeap<double, Value>
    {
        /// <summary>
        /// Internal collection (SortedSet is a red-black tree). The sequence number keeps items with equal keys
        /// in the insertion order (FIFO), the same as the original Wintellect OrderedBag.
        /// </summary>
        private SortedSet<(double Key, long Seq, Value Value)> Collection { get; }

        /// <summary>
        /// Sequence number of the next inserted item.
        /// </summary>
        private long NextSeq { get; set; }

        /// <summary>
        /// Constructs the heap.
        /// </summary>
        public RedBlackTreeHeap()
        {
            Collection = new SortedSet<(double Key, long Seq, Value Value)>(Comparer<(double Key, long Seq, Value Value)>.Create((a, b) =>
            {
                int result = Math.Sign(a.Key - b.Key);
                return result != 0 ? result : a.Seq.CompareTo(b.Seq);
            }));
        }

        /// <summary>
        /// Adds a new key-value pair into the collection.
        /// </summary>
        /// <param name="key">Key item.</param>
        /// <param name="value">Value item.</param>
        public void Add(double key, Value value)
        {
            Collection.Add((key, NextSeq++, value));
        }

        /// <summary>
        /// Gets the value item with the minimal key and deletes the element from the collection.
        /// </summary>
        /// <returns>Value item with the minimal key.</returns>
        public Value RemoveMin()
        {
            var first = Collection.Min;
            Collection.Remove(first);
            return first.Value;
        }

        /// <summary>
        /// Gets the minimal key of the collection.
        /// </summary>
        /// <returns>Minimal key.</returns>
        public double GetMinKey()
        {
            return Collection.Min.Key;
        }

        /// <summary>
        /// Gets the size of the collection, i.e. number of included elements.
        /// </summary>
        /// <returns>Collection size.</returns>
        public int GetSize()
        {
            return Collection.Count;
        }

        /// <summary>
        /// Clears the collection.
        /// </summary>
        public void Clear()
        {
            Collection.Clear();
        }

        /// <summary>
        /// Gets the collection identification.
        /// </summary>
        /// <returns>Collection name.</returns>
        public string GetName()
        {
            return "Red-Black Tree Heap";
        }
    }
}
