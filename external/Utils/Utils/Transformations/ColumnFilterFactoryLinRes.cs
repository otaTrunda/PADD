using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;

namespace Utils.Transformations
{
	/// <summary>
	///		This class allows to learn linear filter (linear function = matrix) which omits linearly dependent columns.
	///		This task is highly dependent on numerical stability and doubles close to each other are compared.
	///		Since the original matrix originaly contained integers
	///		a column is considered to be linearly dependent on others it it can be predicted by linear regresion from other columns
	///		with error less than 1.
	///		This worked in our use case scenario but more carefull tuning can be required for other applications
	///		where one column must be more (or less) exact linear combination of other columns.
	/// </summary>
	public class ColumnFilterFactoryLinRes //: ITransformationFactory
	{
		public static void ColumnFilterTest()
		{
			var M = CreateMatrix.DenseOfRowArrays(
				//File.ReadAllLines("columnFilter.csv")
				//.Select(l => l.Split(',').Select(double.Parse).ToArray())
				System.IO.File.ReadAllLines(@"E:\Desktop\samplesNEW.tsv")
				.Select(l => l.Split('\t').Select(double.Parse).ToArray())
			);
			Console.WriteLine("Reading data completed");
			var f = new ColumnFilterFactoryLinRes();
			var modifiedM = f.Learn(M).Transform(M);
			var res = (UnitCovarianceStandardization.Singleton).Learn(modifiedM);
			Console.WriteLine(res);
		}

		private double linresError(Matrix<double> X, Vector<double> y)
		{
			Vector<double> beta;
			beta = MathNet.Numerics.LinearRegression.MultipleRegression.DirectMethod(X, y);
			//beta = X.TransposeThisAndMultiply(X)./*Pseudo*/Inverse().TransposeAndMultiply(X).Multiply(y);
			var yEstimated = X * beta;
			var differences = y - yEstimated;
			return differences * differences;
		}

		public IVectorTransformation Learn(Matrix<double> data)
		{
			// Average data row
			var avgRow = data.ColumnSums() / data.RowCount;
			// Centered matrix has columns with average of 0
			var centered = CreateMatrix.DenseOfRows(Enumerable.Range(0, data.RowCount).Select(i => data.Row(i) - avgRow));

			var modifiedMatrix = CreateMatrix.Dense(centered.RowCount, 1, (i, _) => /*j == 0 ? 1 :*/ centered[i, 0]);
			var toBeDeleted = new List<int>();

			for (int columnIndex = 1; columnIndex < centered.ColumnCount; columnIndex++)
			{
				var column = centered.Column(columnIndex);
				double err = linresError(modifiedMatrix, column);
				//Console.WriteLine(err);
				if (err < 1) toBeDeleted.Add(columnIndex);
				else
				{
					if (err < 10)
						Console.WriteLine("WARNING!! Treshold should be set more precisely. Value = " + err); //throw new Exception("Treshold should be set more precisely");
					/*else*/ modifiedMatrix = modifiedMatrix.Append(column.ToColumnMatrix());
				}
			}
			toBeDeleted.Reverse();
			//Console.WriteLine(string.Join(",",toBeDeleted));
			return new ColumnFilter(toBeDeleted);
		}
	}
}
