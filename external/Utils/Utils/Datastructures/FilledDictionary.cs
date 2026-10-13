using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	public class WrappedInt
	{
		public int Value = 0;
		public void Increment()
		{
			Value++;
		}
	}

	[Serializable]
	/// <summary>
	///		A dictionary which has a lookup method which finds a value for each key.
	///		And fills the value when neccecary.
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <typeparam name="S"></typeparam>
	public class FilledDictionary<T,S>
	{
		Func<S> Generator;
		Dictionary<T, S> innerDictionary;
		public FilledDictionary(Func<S> generator)
		{
			this.Generator = generator;
			this.innerDictionary = new Dictionary<T, S>();
		}

		public FilledDictionary(Func<S> generator, EqualityComparer<T> comparer)
			:this(generator)
		{
			this.innerDictionary = new Dictionary<T, S>(comparer);
		}

		public S Get(T key)
		{
			if (innerDictionary.TryGetValue(key, out S result)) return result;
			var newValue = Generator();
			innerDictionary[key] = newValue;
			return innerDictionary[key];
		}
		public void Set(T key, S value)
		{
			innerDictionary[key] = value;
		}
		public Dictionary<T, S>.KeyCollection Keys => innerDictionary.Keys;
	}
}
