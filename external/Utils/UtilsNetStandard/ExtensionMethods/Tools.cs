using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UtilsNetStandard.ExtensionMethods
{
	public static class Tools
	{
		private static int gcd(int a, int b)
		{
			while (a != 0 && b != 0)
			{
				if (a > b)
					a %= b;
				else
					b %= a;
			}

			return a | b;
		}

		private static bool isCoprimeWith(List<int> other, int me)
		{
			return !other.Select(n => gcd(n, me) != 1).Any(c => c);
		}
		private static IEnumerable<int> GreaterOrEqual(int k)
		{
			while (true)
			{
				yield return k;
				k++;
			}
		}
		private static int[] coprimesGreaterThan(int[] lowerBounds)
		{
			var coprimes = new List<int>();
			for (int i = 0; i < lowerBounds.Length; i++)
			{
				coprimes.Add(GreaterOrEqual(lowerBounds[i]).Where(j => isCoprimeWith(coprimes, j)).First());
			}
			return coprimes.ToArray();
		}
		public static EnumerableWithCount<List<int>> EnumerateIndexes(int[] bounds)
		{
			var coprimeBounds = coprimesGreaterThan(bounds);
            long maxIterations;
            checked
            {
                maxIterations = coprimeBounds.Select(bound => (long)bound).Aggregate((a, b) => a * b);
            }
            IEnumerable<List<int>> generate()
            {
                for (long i = 0; i < maxIterations; i++)
                {
                    var coordinate = coprimeBounds.Select(bound => (int)(i % bound));
                    if (coordinate.Zip(bounds, (index, bound) => index >= bound).Any(c => c))
                        continue;
                    yield return coordinate.ToList();
                }
            }
            return new EnumerableWithCount<List<int>>(bounds.Select(bound => (long)bound).Aggregate((a, b) => a * b), generate());
		}

        public static EnumerableWithCount<(T0, T1)> Combine<T0, T1>(this (T0[] arg0, T1[] arg1) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length });
            IEnumerable<(T0, T1)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]]);
                }
            }
            return new EnumerableWithCount<(T0, T1)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2)> Combine<T0, T1, T2>(this (T0[] arg0, T1[] arg1, T2[] arg2) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length });
            IEnumerable<(T0, T1, T2)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3)> Combine<T0, T1, T2, T3>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length });
            IEnumerable<(T0, T1, T2, T3)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4)> Combine<T0, T1, T2, T3, T4>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length });
            IEnumerable<(T0, T1, T2, T3, T4)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5)> Combine<T0, T1, T2, T3, T4, T5>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6)> Combine<T0, T1, T2, T3, T4, T5, T6>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7)> Combine<T0, T1, T2, T3, T4, T5, T6, T7>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6, T7[] arg7) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length, tuple.arg7.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6, T7)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]], tuple.arg7[array[7]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8)> Combine<T0, T1, T2, T3, T4, T5, T6, T7, T8>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6, T7[] arg7, T8[] arg8) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length, tuple.arg7.Length, tuple.arg8.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6, T7, T8)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]], tuple.arg7[array[7]], tuple.arg8[array[8]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9)> Combine<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6, T7[] arg7, T8[] arg8, T9[] arg9) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length, tuple.arg7.Length, tuple.arg8.Length, tuple.arg9.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]], tuple.arg7[array[7]], tuple.arg8[array[8]], tuple.arg9[array[9]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10)> Combine<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6, T7[] arg7, T8[] arg8, T9[] arg9, T10[] arg10) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length, tuple.arg7.Length, tuple.arg8.Length, tuple.arg9.Length, tuple.arg10.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]], tuple.arg7[array[7]], tuple.arg8[array[8]], tuple.arg9[array[9]], tuple.arg10[array[10]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11)> Combine<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6, T7[] arg7, T8[] arg8, T9[] arg9, T10[] arg10, T11[] arg11) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length, tuple.arg7.Length, tuple.arg8.Length, tuple.arg9.Length, tuple.arg10.Length, tuple.arg11.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]], tuple.arg7[array[7]], tuple.arg8[array[8]], tuple.arg9[array[9]], tuple.arg10[array[10]], tuple.arg11[array[11]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12)> Combine<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6, T7[] arg7, T8[] arg8, T9[] arg9, T10[] arg10, T11[] arg11, T12[] arg12) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length, tuple.arg7.Length, tuple.arg8.Length, tuple.arg9.Length, tuple.arg10.Length, tuple.arg11.Length, tuple.arg12.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]], tuple.arg7[array[7]], tuple.arg8[array[8]], tuple.arg9[array[9]], tuple.arg10[array[10]], tuple.arg11[array[11]], tuple.arg12[array[12]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12)>(
                indexes.Count, generate()
            );
        }

        public static EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13)> Combine<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>(this (T0[] arg0, T1[] arg1, T2[] arg2, T3[] arg3, T4[] arg4, T5[] arg5, T6[] arg6, T7[] arg7, T8[] arg8, T9[] arg9, T10[] arg10, T11[] arg11, T12[] arg12, T13[] arg13) tuple)
        {
            EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { tuple.arg0.Length, tuple.arg1.Length, tuple.arg2.Length, tuple.arg3.Length, tuple.arg4.Length, tuple.arg5.Length, tuple.arg6.Length, tuple.arg7.Length, tuple.arg8.Length, tuple.arg9.Length, tuple.arg10.Length, tuple.arg11.Length, tuple.arg12.Length, tuple.arg13.Length });
            IEnumerable<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13)> generate()
            {
                foreach (var array in indexes)
                {
                    yield return (tuple.arg0[array[0]], tuple.arg1[array[1]], tuple.arg2[array[2]], tuple.arg3[array[3]], tuple.arg4[array[4]], tuple.arg5[array[5]], tuple.arg6[array[6]], tuple.arg7[array[7]], tuple.arg8[array[8]], tuple.arg9[array[9]], tuple.arg10[array[10]], tuple.arg11[array[11]], tuple.arg12[array[12]], tuple.arg13[array[13]]);
                }
            }
            return new EnumerableWithCount<(T0, T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13)>(
                indexes.Count, generate()
            );
        }


        public static void GenerateCobineMethodSource()
        {
            for (int n = 3; n < 15; n++)
            {
                var nRange = Enumerable.Range(0, n);
                string types = string.Join(",", nRange.Select(i => $"T{i}"));
                string parameters = string.Join(", ", nRange.Select(i => $"T{i}[] arg{i}"));
                string lengths = string.Join(", ", nRange.Select(i => $"tuple.arg{i}.Length"));
                string returns = string.Join(", ", nRange.Select(i => $"tuple.arg{i}[array[{i}]]"));
                var src = @"public static EnumerableWithCount<(" + types + ")> Combine<" + types + ">(this (" + parameters + @") tuple)
{
EnumerableWithCount<List<int>> indexes = EnumerateIndexes(new int[] { " + lengths + @" });
IEnumerable<(" + types + @")> generate(){
foreach (var array in indexes)
{
	yield return (" + returns + @");
}
}
return new EnumerableWithCount<(" + types + @")>(
    indexes.Count, generate()
);
}
";
                Console.WriteLine(src);
            }
        }
    }
}
