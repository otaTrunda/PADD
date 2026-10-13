using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Datastructures
{
	public static class ArrayInitialization
	{
		public static T[,] Initialize2DArray<T>(int dim1, int dim2, Func<int, int, T> initializer)
		{
			T[,] res = new T[dim1, dim2];
			for (int i = 0; i < dim1; i++)
			{
				for (int j = 0; j < dim2; j++)
				{
					res[i, j] = initializer(i, j);
				}
			}
			return res;
		}
	}
}
