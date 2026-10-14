using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.LinearAlgebra;
using Utils.ExtensionMethods;
using Utils.Transformations;
using System.IO;
using System.Runtime.Serialization;

namespace Utils.MachineLearning
{
	public class NormalizationTypeHelper
	{
		public static NormalizationType LoadFromChar(char c)
		{
			switch(c)
			{
				case 'C':
					return NormalizationType.Covariance;
				case 'V':
					return NormalizationType.Variance;
				case 'N':
					return NormalizationType.none;
			}
			throw new ArgumentException();
		}

		public static char ToChar(NormalizationType type)
		{
			switch (type)
			{
				case NormalizationType.Covariance:
					return 'C';
				case NormalizationType.Variance:
					return 'V';
				case NormalizationType.none:
					return 'N';
				default:
					break;
			}
			throw new ArgumentException();
		}
	}

	[Serializable]
	public enum TargetTransformationType
	{
		Sqrt,
		Log,
		SqrtLog,
		LogLog,
		none
	}

	public class TargetTransformationTypeHelper
	{
		public static TargetTransformationType LoadFromChar(char c)
		{
			switch (c)
			{
				case 'S':
					return TargetTransformationType.Sqrt;
				case 'L':
					return TargetTransformationType.Log;
				case 'Q':
					return TargetTransformationType.SqrtLog;
				case 'D':
					return TargetTransformationType.LogLog;
				case 'N':
					return TargetTransformationType.none;
			}
			throw new ArgumentException();
		}

		public static char ToChar(TargetTransformationType type)
		{
			switch (type)
			{
				case TargetTransformationType.Sqrt:
					return 'S';
				case TargetTransformationType.Log:
					return 'L';
				case TargetTransformationType.SqrtLog:
					return 'Q';
				case TargetTransformationType.LogLog:
					return 'D';
				case TargetTransformationType.none:
					return 'N';
				default:
					break;
			}
			throw new ArgumentException();
		}

		public static double[] Transform(double[] targets, TargetTransformationType type)
		{
			return targets.Select(t => TransformSingle(t, type)).ToArray();
		}

		public static double TransformSingle(double target, TargetTransformationType type)
		{
			switch (type)
			{
				case TargetTransformationType.Sqrt:
					return Math.Sqrt(target + 1);
				case TargetTransformationType.Log:
					return Math.Log(target + 1);
				case TargetTransformationType.SqrtLog:
					return Math.Sqrt(Math.Log(target + 1));
				case TargetTransformationType.LogLog:
					return Math.Log(Math.Log(target + 1) + 1);
				case TargetTransformationType.none:
					return target;
			}
			throw new ArgumentException();
		}

		public static double[] ReverseTransform(double[] outputs, TargetTransformationType type)
		{
			return outputs.Select(t => ReverseTransformSingle(t, type)).ToArray();
		}

		public static double ReverseTransformSingle(double output, TargetTransformationType type)
		{
			switch (type)
			{
				case TargetTransformationType.Sqrt:
					return output * output - 1;
				case TargetTransformationType.Log:
					return Math.Exp(output) - 1;
				case TargetTransformationType.SqrtLog:
					return Math.Exp(output * output) - 1;
				case TargetTransformationType.LogLog:
					return Math.Exp(Math.Exp(output) - 1) - 1;
				case TargetTransformationType.none:
					return output;
			}
			throw new ArgumentException();
		}

	}

	/// <summary>
	/// Filteres out linearly-dependent columns and then rescales and decorelates remaining features using covariance-based PCA
	/// </summary>
	[Serializable]
	[KnownType(typeof(CompoundTransformation))]
	[KnownType(typeof(FunctionalTransformation))]
	[KnownType(typeof(IdentityTransformation))]
	public class DataNormalizer
	{
		public static DataNormalizer CreateIdentityNormalizer(int inputSize, int outputSize)
		{
			LinearTransformation identityOnInput = new LinearTransformation(Vector<double>.Build.Dense(inputSize), Matrix<double>.Build.DenseIdentity(inputSize));
			LinearTransformation identityOnOutput = new LinearTransformation(Vector<double>.Build.Dense(outputSize), Matrix<double>.Build.DenseIdentity(outputSize));

			DataNormalizer d = new DataNormalizer(identityOnInput, identityOnOutput);
			return d;
		}

		private IVectorTransformation inputTransformation;
		private IInvertibleTransformation outputTransformation;

		public void WriteToStream(BinaryWriter sw)
		{
			inputTransformation.WriteToStream(sw);
			outputTransformation.WriteToStream(sw);
		}

		public static IVectorTransformation ReadTransformationFromStream(BinaryReader reader)
		{
			string type = reader.ReadString();
			if (type == typeof(ColumnFilter).Name)
				return ColumnFilter.ReadFromStream(reader, typeIsChecked: true);
			else if (type == typeof(CompoundTransformation).Name)
				return CompoundTransformation.ReadFromStream(reader, typeIsChecked: true);
			else if (type == typeof(FunctionalTransformation).Name)
				return FunctionalTransformation.ReadFromStream(reader, typeIsChecked: true);
			else if (type == typeof(IdentityTransformation).Name)
				return IdentityTransformation.ReadFromStream(reader, typeIsChecked: true);
			else if (type == typeof(LinearTransformation).Name)
				return LinearTransformation.ReadFromStream(reader, typeIsChecked: true);
			else if (type == typeof(TypicalTransform).Name)
				return TypicalTransform.ReadFromStream(reader, typeIsChecked: true);
			else
				throw new NotImplementedException();
		}

		public static DataNormalizer ReadFromStream(BinaryReader reader)
		{
			return new DataNormalizer(
				ReadTransformationFromStream(reader),
				(IInvertibleTransformation)ReadTransformationFromStream(reader)
			);
		}

		public byte[] ToByteArray()
		{
			MemoryStream memoryStream = new MemoryStream();
			var sw = new BinaryWriter(memoryStream);
			WriteToStream(sw);
			return memoryStream.ToArray();
		}

		/// <summary>
		/// Loads the normalizer from the parameters exported together with a network (RegressionModels.NormalizedRegressionModel.loadParams); they are its serialized bytes.
		/// </summary>
		public static DataNormalizer LoadFromParams(byte[] serialized)
		{
			return LoadFromBytes(serialized);
		}

		public static DataNormalizer LoadFromBytes(byte[] serialized)
		{
			var ms = new MemoryStream(serialized);
			var sr = new BinaryReader(ms);
			return ReadFromStream(sr);
		}

		[Obsolete]
		public void Learn(Matrix<double> data, bool isInputData, NormalizationType type)
		{
			if (isInputData)
			{
				var filteredInputs = /*inputFilter.Transform(*/data/*)*/;
				if (type == NormalizationType.Covariance)
					this.inputTransformation = UnitCovarianceStandardization.Singleton.Learn(filteredInputs) as LinearTransformation;
				if (type == NormalizationType.Variance)
					this.inputTransformation = UnitVariancesStandardization.Singleton.Learn(filteredInputs) as LinearTransformation;
			}
			else
				this.outputTransformation = UnitCovarianceStandardization.Singleton.Learn(data) as LinearTransformation;
		}

		public IEnumerable<TrainingSample> TransformTrainingSamples(IEnumerable<TrainingSample> samples)
		{
			// TODO can be made more efective by using matrix operations
			// on output of BatchGenerator<TrainingSample>
			samples = samples.AsQueue(3);

			var inputsSeq = samples.Select(sample => sample.inputs);
			var filteredInputsSeq = /*inputFilter.Transform(*/inputsSeq/*)*/;
			var transformedInputsSeq = inputTransformation.Transform(filteredInputsSeq);

			var targetsSeq = samples.Select(sample => sample.targets);
			var transformedOutputsSeq = outputTransformation.Transform(targetsSeq);
			
			return (transformedInputsSeq, transformedOutputsSeq, samples).Pair().Select(a =>
				new TrainingSample(a.Item1, a.Item2) { userData = a.Item3.userData}
			);
		}

		public double[] Transform(double[] data, bool isInputData)
		{
			Matrix<double> m = CreateMatrix.DenseOfRows(data.Select(f => (double)f).ToArray().Yield());

			var result = Transform(m, isInputData);

			return result.EnumerateRows().Single().ToArray();
		}

		public double[] ReverseTransform(double[] data, bool isInputData)
		{
			Matrix<double> m = CreateMatrix.DenseOfRows(data.Select(f => (double)f).ToArray().Yield());

			var result = ReverseTransform(m, isInputData);

			return result.EnumerateRows().Single().ToArray();
		}

		public Matrix<double> Transform(Matrix<double> data, bool isInputData)
		{
			if (isInputData)
				return inputTransformation.Transform(/*inputFilter.Transform(*/data/*)*/);
			else return outputTransformation.Transform(data);
		}

		public Matrix<double> ReverseTransform(Matrix<double> data, bool isInputData)
		{
			if (isInputData)
				throw new ArgumentException();
			else return outputTransformation.ReverseTransform(data);
		}


		private DataNormalizer()
		{

		}

		public DataNormalizer(IVectorTransformation inputTransformation, IInvertibleTransformation outputTransformation)
		{
			this.inputTransformation = inputTransformation;
			this.outputTransformation = outputTransformation;
		}
	}
}
