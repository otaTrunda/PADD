using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.MachineLearning
{
	public abstract class Tensor<T>
	{
		public abstract T[] flatten1D();
		public abstract T[,] flatten2D();
		public abstract T[,,] flatten3D();

		public int[] dimensions
		{
			get;
			protected set;
		}
	}

	public class Tensor1D<T> : Tensor<T>
	{
		private T[] data;

		public override T[] flatten1D()
		{
			return data;
		}

		public override T[,] flatten2D()
		{
			throw new ArgumentException();
		}

		public override T[,,] flatten3D()
		{
			throw new ArgumentException();
		}

		public Tensor1D(T[] data)
		{
			this.dimensions = new int[] { data.Length };
			this.data = data;
		}

	}

	public class Tensor2D<T> : Tensor<T>
	{
		private T[,] data;

		public override T[] flatten1D()
		{
			return ExtensionMethods.CollectionsExtenstensions.Flatten(data);
		}

		public override T[,] flatten2D()
		{
			return data;
		}

		public override T[,,] flatten3D()
		{
			throw new ArgumentException();
		}

		public Tensor2D(T[,] data)
		{
			this.dimensions = new int[] { data.GetLength(0) , data.GetLength(1) } ;
			this.data = data;
		}

	}

	public class Tensor3D<T> : Tensor<T>
	{
		private T[,,] data;

		public override T[] flatten1D()
		{
			return ExtensionMethods.CollectionsExtenstensions.Flatten(flatten2D());
		}

		public override T[,] flatten2D()
		{
			T[,] result = new T[data.GetLength(0), data.GetLength(1) * data.GetLength(2)];
			for (int i = 0; i < data.GetLength(0); i++)
			{
				for (int j = 0; j < data.GetLength(1); j++)
				{
					for (int k = 0; k < data.GetLength(2); k++)
					{
						var val = data[i, j, k];
						result[i, j * data.GetLength(2) + k] = val;
					}
				}
			}
			return result;
		}

		public override T[,,] flatten3D()
		{
			return data;
		}

		public Tensor3D(T[,,] data)
		{
			this.dimensions = new int[] { data.GetLength(0), data.GetLength(1), data.GetLength(2) };
			this.data = data;
		}

	}

	/*public abstract class FloatTensor : Tensor<float>
	{

	}*/

	public abstract class DoubleTensor : Tensor<double>
	{

	}
}
