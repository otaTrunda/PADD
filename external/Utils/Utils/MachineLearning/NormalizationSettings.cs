using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Transformations;

namespace Utils.MachineLearning
{
	public enum NormalizationType
	{
		Covariance,
		Variance,
		none
	}

	public class NormalizationSettings
	{
		[JsonPropertyAttribute]
		[JsonConverter(typeof(StringEnumConverter))]
		private NormalizationType inputTransformation;
		[JsonPropertyAttribute]
		[JsonConverter(typeof(StringEnumConverter))]
		private TargetTransformationType inputKernel;
		[JsonPropertyAttribute]
		[JsonConverter(typeof(StringEnumConverter))]
		private NormalizationType outputTransformation;
		[JsonPropertyAttribute]
		[JsonConverter(typeof(StringEnumConverter))]
		private TargetTransformationType outputKernel;

		[JsonIgnore]
		IInvertibleTransformationFactory inputTransformationType = null;
		[JsonIgnore]
		public IInvertibleTransformationFactory InputTransformationType
		{
			get
			{
				if (inputTransformationType == null)
				{
					inputTransformationType = new CompoundTransformationFactory(
						new FunctionalTransformationFactory(inputKernel),
						normalizationTypeToObject(inputTransformation)
					);
				}
				return inputTransformationType;
			}
		}
		[JsonIgnore]
		IInvertibleTransformationFactory outputTransformationType;
		[JsonIgnore]
		public IInvertibleTransformationFactory OutputTransformationType
		{
			get
			{
				if (outputTransformationType == null)
				{
					outputTransformationType = new CompoundTransformationFactory(
						new FunctionalTransformationFactory(outputKernel),
						normalizationTypeToObject(outputTransformation)
					);
				}
				return outputTransformationType;
			}
		}
		public NormalizationSettings(
			NormalizationType inputTransformation,
			TargetTransformationType inputKernel,
			NormalizationType outputTransformation,
			TargetTransformationType outputKernel
		) {
			this.inputTransformation = inputTransformation;
			this.inputKernel = inputKernel;
			this.outputTransformation = outputTransformation;
			this.outputKernel = outputKernel;
			/*this.InputTransformationType = new CompoundTransformationFactory(
				new FunctionalTransformationFactory(inputKernel),
				normalizationTypeToObject(inputTransformation));
			this.OutputTransformationType =
			new CompoundTransformationFactory(
				new FunctionalTransformationFactory(outputKernel),
				normalizationTypeToObject(outputTransformation));*/
		}

		private static Lazy<NormalizationSettings> variance = new Lazy<NormalizationSettings>(() => new NormalizationSettings(NormalizationType.Variance, TargetTransformationType.none, NormalizationType.Variance, TargetTransformationType.none)),
			covariance = new Lazy<NormalizationSettings>(() => new NormalizationSettings(NormalizationType.Covariance, TargetTransformationType.none, NormalizationType.Covariance, TargetTransformationType.none)),
			classification = new Lazy<NormalizationSettings>(() => new NormalizationSettings(NormalizationType.Variance, TargetTransformationType.none, NormalizationType.none, TargetTransformationType.none)),
			none = new Lazy<NormalizationSettings>(() => new NormalizationSettings(NormalizationType.none, TargetTransformationType.none, NormalizationType.none, TargetTransformationType.none));

		public static NormalizationSettings Variance => variance.Value;
		public static NormalizationSettings Covariance => covariance.Value;
		public static NormalizationSettings None => none.Value;

		public static NormalizationSettings Classification => classification.Value;

		public static IInvertibleTransformationFactory normalizationTypeToObject(NormalizationType type)
		{
			switch (type)
			{
				case NormalizationType.Covariance:
					return CovariancesStandartizationWithFilter.Singleton;
				case NormalizationType.none:
					return IdentityTransformationFactory.Singleton;
				case NormalizationType.Variance:
					return UnitVariancesStandardization.Singleton;
				default:
					throw new NotImplementedException();
			}
		}
	}
}
