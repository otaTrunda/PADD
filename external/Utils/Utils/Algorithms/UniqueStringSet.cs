using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Algorithms
{
	public class UniqueStringSet
	{
		private HashSet<string> usedStrings = new HashSet<string>();

		/// <summary>
		///		This method adds number to input string until the string is uniqe.
		///		For example consider that all names of files in some directory are contained in this UniqueStringSet.
		///		You need to generate a filename like "filename". But it allready exists
		///		For example suppose that "filenmae2" and "filename3" also exist.
		///		Then calling MakeUnique("filename") will return "filename4".
		/// </summary>
		/// <param name="originalString"></param>
		/// <returns></returns>
		public string MakeUnique(string originalString)
		{
			string newString = originalString;
			int nTrials = 1;
			while (usedStrings.Contains(newString))
			{
				nTrials++;
				newString = originalString + nTrials.ToString();
			}
			usedStrings.Add(newString);
			return newString;
		}
	}
}
