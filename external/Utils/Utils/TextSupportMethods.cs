using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// This namespace contains various support methods. Project should have no dependencies and should be visible from all other projects.
/// </summary> 
namespace Utils
{
	public static class TextSupportMethods
	{
		private static Dictionary<string, int> getTermFrequencyMap(string[] terms)
		{
			Dictionary<string, int> termFrequencyMap = new Dictionary<string, int>();
			foreach (var term in terms)
			{
				if (!termFrequencyMap.ContainsKey(term))
					termFrequencyMap.Add(term, 0);
				termFrequencyMap[term]++;
			}
			return termFrequencyMap;
		}

		public static double cosineSimilarity(string text1, string text2)
		{
			//Get vectors
			Dictionary<string, int> a = getTermFrequencyMap(text1.Split(new char[] { ' ', ',', '.' }, StringSplitOptions.RemoveEmptyEntries));
			Dictionary<string, int> b = getTermFrequencyMap(text2.Split(new char[] { ' ', ',', '.' }, StringSplitOptions.RemoveEmptyEntries));

			//Get unique words from both sequences
			HashSet<string> intersection = new HashSet<string>(a.Keys);
			intersection.RemoveWhere(r => !b.ContainsKey(r));

			double dotProduct = 0, magnitudeA = 0, magnitudeB = 0;

			//Calculate dot product
			foreach (var item in intersection)
			{
				dotProduct += a[item] * b[item];
			}

			//Calculate magnitude a
			foreach (var item in a.Keys)
			{
				magnitudeA += Math.Pow(a[item], 2);
			}

			//Calculate magnitude b
			foreach (var item in b.Keys)
			{
				magnitudeB += Math.Pow(b[item], 2);
			}

			//return cosine similarity
			return dotProduct / Math.Sqrt(magnitudeA * magnitudeB);
		}
	}
}
