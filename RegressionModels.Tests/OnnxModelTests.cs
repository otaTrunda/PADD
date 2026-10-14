using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RegressionModels.Onnx;

namespace RegressionModels.Tests
{
	/// <summary>
	/// Tests of the ONNX model wrapper on small linear models with known outputs (see TestModels/make_fixtures.py):
	/// linear_float.onnx: float input [N, 3], y = X @ [[1, 0], [2, 1], [3, -1]] + [0.5, 1];
	/// linear_double.onnx: double input [N, 3], y = X @ [[0.25], [-1], [2]] + [3].
	/// </summary>
	[TestClass]
	public class OnnxModelTests
	{
		static string modelPath(string name) => Path.Combine(AppContext.BaseDirectory, "TestModels", name);

		static double[] linearFloat(double[] x) => new[] { x[0] + 2 * x[1] + 3 * x[2] + 0.5, x[1] - x[2] + 1 };

		static double[] linearDouble(double[] x) => new[] { 0.25 * x[0] - x[1] + 2 * x[2] + 3 };

		static void assertClose(double[] expected, double[] actual, double tolerance)
		{
			Assert.HasCount(expected.Length, actual);
			for (int i = 0; i < expected.Length; i++)
				Assert.AreEqual(expected[i], actual[i], tolerance, $"output {i}");
		}

		[TestMethod]
		public void FloatModel_Evaluate()
		{
			using var model = new OnnxModel(modelPath("linear_float.onnx"));
			Assert.AreEqual(3, model.FeaturesCount);
			var x = new[] { 1.0, -2.0, 0.5 };
			assertClose(linearFloat(x), model.Evaluate(x), 1e-5);
		}

		[TestMethod]
		public void DoubleModel_Evaluate()
		{
			using var model = new OnnxModel(modelPath("linear_double.onnx"));
			var x = new[] { 4.0, 1.5, -0.25 };
			assertClose(linearDouble(x), model.Evaluate(x), 1e-12);
		}

		[TestMethod]
		public void EvaluateBatch_SameAsSingleEvaluations()
		{
			using var model = new OnnxModel(modelPath("linear_float.onnx"));
			var random = new Random(1);
			var inputs = Enumerable.Range(0, 50).Select(_ => new[] { random.NextDouble(), random.NextDouble() * 10, -random.NextDouble() }).ToList();
			var batch = model.EvaluateBatch(inputs);
			Assert.HasCount(inputs.Count, batch);
			for (int i = 0; i < inputs.Count; i++)
			{
				assertClose(linearFloat(inputs[i]), batch[i], 1e-4);
				assertClose(model.Evaluate(inputs[i]), batch[i], 0);
			}
		}

		[TestMethod]
		public void WrongNumberOfFeatures_Throws()
		{
			using var model = new OnnxModel(modelPath("linear_float.onnx"));
			Assert.ThrowsExactly<ArgumentException>(() => model.Evaluate(new[] { 1.0, 2.0 }));
		}

		[TestMethod]
		public void Save_ThenLoad_GivesTheSameModel()
		{
			using var model = new OnnxModel(modelPath("linear_double.onnx"));
			var copy = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".onnx");
			try
			{
				model.Save(copy);
				using var reloaded = new OnnxModel(copy);
				var x = new[] { 1.0, 2.0, 3.0 };
				assertClose(model.Evaluate(x), reloaded.Evaluate(x), 0);
			}
			finally
			{
				File.Delete(copy);
			}
		}

		[TestMethod]
		public void Loader_LoadsOnnxFiles()
		{
			var model = RegressionModelLoader.Load(modelPath("linear_double.onnx"));
			Assert.IsInstanceOfType<OnnxModel>(model);
			((IDisposable)model).Dispose();
			Assert.ThrowsExactly<NotSupportedException>(() => RegressionModelLoader.Load("model.bin"));
		}

		[TestMethod]
		public void NormalizedRegressionModel_LoadsAndEvaluatesOnnxModel()
		{
			// the API used by the thesis code (originally the BrightWire-based NeuralNetTrainer.Network)
			var model = RegressionModels.NormalizedRegressionModel.load(modelPath("linear_float.onnx"));
			Assert.IsNull(model.normalizer);  // no .meta file next to the model
			var x = new[] { 0.5, 1.0, 2.0 };
			assertClose(linearFloat(x), model.evaluate(x), 1e-5);
		}

		[TestMethod]
		public void NormalizedRegressionModel_LoadParamsOfOnnxModel_IsDefault()
		{
			// the thesis code calls loadParams before load; for ONNX models there are no separate parameters
			var parameters = RegressionModels.NormalizedRegressionModel.loadParams(modelPath("linear_float.onnx"));
			Assert.IsNull(parameters.Item1);
			Assert.IsNull(parameters.Item2);
		}
	}
}
