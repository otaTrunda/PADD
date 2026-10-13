using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	/// <summary>
	/// Represents dictionary of UNIQUE values indexed by UNIQUE keys. Can access the data by both key or value in constant time.
	/// </summary>
	/// <typeparam name="K"></typeparam>
	/// <typeparam name="V"></typeparam>
	public class BiDirectionalDictionary<K, V> : IDictionary<K, V>
	{
		Dictionary<K, V> originalDictionary;
		Dictionary<V, K> reverseDictionary;

		/// <summary>
		/// Given two dictionaries this(K -> V) and other (V -> T) this produces a third dictionary that maps (K -> T) with the same key collection as this.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="other"></param>
		/// <returns></returns>
		public BiDirectionalDictionary<K, T> CombineWith<T>(BiDirectionalDictionary<V, T> other)
		{
			BiDirectionalDictionary<K, T> res = new BiDirectionalDictionary<K, T>();
			foreach (var item in this.Keys)
			{
				var val1 = this[item];
				var val2 = other[val1];
				res.Add(item, val2);
			}
			return res;
		}

		public V this[K key] { get => originalDictionary[key]; set => originalDictionary[key] = value; }

		public K GetKeyByValue(V value)
		{
			return reverseDictionary[value];
		}

		public ICollection<K> Keys => originalDictionary.Keys;

		public ICollection<V> Values => originalDictionary.Values;

		public int Count => originalDictionary.Count;

		public bool IsReadOnly => false;

		public void Add(K key, V value)
		{
			originalDictionary.Add(key, value);
			reverseDictionary.Add(value, key);
		}

		public void Add(KeyValuePair<K, V> item)
		{
			originalDictionary.Add(item.Key, item.Value);
			reverseDictionary.Add(item.Value, item.Key);
		}

		public void Clear()
		{
			originalDictionary.Clear();
			reverseDictionary.Clear();
		}

		public bool Contains(KeyValuePair<K, V> item)
		{
			return originalDictionary.Contains(item);
		}

		public bool ContainsKey(K key)
		{
			return originalDictionary.ContainsKey(key);
		}

		public bool ContainsValue(V value)
		{
			return reverseDictionary.ContainsKey(value);
		}

		public void CopyTo(KeyValuePair<K, V>[] array, int arrayIndex)
		{
			originalDictionary.ToList().CopyTo(array, arrayIndex);
		}

		public IEnumerator<KeyValuePair<K, V>> GetEnumerator()
		{
			return originalDictionary.GetEnumerator();
		}

		public bool Remove(K key)
		{
			if (originalDictionary.ContainsKey(key))
			{
				var val = originalDictionary[key];
				originalDictionary.Remove(key);
				reverseDictionary.Remove(val);
				return true;
			}
			return false;
		}

		public bool Remove(KeyValuePair<K, V> item)
		{
			return originalDictionary.Remove(item.Key);
		}

		public bool TryGetValue(K key, out V value)
		{
			return originalDictionary.TryGetValue(key, out value);
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return originalDictionary.GetEnumerator();
		}

		public BiDirectionalDictionary(Dictionary<K, V> originalDictionary)
		{
			this.originalDictionary = new Dictionary<K, V>(originalDictionary);
			this.reverseDictionary = originalDictionary.Keys.ToDictionary(q => originalDictionary[q], q => q);
		}

		public BiDirectionalDictionary()
		{
			this.originalDictionary = new Dictionary<K, V>();
			this.reverseDictionary = new Dictionary<V, K>();
		}
	}
}
