using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	/// <summary>
	///		This class helps preventing situation when equivalent object is multiple time in memory.
	///		There is no need to use this class for storing strings. Strings in .net already do everything automaticaly.
	///		It is impossible to have the same string twice in memory. Everytime you try to create already existing string you receive already existing instance.
	///		Other types do not have this property. But you can call Internalizer.Intern(obj) to replace obj with existing one if equivalent with obj already existed.
	/// </summary>
	/// <typeparam name="T">
	///		GetHashCode and equals needs to be implemented correctly in order to decide if objects are equivalent.
	/// </typeparam>
	public class Internalizer<T>
	{
		Dictionary<T, T> seenItems = new Dictionary<T, T>();
		/// <summary>
		/// Replaces object with its equivalent previously stored in memory.
		/// It this is first (of the equivalent objects seen. Then it is stored)
		/// </summary>
		/// <param name="item"></param>
		/// <returns></returns>
		public T Intern(T item)
		{
			if (seenItems.ContainsKey(item)) return seenItems[item];
			else seenItems.Add(item, item);
			return item;
		}
		/// <summary>
		///		Enumerates all previously stored items.
		/// </summary>
		/// <returns></returns>
		public Dictionary<T, T>.ValueCollection Enumerate()
		{
			return seenItems.Values;
		}
	}
}
