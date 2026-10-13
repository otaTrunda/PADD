using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Transformations;

namespace Utils.Transformations
{
	public class TestDemoClass
	{
		public static void testDataTransformations()
		{
			double[,] data = { { 1, 2 }, { 5, 9 }, { 1, 4 }, { 2, 10 } };

			var matrix = MathNet.Numerics.LinearAlgebra.CreateMatrix.DenseOfArray(data);

			UnitCovarianceStandardization s = UnitCovarianceStandardization.Singleton;
			var transformation = s.Learn(matrix);
			LinearTransformation t = (LinearTransformation)transformation;

			double[,] transformed = t.Transform(matrix).ToArray();


			string filename = "serialize.bin";

			t.Store(filename);
			LinearTransformation q = LinearTransformation.Load(filename);

			double[,] transformed2 = q.Transform(matrix).ToArray();



			double[,] reverseTransformed = t.ReverseTransform(MathNet.Numerics.LinearAlgebra.CreateMatrix.DenseOfArray(transformed2)).ToArray();



		}

	}
}
