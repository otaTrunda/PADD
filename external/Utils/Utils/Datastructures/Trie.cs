using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	/// <summary>
	/// Can be used instead of a HashSet or Dictionary when storing sequences. Allows to store kay-value pair, where key is a sequence (like list or array) and value may be arbitrary.
	/// Key is List<<typeparamref name="K"/>>, value is <typeparamref name="V"/>.
	/// </summary>
	public class Trie<K, V>
		//where K : IComparable
	{
		private class TrieNode
		{
			Dictionary<K, TrieNode> successors = new Dictionary<K, TrieNode>();
			V value = default;
			bool containsValue = false;

			private void setValue(V value)
			{
				this.value = value;
				containsValue = true;
			}

			public IEnumerable<(List<K> key, V value)> EnumerateSuccessors(List<K> currentPath)
			{
				if (containsValue)
					yield return (new List<K>(currentPath), this.value);
				foreach (var k in successors.Keys.OrderBy(k => k))
				{
					currentPath.Add(k);
					foreach (var item in successors[k].EnumerateSuccessors(currentPath))
						yield return item;
					currentPath.RemoveAt(currentPath.Count - 1);
				}
			}

			public bool ContainsKey(IList<K> key, int currentIndex)
			{
				if (currentIndex == key.Count)
					return containsValue;
				if (!successors.ContainsKey(key[currentIndex]))
					return false;
				return successors[key[currentIndex]].ContainsKey(key, currentIndex + 1);
			}

			public bool TryGetValue(IList<K> key, int currentIndex, out V value)
			{
				if (currentIndex == key.Count)
				{
					value = this.value;
					return containsValue;
				}
				if (!successors.ContainsKey(key[currentIndex]))
				{
					value = default;
					return false;
				}
				return successors[key[currentIndex]].TryGetValue(key, currentIndex + 1, out value);
			}

			public bool ContainsAdd(IList<K> key, int currentIndex, V value)
			{
				if (currentIndex == key.Count)
				{
					bool contains = containsValue;
					setValue(value);
					return contains;
				}
				if (!successors.ContainsKey(key[currentIndex]))
				{
					this.Add(key, currentIndex, value);
					return false;
				}
				return successors[key[currentIndex]].ContainsAdd(key, currentIndex + 1, value);
			}

			public bool Add(IList<K> key, int currentIndex, V value)
			{
				if (currentIndex == key.Count )
				{
					bool hadValueAlready = containsValue;
					setValue(value);
					return !hadValueAlready;
				}
				if (!successors.ContainsKey(key[currentIndex]))
					successors.Add(key[currentIndex], new TrieNode());
				return successors[key[currentIndex]].Add(key, currentIndex + 1, value);
			}

			public TrieNode()
			{

			}

			internal bool AddModify(IList<K> key, int currentIndex, Func<V, V, V> modifier, V initialValue)
			{
				if (currentIndex == key.Count)
				{
					if (containsValue)
					{
						setValue(modifier(value, initialValue));
						return false;
					}
					else
					{
						setValue(initialValue);
						return true;
					}
				}
				if (!successors.ContainsKey(key[currentIndex]))
				{
					return this.Add(key, currentIndex, initialValue);
				}
				return successors[key[currentIndex]].AddModify(key, currentIndex + 1, modifier, initialValue);
			}

			internal bool AddModify(IList<K> key, int currentIndex, Func<V, V> modifier, V initialValue)
			{
				if (currentIndex == key.Count)
				{
					if (containsValue)
					{
						setValue(modifier(value));
						return false;
					}
					else
					{
						setValue(initialValue);
						return true;
					}
				}
				if (!successors.ContainsKey(key[currentIndex]))
				{
					return this.Add(key, currentIndex, initialValue);
				}
				return successors[key[currentIndex]].AddModify(key, currentIndex + 1, modifier, initialValue);
			}
		}

		TrieNode root;
		int count;

		public Trie()
		{
			this.count = 0;
			this.root = new TrieNode();
		}

		public void Add(IList<K> key, V value)
		{
			bool wasSomethingAdded = root.Add(key, 0, value);
			if (wasSomethingAdded)
				count++;
		}

		/// <summary>
		/// Adds the value to the structure if it was not already present. Returns true if the value was already present.
		/// </summary>
		/// <param name="key"></param>
		/// <param name="value"></param>
		/// <returns></returns>
		public bool ContainsAdd(IList<K> key, V value)
		{
			bool containedItAlready = root.ContainsAdd(key, 0, value);
			if (!containedItAlready)
				count++;
			return containedItAlready;
		}

		/// <summary>
		/// If key is not present, it is inserted with <paramref name="initialValue"/>. Otherwise the current value of the key is updated using the <paramref name="modifier"/> function.
		/// Can be used for incrementing the value.
		/// </summary>
		/// <param name="key"></param>
		/// <param name="modifier"></param>
		/// <param name="initialValue"></param>
		public void AddModify(IList<K> key, Func<V, V> modifier, V initialValue)
		{
			bool wasSomethingAdded = root.AddModify(key, 0, modifier, initialValue);
			if (wasSomethingAdded)
				count++;
		}

		/// <summary>
		/// If key is not present, it is inserted with <paramref name="initialValue"/>. Otherwise the current value of the key is updated using the <paramref name="modifier"/> function that takes two arguments: the original value and new value.
		/// Can be used for storing maximum of values.
		/// </summary>
		/// <param name="key"></param>
		/// <param name="modifier"></param>
		/// <param name="initialValue"></param>
		public void AddModify(IList<K> key, Func<V, V, V> modifier, V initialValue)
		{
			bool wasSomethingAdded = root.AddModify(key, 0, modifier, initialValue);
			if (wasSomethingAdded)
				count++;
		}

		public bool TryGetValue(IList<K> key, out V value)
		{
			return root.TryGetValue(key, 0, out value);
		}

		public bool ContainsKey(IList<K> key)
		{
			return root.ContainsKey(key, 0);
		}

		public IEnumerable<(List<K> key, V value)> EnumerateAllValues()
		{
			List<K> currentPath = new List<K>();
			return root.EnumerateSuccessors(currentPath);
		}

		public int Count => count;
	}

	public static class TestTrie
	{
		public static void Test()
		{
			int count = 10;
			List<(List<int> key, int value)> samples = new List<(List<int> key, int value)>();
			Random r = new Random(123);

			Trie<int, int> t = new Trie<int, int>();

			for (int i = 0; i < count; i++)
			{
				int sampleSize = r.Next(10) + 2;
				List<int> key = new List<int>();
				for (int j = 0; j < sampleSize; j++)
				{
					key.Add(r.Next(50));
				}
				int value = r.Next();
				samples.Add((key, value));
				t.Add(key, value);
			}

			Console.WriteLine("samples:");
			foreach (var (key, value) in samples)
			{
				Console.WriteLine(string.Join(" ", key) + ": " + value);
			}
			Console.WriteLine();
			Console.WriteLine("trie elements:");
			foreach (var (key, value) in t.EnumerateAllValues())
			{
				Console.WriteLine(string.Join(" ", key) + ": " + value);
			}

			Console.WriteLine();
			Console.WriteLine("trie contains:");
			foreach (var (key, value) in samples)
			{
				Console.WriteLine(t.ContainsKey(key));
			}

			Console.WriteLine();
			Console.WriteLine("trie increment:");
			foreach (var (key, value) in samples)
			{
				t.AddModify(key, v => v + 1, 0);
			}
			foreach (var (key, value) in t.EnumerateAllValues())
			{
				Console.WriteLine(string.Join(" ", key) + ": " + value);
			}

			Console.WriteLine();
			Console.WriteLine("trie maximum:");
			var newSample = samples.First();
			newSample.value = newSample.value * 2;
			Console.WriteLine("Adding max " + string.Join(" ", newSample.key) + "\t" + newSample.value);
			t.AddModify(newSample.key, (a, b) => Math.Max(a, b), newSample.value);

			var newSample2 = samples.Last();
			newSample2.value = newSample2.value / 2;
			Console.WriteLine("Adding max " + string.Join(" ", newSample2.key) + "\t" + newSample2.value);
			t.AddModify(newSample2.key, (a, b) => Math.Max(a, b), newSample2.value);
			Console.WriteLine("Elements:");
			foreach (var (key, value) in t.EnumerateAllValues())
			{
				Console.WriteLine(string.Join(" ", key) + ": " + value);
			}
		}

	}
}
