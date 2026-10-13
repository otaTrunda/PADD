using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils
{
	public class BatchGenerator<T>
	{
		private static int ConstantOne(T _) => 1;

		/// <summary>
		///		Splits IEnumerable to batches of the same size or weigth.
		///		Lazy input produces lazy output
		/// </summary>
		/// <param name="batchSize"></param>
		/// <param name="collection"></param>
		/// <returns></returns>
		public static IEnumerable<List<T>> Split(int batchSize, IEnumerable<T> collection, Func<T,int> itemWeight = null)
		{
			var res = new List<T>();
			int count = 0;
			if (itemWeight == null)
				itemWeight = ConstantOne;
			foreach (var item in collection)
			{
				res.Add(item);
				count += itemWeight(item);
				if (count >= batchSize)
				{
					yield return res;
					res = new List<T>();
					count = 0;
				}
			}
			if (res.Count > 0)
				yield return res;
		}
	}
}
