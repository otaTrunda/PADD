using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.ExtensionMethods
{
	public static class ObjectExtensions
	{
		/// <summary>
		/// Creates IEnumerable that returns the given element forever.
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="obj"></param>
		/// <returns></returns>
		public static IEnumerable<T> Forever<T>(this T obj)
		{
			while (true)
				yield return obj;
		}
	}
}
