using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PAD.Planner.Heuristics;
using PADD_Support;
using SASProblem = PAD.Planner.SAS.Problem;

namespace PADD_WithRegressionModels.Tests
{
	/// <summary>
	/// <see cref="FileBasedHeuristic"/> (no longer dependent on BrightWire): looks up the value for the problem features and the FF value
	/// of the state, increasing the FF value until a line of the file matches.
	/// </summary>
	[TestClass]
	public class FileBasedHeuristicTests
	{
		[TestMethod]
		public void LooksUpValuesFromFile()
		{
			var problem = new SASProblem(Path.Combine(DataPaths.BenchmarksFolder, "benchmarksSAS_ALL_withoutAxioms", "zenotravel", "pfile3.sas"), false);
			var state = problem.GetInitialState();
			var problemFeatures = FeaturesCalculator.generateFeaturesFromProblem(problem).Select(f => (float)f).ToList();
			float ff = (float)new FFHeuristic(problem).GetValue(state);
			string line(float ffValue, double value) => string.Join("\t", problemFeatures.Append(ffValue).Select(f => f.ToString("R"))) + "\t" + value;

			string file = Path.GetTempFileName();
			try
			{
				// exact match
				File.WriteAllLines(file, new[] { line(ff, 7.5), line(ff + 1, 9) });
				Assert.AreEqual(7.5 + ff / 10000, new FileBasedHeuristic(problem, file).GetValue(state), 1e-9);

				// no line for the FF value of the state: the next larger FF value is used
				File.WriteAllLines(file, new[] { line(ff + 2, 11.25) });
				Assert.AreEqual(11.25 + ff / 10000, new FileBasedHeuristic(problem, file).GetValue(state), 1e-9);
			}
			finally
			{
				File.Delete(file);
			}
		}
	}
}
