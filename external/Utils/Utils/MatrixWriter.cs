using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Utils.MachineLearning;

namespace Utils
{
	public class MatrixWriter
	{
		string sep;
		public MatrixWriter(string sep)
		{
			this.sep = sep;
		}
		public void Write(string filename, IEnumerable<TrainingSample> data)
		{
			File.WriteAllLines(filename, data.Select(rec => string.Join(sep, rec.inputs.Concat(rec.targets))));
		}
		public static MatrixWriter TSV = new MatrixWriter("\t");
		public static MatrixWriter SpaceSeparated = new MatrixWriter(" ");
	}
}
