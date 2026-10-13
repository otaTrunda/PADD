using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	/// <summary>
	/// Holds a set of uniques objects. Its similar to HashSet but also allows to assign unique ID to each object stored.
	/// </summary>
	public class UniqueCollection<T>
	{
		Dictionary<T, long> data;
		long freeIDVal;

		public UniqueCollection()
		{
			this.data = new Dictionary<T, long>();
			this.freeIDVal = 0;
		}

		/// <summary>
		/// Assigns ID to given object. Calling this twice with the same object will always return the same ID. (Also stores the given object internally.)
		/// </summary>
		/// <param name="val"></param>
		/// <returns></returns>
		public long GetID(T val)
		{
			if (data.ContainsKey(val))
				return data[val];
			data.Add(val, freeIDVal++);
			return freeIDVal - 1;
		}


	}
}
