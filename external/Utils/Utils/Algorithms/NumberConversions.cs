using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils.Algorithms
{
	public static class NumberConversions
	{
		/// <summary>
		///		Converts number to binary.
		///		for example: 60 is converted to new List<int>{1, 1, 1, 1, 0, 0}
		///		If output size is specified then binary represintation is either padded with zeros
		///		or highest bits are ommited.
		///		for example when outputSize is 8 then number 60 would be converted to new List<int>{0, 0, 1, 1, 1, 1, 0, 0}
		///		if the output size would be 4 then the result is new List<int>{1, 1, 0, 0}.
		/// </summary>
		/// <param name="nuber"></param>
		///		number to convert to binary
		/// <param name="outputSize">
		///		number of bits of output
		/// </param>
		/// <returns></returns>
		public static int[] toBinary(int nuber, int outputSize = -1)
		{
			var binary = Convert.ToString(nuber, 2).Select(c => int.Parse(c.ToString())).ToList();
			if (outputSize != -1)
			{
				if (outputSize < binary.Count)
					binary = binary.TakeLastN(outputSize).ToList();
				if (outputSize > binary.Count)
					binary = Enumerable.Range(0, outputSize - binary.Count).Select(x => 0).Concat(binary).ToList();
			}
			return binary.ToArray();
		}

	}
}
