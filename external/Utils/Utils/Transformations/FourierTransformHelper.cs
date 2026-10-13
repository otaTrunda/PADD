using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MathNet.Numerics.IntegralTransforms;
using MathNet.Numerics;
using Utils.ExtensionMethods;

namespace Utils.Transformations
{
	public static class FourierTransformHelper
	{
		/// <summary>
		/// Gets an array of Fourier spectrum for given real-valued data. Doesn't modify the input.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static Complex32[] GetFourierSpectrum(IList<float> data)
		{
			var complexData = data.Select(x => new Complex32(x, 0)).ToArray();
			Fourier.Forward(complexData);
			return complexData;
		}

		/// <summary>
		/// Gets an array of Fourier spectrum for given real-valued data. Doesn't modify the input.
		/// </summary>
		/// <param name="data"></param>
		/// <returns></returns>
		public static Complex32[] GetFourierSpectrum(float[] data)
		{
			var complexData = data.ToComplex32();
			Fourier.Forward(complexData);
			return complexData;
		}

		public static Complex32[] CropFirstPartOfTheSpectrum(Complex32[] spectrum, int elementsToCrop)
		{
			Complex32[] res = new Complex32[spectrum.Length];
			for (int i = 0; i < spectrum.Length; i++)
			{
				if (i > elementsToCrop && i < spectrum.Length - elementsToCrop)
					res[i] = spectrum[i];
			}
			return res;
		}

		/// <summary>
		/// Extends the spectrum such that it can be used to predict values for larger interval (i.e. extrapolate). The size of the new spectrum will be size of the original <paramref name="spectrum"/> times <paramref name="coefficient"/>.
		/// Doesn't modify the input.
		/// </summary>
		/// <param name="coefficient"></param>
		/// <returns></returns>
		public static Complex32[] ExtendFourierSpectrum(Complex32[] spectrum, int coefficient = 2)
		{
			Complex32[] result = new Complex32[spectrum.Length * coefficient];
			int inputIndex = 0, resultIndex = 0;
			while(resultIndex < result.Length)
			{
				var spectralVal = spectrum[inputIndex++];
				result[resultIndex++] = new Complex32((float)(spectralVal.Real * Math.Sqrt(coefficient)), (float)(spectralVal.Imaginary * Math.Sqrt(coefficient)));
				for (int i = 0; i < coefficient - 1; i++)
				{
					result[resultIndex++] = new Complex32(0, 0);
				}
				
			}
			return result;
		}

		/// <summary>
		/// Extends the spectrum such that it can be used to predict values for larger interval (i.e. extrapolate). The size of the new spectrum is determined automatically based on size of period of the serie. 
		/// It will always be larger than the original.
		/// Doesn't modify the input.
		/// </summary>
		/// <param name="coefficient"></param>
		/// <returns></returns>
		public static Complex32[] ExtendFourierSpectrum(IList<float> serie)
		{
			var seriePeriod = EstimateSeriePeriod(serie);
			var toTake = (serie.Count / seriePeriod) * seriePeriod;
			var newSerie = serie.Take(toTake).ToArray();
			var spectrum = GetFourierSpectrum(newSerie);
			return ExtendFourierSpectrum(spectrum);
		}

		/// <summary>
		/// Returns an estimate of a period of given series. In the case the series is not periodic, or only a small part of it is observed (not enough to discover the period creditably)
		/// this returns some large meaningless number. For this method to be reasonably accurate, at least 20 periods should be present in the serie.
		/// </summary>
		/// <param name="coefficient"></param>
		/// <returns></returns>
		public static int EstimateSeriePeriod(IList<float> serie)
		{
			List<double> subSeriesLengths = new List<double> { 0.5d, 0.55d, 0.67, 0.75d, 0.83d, 1d, 0.6d, 0.65d, 0.77, 0.85d, 0.93d, 0.91d };
			List<double> periodsFound = new List<double>();
			foreach (var item in subSeriesLengths)
			{
				var subserie = serie.Take((int)(serie.Count * item)).ToArray();
				var periods = GetSignificantPeriods(GetFourierSpectrum(subserie)).Select(x => (double)subserie.Length / x.Item2);
				periodsFound.AddRange(periods);
			}
			double expectedNPeriods = periodsFound.Count / (0.0 + subSeriesLengths.Count);
			var periodsClustered = Cluster.CreateClusterAnalysis(periodsFound.ToArray(), expectedNPeriods);
			var realPeriods = periodsClustered.Select(x => (long)Math.Round(x)).ToList();
//#warning this is just for testing purposes
			//return 20;
			return (int)Euclid.LeastCommonMultiple(realPeriods);
		}

		/// <summary>
		/// Cuts the spectrum. Replaces with zeros those elements that have another element with larger magnitude near them. Elements are considered "near" if their distance is less than or equal to <paramref name="windowRadius"/>.
		/// Doesn't modify the input.
		/// </summary>
		/// <param name="coefficient"></param>
		/// <returns></returns>
		public static Complex32[] CutFourierSpectrum(Complex32[] spectrum, int windowRadius = 2)
		{
			Complex32[] result = new Complex32[spectrum.Length],
				inputSpectrumMirrored = GetMirroredSpectrum(spectrum);
			for (int i = 0; i < spectrum.Length; i++)
			{
				double maxMagnitude = inputSpectrumMirrored.TakeRange(i - windowRadius, windowRadius * 2 + 1).Max(x => x.Magnitude);
				if (inputSpectrumMirrored[i].Magnitude >= maxMagnitude)
					result[i] = inputSpectrumMirrored[i];
			}
			return result;
		}

		/// <summary>
		/// Mirrors the spectrum - i.e. replaces each element by maximum of the element and its alias.
		/// Doesn't modify the input.
		/// </summary>
		/// <param name="coefficient"></param>
		/// <returns></returns>
		public static Complex32[] GetMirroredSpectrum(Complex32[] spectrum)
		{
			return 1.ForAll(x => new Complex32(0, 0)).Concat(Enumerable.Range(1, spectrum.Length-1).Select(x => spectrum[x].Magnitude > spectrum[spectrum.Length - x].Magnitude ? spectrum[x] : spectrum[spectrum.Length - x])).ToArray();
		}

		/// <summary>
		/// Returns significant periods found in given serie. The first item in the tuple is magnitude - i.e. significance, the other is index in the <paramref name="spectrum"/>.
		/// </summary>
		/// <param name="spectrum"></param>
		/// <param name="significance"></param>
		/// <returns></returns>
		public static List<(float, int)> GetSignificantPeriods(Complex32[] spectrum, int significance = 2)
		{
			double minimalMagnitude = 1d;
			var newSpectrum = CutFourierSpectrum(spectrum, 2);
			var res = newSpectrum.Select((x, i) => (x, i)).Take(spectrum.Length/2 + 1).Where(x => x.x.Magnitude > 0).OrderByDescending(x => x.x.Magnitude);
			//return res.Select(x => spectrum.Length / (double)x).ToList();
			return res.Select(x => (x.x.Magnitude, x.i)).TakeWhile(x => x.Magnitude >= minimalMagnitude).Where(x => x.i != 0).ToList();
		}

		/// <summary>
		/// Returns result of inverse Fourier transform of given spectrum. Only real part is returned. If you created the spectrum from real-valued data, then this will be sufficient since the complex-part of the result would be 0 anyway.
		/// The size of the result will be the same as the size of <paramref name="spectrum"/>. If you need to predict the serie further to the future (i.e. get more values) you must extend the spectrum first.
		/// Doesn't modify the input.
		/// </summary>
		/// <param name="spectrum"></param>
		/// <param name="percentageOfMostRelevantToUse">Only the specified percentage of spectral values with the largest magnitudes will be used. If set to 1, all values will be used leading to very accurate fit. 
		/// Smaller values will produce smoother and less accurate result. Reasonable values are between 0.1 and 1.</param>
		/// <returns></returns>
		public static float[] GetFourierInverseReal(Complex32[] spectrum, double percentageOfMostRelevantToUse = 1f)
		{
			if (percentageOfMostRelevantToUse > 1 || percentageOfMostRelevantToUse <= 0)
				throw new ArgumentException();

			Complex32[] compResult = null;
			if (percentageOfMostRelevantToUse == 1)
				compResult = spectrum.ToArray();
			else
			{
				float requiredMagnitude = spectrum.Select(x => x.Magnitude).OrderByDescending(x => x).Concat(Enumerable.Repeat(0f, 1)).Skip((int)(spectrum.Length * percentageOfMostRelevantToUse)).First();
				compResult = spectrum.Select(x => x.Magnitude > requiredMagnitude ? x : new Complex32(0, 0)).ToArray();
			}
			Fourier.Inverse(compResult);
			var res = compResult.Select(x => x.Real).ToArray();
			return res;
		}

	}
}
