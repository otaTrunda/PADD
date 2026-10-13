using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UtilsNetStandard.ExtensionMethods;

namespace Utils.ExtensionMethods
{
	/// <summary>
	///		This class demonstrates Prefetch extension method
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public class PrefetchDemo<T>
	{
		public static void Demo()
		{
			var generator = Enumerable.Range(0, 10).Select(i =>
			{
				Thread.Sleep(400);
				Console.WriteLine($"Generating {i}");
				return i;
			}).Prefetch((list) => Console.WriteLine(string.Join(",", list)));
			foreach (var item in generator)
			{
				Thread.Sleep(666);
				Console.WriteLine($"consuming {item}");
			}
			foreach (var item in generator)
			{
				Console.WriteLine($"consuming {item}");
			}
		}
	}
}
