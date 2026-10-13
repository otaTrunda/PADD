using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	/// <summary>
	///		A list with modified behavior of ToString method.
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public class NamedList<T> : IEnumerable<T>
	{
		private List<T> innerList = new List<T>();
		public NamedList(string name)
		{
			this.Description = name;
		}
		public NamedList(string name, T value)
		{
			this.Description = name;
			innerList.Add(value);
		}
		public NamedList(string name, params T[] values)
		{
			this.Description = name;
			innerList.AddRange(values);
		}
		public string Description { get; set; }

		public IEnumerator<T> GetEnumerator()
		{
			return innerList.GetEnumerator();
		}

		public override string ToString()
		{
			return Description;
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			throw new NotImplementedException();
		}

		public int Count
		{
			get
			{
				return innerList.Count;
			}
		}

		public T this[int i]
		{
			get
			{
				return innerList[i];
			}
		}
	}
}
