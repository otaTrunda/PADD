using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils
{
	public static class LanguageSupport
	{
		/// <summary>
		/// When given a name as string (possibly containing several words), this method creates several variants of the name and returns them in a List, 
		/// where every variant is again a list of single words.
		/// </summary>
		/// <param name="name"></param>
		/// <param name="useLowerCase"></param>
		/// <param name="useUpperCase"></param>
		/// <param name="useFirstLetterCapital"></param>
		/// <param name="useFirstLetterOfEachWordCapital"></param>
		/// <param name="useFirstLetterOfEachWordExceptPrepositionsCapital"></param>
		/// <returns></returns>
		public static List<List<string>> CreateNameVariants(string name, bool useLowerCase, bool useUpperCase = true, bool useFirstLetterCapital = false,
			bool useFirstLetterOfEachWordCapital = false, bool useFirstLetterOfEachWordExceptPrepositionsCapital = true, bool includeNameAsItIs = true)
		{
			List<List<string>> result = new List<List<string>>();
			var splitted = name.Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
			if (useLowerCase)
			{
				var item = splitted.Select(s => s.ToLower()).ToList();
				if (!contains(result, item))
					result.Add(item);
			}
			if (useUpperCase)
			{
				var item = splitted.Select(s => s.ToUpper()).ToList();
				if (!contains(result, item))
					result.Add(item);
			}
			if (useFirstLetterCapital)
			{
				var item = splitted.Select(s => s.ToLower()).ToList();
				item[0] = MakeOnlyFirstLetterCapital(item[0]);
				if (!contains(result, item))
					result.Add(item);
			}
			if (useFirstLetterOfEachWordCapital)
			{
				var item = splitted.Select(s => MakeOnlyFirstLetterCapital(s)).ToList();
				if (!contains(result, item))
					result.Add(item);
			}
			if (useFirstLetterOfEachWordExceptPrepositionsCapital)
			{
				var item = splitted.Select(s => s.ToUpper()).ToList();
				for (int i = 0; i < item.Count; i++)
				{
					if (!prepositions.Contains(item[i].ToLower()))
					{
						item[i] = MakeOnlyFirstLetterCapital(item[i]);
					}
				}
				if (!contains(result, item))
					result.Add(item);
			}
			if (includeNameAsItIs)
			{
				var item = splitted.ToList();
				if (!contains(result, item))
					result.Add(item);
			}
			return result;
		}

		private static bool contains(List<List<string>> collection, List<string> element)
		{
			foreach (var item in collection)
			{
				if (item.Count == element.Count)
				{
					bool differs = false;
					for (int i = 0; i < item.Count; i++)
					{
						if (item[i] != element[i])
						{
							differs = true;
							break;
						}
					}
					if (!differs)
						return true;
				}
			}
			return false;
		}

		public static string MakeOnlyFirstLetterCapital(string s)
		{
			return s.Substring(0, 1).ToUpper() + s.Substring(1).ToLower();
		}

		private static readonly string fileWithPrepositions = Environment.GetEnvironmentVariable("LanguageProcessingData") + "\\Prepositions.txt";

		public static HashSet<string> prepositions = new HashSet<string>(System.IO.File.ReadAllLines(fileWithPrepositions));
	}

	/// <summary>
	/// A trie that allows to search by words.
	/// </summary>
	public class WordTrie<LeafElement>
	{
		private readonly TrieNode root;

		private class TrieNode
		{
			public bool HasElement { get; private set; }
			public LeafElement Element { get; private set; }
			Dictionary<string, TrieNode> successors;

			public TrieNode()
			{
				this.HasElement = false;
				this.successors = new Dictionary<string, TrieNode>();
				this.Element = default;
			}

			public void SetElement(LeafElement element)
			{
				/*
				if (this.hasElement)
					throw new Exception();
				*/
#warning: TODO solve this! Can there be multiple entities with the same name?

				this.HasElement = true;
				this.Element = element;
			}

			public void AddSuccessor(string key)
			{
				if (this.successors.ContainsKey(key))
					throw new Exception();
				successors.Add(key, new TrieNode());
			}

			public bool HasSuccessor(string key)
			{
				return successors.ContainsKey(key);
			}

			public TrieNode GetSuccessor(string key)
			{
				return successors[key];
			}
		}

		public void Add(List<string> key, LeafElement value)
		{
			TrieNode currentNode = root;
			foreach (var item in key)
			{
				if (!currentNode.HasSuccessor(item))
					currentNode.AddSuccessor(item);
				currentNode = currentNode.GetSuccessor(item);
			}
			currentNode.SetElement(value);
		}

		/// <summary>
		/// Returns an element that corresponds to the longest sub-sequence of given sequence (starting at the begining) or null if no element is present even for the first word.
		/// As a second part it returns the number of words that were used to compose the entity.
		/// </summary>
		/// <param name="words"></param>
		/// <returns></returns>
		public (LeafElement result, int wordsConsumed) Scan(IEnumerable<string> words)
		{
			TrieNode currentNode = root;
			LeafElement lastElementFound = default;
			int totalConsumedWords = 0,
				consumedWordsForElement = 0;
			foreach (var item in words)
			{
				if (currentNode.HasSuccessor(item))
				{
					totalConsumedWords++;
					currentNode = currentNode.GetSuccessor(item);
					if (currentNode.HasElement)
					{
						lastElementFound = currentNode.Element;
						consumedWordsForElement = totalConsumedWords;
					}
				}
				else break;
			}

			return (lastElementFound, consumedWordsForElement);
		}

		public WordTrie()
		{
			this.root = new TrieNode();
		}
	}


}
