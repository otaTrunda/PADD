using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace RegressionModels.Onnx
{
	/// <summary>
	/// A model in the ONNX format, evaluated by ONNX Runtime. Any regression model exported to ONNX can be used: neural networks
	/// (e.g. from PyTorch), scikit-learn models (via skl2onnx), LightGBM / XGBoost models (via onnxmltools), ...
	/// <para>
	/// The model must have a single input of shape [batch, features] (or [features]) with float or double elements, and
	/// its first output must be a numeric tensor of shape [batch, outputs] or [batch]. Normalization of the inputs/outputs
	/// should be part of the model (e.g. a scikit-learn Pipeline with a scaler).
	/// </para>
	/// Thread-safe: several threads may evaluate the model at the same time.
	/// </summary>
	public sealed class OnnxModel : IRegressionModel, IDisposable
	{
		readonly InferenceSession session;
		readonly byte[] modelBytes;
		readonly string inputName;
		readonly bool inputIsDouble;
		readonly int inputRank;
		readonly int? featuresCount;

		/// <summary>Number of input features, if fixed by the model.</summary>
		public int? FeaturesCount => featuresCount;

		public OnnxModel(string filePath) : this(File.ReadAllBytes(filePath))
		{
		}

		public OnnxModel(byte[] modelBytes)
		{
			this.modelBytes = modelBytes;
			var options = new SessionOptions()
			{
				// the models are small and evaluated one state at a time; a single thread per evaluation has the lowest overhead
				IntraOpNumThreads = 1,
				InterOpNumThreads = 1,
				GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
			};
			session = new InferenceSession(modelBytes, options);

			if (session.InputMetadata.Count != 1)
				throw new NotSupportedException($"The ONNX model must have exactly one input (it has {session.InputMetadata.Count}).");
			var input = session.InputMetadata.Single();
			inputName = input.Key;
			if (input.Value.ElementType == typeof(float))
				inputIsDouble = false;
			else if (input.Value.ElementType == typeof(double))
				inputIsDouble = true;
			else
				throw new NotSupportedException($"Unsupported input element type of the ONNX model: {input.Value.ElementType.Name}.");
			inputRank = input.Value.Dimensions.Length;
			if (inputRank != 1 && inputRank != 2)
				throw new NotSupportedException($"The input of the ONNX model must be of rank 1 or 2 (it is {inputRank}).");
			int lastDimension = input.Value.Dimensions[inputRank - 1];
			featuresCount = lastDimension > 0 ? lastDimension : (int?)null;
		}

		public double[] Evaluate(double[] inputs)
		{
			return EvaluateBatch(new[] { inputs })[0];
		}

		public IReadOnlyList<double[]> EvaluateBatch(IReadOnlyList<double[]> inputs)
		{
			if (inputs.Count == 0)
				return Array.Empty<double[]>();
			if (inputRank == 1 && inputs.Count > 1)
				return inputs.Select(i => EvaluateBatch(new[] { i })[0]).ToList();

			int features = inputs[0].Length;
			if (featuresCount.HasValue && features != featuresCount.Value)
				throw new ArgumentException($"The model expects {featuresCount} features, got {features}.");
			if (inputs.Any(i => i.Length != features))
				throw new ArgumentException("All inputs must have the same number of features.");

			int[] dimensions = inputRank == 2 ? new[] { inputs.Count, features } : new[] { features };
			NamedOnnxValue input = inputIsDouble
				? NamedOnnxValue.CreateFromTensor(inputName, new DenseTensor<double>(inputs.SelectMany(i => i).ToArray(), dimensions))
				: NamedOnnxValue.CreateFromTensor(inputName, new DenseTensor<float>(inputs.SelectMany(i => i.Select(v => (float)v)).ToArray(), dimensions));

			using (var results = session.Run(new[] { input }))
			{
				var output = results.First();
				double[] values = toDoubles(output);
				int outputsPerInput = values.Length / inputs.Count;
				if (outputsPerInput * inputs.Count != values.Length)
					throw new NotSupportedException($"Unexpected output size of the ONNX model ({values.Length} values for {inputs.Count} inputs).");
				var result = new double[inputs.Count][];
				for (int i = 0; i < inputs.Count; i++)
					result[i] = values.AsSpan(i * outputsPerInput, outputsPerInput).ToArray();
				return result;
			}
		}

		static double[] toDoubles(DisposableNamedOnnxValue output)
		{
			switch (output.Value)
			{
				case Tensor<float> t: return t.Select(v => (double)v).ToArray();
				case Tensor<double> t: return t.ToArray();
				case Tensor<long> t: return t.Select(v => (double)v).ToArray();
				case Tensor<int> t: return t.Select(v => (double)v).ToArray();
				default:
					throw new NotSupportedException($"The first output of the ONNX model ({output.Name}) is not a numeric tensor.");
			}
		}

		/// <summary>
		/// Saves the model (the original ONNX file).
		/// </summary>
		public void Save(string filePath)
		{
			File.WriteAllBytes(filePath, modelBytes);
		}

		public void Dispose()
		{
			session.Dispose();
		}
	}
}
