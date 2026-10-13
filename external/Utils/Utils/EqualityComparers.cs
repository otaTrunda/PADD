using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;

namespace Utils
{
	[Serializable]
	public class Double_EqualityComparer : IEqualityComparer<double>
	{
		private const double minDifference = 1e-10;

		public bool Equals(double first, double second)
		{
			return Math.Abs(first - second) < minDifference;
		}

		public int GetHashCode(double d)
		{
			return d.GetHashCode();
		}

		private static Lazy<Double_EqualityComparer> _singleton = new Lazy<Double_EqualityComparer>(() => new Double_EqualityComparer());

		public static Double_EqualityComparer Value => _singleton.Value;
	}


	[Serializable]
	public class ListDouble_EqualityComparer : IEqualityComparer<List<double>>
	{
		Double_EqualityComparer comparer = Double_EqualityComparer.Value;
		public bool Equals(List<double> first, List<double> second)
		{
			if (first.Count != second.Count)
				return false;

			for (int i = 0; i < first.Count; i++)
			{
				if (!comparer.Equals(first[i], second[i]))
					return false;
			}
			return true;
	}

		public int GetHashCode(List<double> list)
		{
			int multiplier = 31;
			double res = 7;
			unchecked
			{
				foreach (var item in list)
				{
					res += item * multiplier;
					multiplier *= 3;
				}
				return (int)Math.Round(res);
			}
		}
	}

	[Serializable]
	public class GenericList_EqualityComparer<T> : IEqualityComparer<List<T>>
	{
		public bool Equals(List<T> first, List<T> second)
		{
			if (ReferenceEquals(first, second))
				return true;
			if (first.Count != second.Count)
				return false;

			for (int i = 0; i < first.Count; i++)
			{
				if (!first[i].Equals(second[i]))
					return false;
			}
			return true;
		}

		public int GetHashCode(List<T> list)
		{
			int multiplier = 31;
			int res = 7;
			unchecked
			{
				foreach (var item in list)
				{
					res += item.GetHashCode() * multiplier;
					multiplier *= 3;
				}
				return res;
			}
		}

		public static Lazy<GenericList_EqualityComparer<T>> singleton = new Lazy<GenericList_EqualityComparer<T>>(() => new GenericList_EqualityComparer<T>());
	}

	[Serializable]
	public class ArrayInt_EqualityComparer : IEqualityComparer<int[]>
	{
		public bool Equals(int[] first, int[] second)
		{
			if (first.Length != second.Length)
				return false;

			for (int i = 0; i < first.Length; i++)
			{
				if (first[i] != second[i])
					return false;
			}
			return true;
		}

		public int GetHashCode(int[] array)
		{
			int multiplier = 31;
			int res = 7;
			unchecked
			{
				foreach (var item in array)
				{
					res += item * multiplier;
					multiplier *= 3;
				}
				return res;
			}
		}

		public static Lazy<ArrayInt_EqualityComparer> singleton = new Lazy<ArrayInt_EqualityComparer>(() => new ArrayInt_EqualityComparer());
	}

	[Serializable]
	public class ArrayFloat_EqualityComparer : IEqualityComparer<float[]>
	{
		public bool Equals(float[] first, float[] second)
		{
			if (first.Length != second.Length)
				return false;

			for (int i = 0; i < first.Length; i++)
			{
				if (first[i] != second[i])
					return false;
			}
			return true;
		}

		public int GetHashCode(float[] array)
		{
			int multiplier = 31;
			int res = 7;
			unchecked
			{
				foreach (var item in array)
				{
					res += (int)item * multiplier;
					multiplier *= 3;
				}
				return res;
			}
		}

		public static Lazy<ArrayFloat_EqualityComparer> singleton = new Lazy<ArrayFloat_EqualityComparer>(() => new ArrayFloat_EqualityComparer());
	}

	[Serializable]
	public class ArrayDouble_EqualityComparer : IEqualityComparer<double[]>
	{
		public bool Equals(double[] first, double[] second)
		{
			if (first.Length != second.Length)
				return false;

			for (int i = 0; i < first.Length; i++)
			{
				if (!first[i].AboutEqual(second[i]))
					return false;
			}
			return true;
		}

		public int GetHashCode(double[] array)
		{
			int multiplier = 31;
			int res = 7;
			unchecked
			{
				foreach (var item in array)
				{
					res += (int)item * multiplier;
					multiplier *= 3;
				}
				return res;
			}
		}

		public static Lazy<ArrayDouble_EqualityComparer> singleton = new Lazy<ArrayDouble_EqualityComparer>(() => new ArrayDouble_EqualityComparer());
	}

	/// <summary>
	/// Can be used to sort Lists of integers "alphabetically" - i.e. sort by the first number, when tied sort by the second number, when still tied, sort by the third etc.
	/// </summary>
	[Serializable]
	public class ListIntComparer : Comparer<List<int>>
	{
		public override int Compare(List<int> x, List<int> y)
		{
			if (x.Count < y.Count)
				return -1;
			if (x.Count > y.Count)
				return 1;

			for (int i = 0; i < x.Count; i++)
			{
				if (x[i] > y[i])
					return 1;
				if (x[i] < y[i])
					return -1;
			}
			return 0;
		}

		private ListIntComparer()
		{

		}

		public static Lazy<ListIntComparer> singleton = new Lazy<ListIntComparer>(() => new ListIntComparer());
	}

	[Serializable]
	public class GenericListComparer<T> : Comparer<List<T>> where T : IComparable<T>
	{
		public override int Compare(List<T> x, List<T> y)
		{
			if (x.Count < y.Count)
				return -1;
			if (x.Count > y.Count)
				return 1;

			for (int i = 0; i < x.Count; i++)
			{
				if (x[i].CompareTo(y[i]) > 0)
					return 1;
				if (x[i].CompareTo(y[i]) < 0)
					return -1;
			}
			return 0;
		}

		private GenericListComparer()
		{

		}

		public static Lazy<GenericListComparer<T>> singleton = new Lazy<GenericListComparer<T>>(() => new GenericListComparer<T>());
	}

	[Serializable]
	public class GenericListListComparer<T> : Comparer<List<List<T>>> where T : IComparable<T>
	{
		GenericListComparer<T> innerComparer;
		public override int Compare(List<List<T>> x, List<List<T>> y)
		{
			if (x.Count < y.Count)
				return -1;
			if (x.Count > y.Count)
				return 1;

			for (int i = 0; i < x.Count; i++)
			{
				if (innerComparer.Compare(x[i], y[i]) > 0)
					return 1;
				if (innerComparer.Compare(x[i], y[i]) < 0)
					return -1;
			}
			return 0;
		}

		private GenericListListComparer()
		{
			innerComparer = GenericListComparer<T>.singleton.Value;
		}

		public static Lazy<GenericListListComparer<T>> singleton = new Lazy<GenericListListComparer<T>>(() => new GenericListListComparer<T>());
	}


	[Serializable]
	public class ListInt_EqualityComparer : IEqualityComparer<List<int>>
	{
		public bool Equals(List<int> first, List<int> second)
		{
			if (first.Count != second.Count)
				return false;

			for (int i = 0; i < first.Count; i++)
			{
				if (first[i] != second[i])
					return false;
			}
			return true;
		}

		public int GetHashCode(List<int> list)
		{
			int multiplier = 31;
			int res = 7;
			unchecked
			{
				foreach (var item in list)
				{
					res += item * multiplier;
					multiplier *= 3;
				}
				return res;
			}
		}

		public static Lazy<ListInt_EqualityComparer> singleton = new Lazy<ListInt_EqualityComparer>(() => new ListInt_EqualityComparer());
	}
}
