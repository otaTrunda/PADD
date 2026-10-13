using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.TimeSeries
{
	[Serializable]
	public abstract class TimeSerieUnaryOperator<T>
	{
		public abstract TimeSerie<T> Apply(TimeSerie<T> argument);
	}

	public abstract class TimeSerieBinaryOperator<T>
	{
		public abstract TimeSerie<T> Apply(TimeSerie<T> firstArgument, TimeSerie<T> secondArgument);
	}

	/// <summary>
	/// Computes the rate of change between successive elements in the serie. It assumes that all elements are positive. Result[i] = (input[i]-input[i-1]) / input[i-1]
	/// </summary>
	public class RateOfChange : TimeSerieUnaryOperator<double>
	{
		private static ValueRecord<double> rate(ValueRecord<double> current, ValueRecord<double> older)
			=> new ValueRecord<double>(current.timeStamp, (current.value - older.value) / older.value);

		public override TimeSerie<double> Apply(TimeSerie<double> argument)
			=> new TimeSerie<double>(argument.Skip(1).Zip(argument, rate).ToList(), "r " + argument.Name);

		public RateOfChange() { }
	}

	[Serializable]
	public class MovingAverage : TimeSerieUnaryOperator<double>
	{
		readonly int windowSize = 5;

		public override TimeSerie<double> Apply(TimeSerie<double> argument)
		{
			var serie = new List<ValueRecord<double>>();
			if (argument.NRecords < windowSize) throw new NotImplementedException();
			double sum = 0d;
			for (int i = 0; i < windowSize; i++)
				sum += argument[i].value;
			for (int i = windowSize - 1; i < argument.NRecords - 1; i++)
			{
				serie.Add(new ValueRecord<double>(argument[i].timeStamp, sum / windowSize));
				sum += argument[i + 1].value;
				sum -= argument[i - windowSize + 1].value;
			}
			serie.Add(new ValueRecord<double>(argument[argument.NRecords - 1].timeStamp, sum / windowSize));
			return new TimeSerie<double>(serie, $"MA({windowSize}) of {argument.Name}");
		}

		public MovingAverage(int windowSize = 5)
		{
			this.windowSize = windowSize;
		}
	}

	public class ExponentialSmoothing : TimeSerieUnaryOperator<double>
	{
		readonly double discountFactor;
		readonly string label;

		public override TimeSerie<double> Apply(TimeSerie<double> argument)
		{
			var serie = new List<ValueRecord<double>>();
			serie.Add(new ValueRecord<double>(argument[0].timeStamp, argument[0].value));
			double smoothedValue = argument[0].value;
			for (int i = 1; i < argument.NRecords; i++)
			{
				smoothedValue = discountFactor * smoothedValue + (1 - discountFactor) * argument[i].value;
				serie.Add(new ValueRecord<double>(argument[i].timeStamp, smoothedValue));
			}
			return new TimeSerie<double>(serie, $"Ex({label}) of {argument.Name}");
		}

		private ExponentialSmoothing(double discountFactor, string label)
		{
			this.discountFactor = discountFactor;
			this.label = label;
		}

		public static ExponentialSmoothing FromDiscountFactor(double q)
		=> new ExponentialSmoothing(
			q,
			$"q={q}"
		);

		public static ExponentialSmoothing FromMean(double numberOfDays)
		=> new ExponentialSmoothing(
			1 - 1.0 / (numberOfDays + 1),
			$"mean={numberOfDays}"
		);

		public static ExponentialSmoothing FromMedian(double numberOfDays)
		=> new ExponentialSmoothing(
			Math.Pow(0.5, 1.0 / numberOfDays),
			$"median={numberOfDays}"
		);
	}

	public class Difference : TimeSerieUnaryOperator<double>
	{
		readonly int extent;

		public override TimeSerie<double> Apply(TimeSerie<double> argument)
		{
			var result = new List<ValueRecord<double>>();
			if (argument.NRecords < extent) throw new ArgumentException();
			for (int i = extent; i < argument.NRecords; i++)
			{
				result.Add(new ValueRecord<double>(argument[i].timeStamp, argument[i].value - argument[i - extent].value));
			}
			return new TimeSerie<double>(result, $"differences of {argument.Name}");
		}

		public Difference(int extent = 1)
		{
			this.extent = extent;
		}
	}

	/// <summary>
	/// Applies the given function on all pairs of values that have distance of "extent". E.g. for function "(a,b) => a-b" and "extent = 1" it acts like the standard difference
	/// </summary>
	public class FoldOperator : TimeSerieUnaryOperator<double>
	{
		readonly int extent;
		readonly Func<double, double, double> foldFunction;

		public override TimeSerie<double> Apply(TimeSerie<double> argument)
		{
			var result = new List<ValueRecord<double>>();
			if (argument.NRecords < extent) throw new NotImplementedException();
			for (int i = extent; i < argument.NRecords; i++)
			{
				result.Add(new ValueRecord<double>(argument[i].timeStamp, foldFunction(argument[i].value, argument[i - extent].value)));
			}
			return new TimeSerie<double>(result, $"f(x_i, x_i-{extent}) of {argument.Name}");
		}

		/// <summary>
		/// Computes specified binary function over pairs of values in the series. The function takes two values from the series - older one and current one, computes the result and stores it
		/// in the returned serie. E.g. "(a,b) => a-b" represents standard difference, "(a, b) => (a - b) / b" computes relative difference ect.
		/// </summary>
		/// <param name="objFunc">The first parameter is the newer value, second paremeter is the older value.</param>
		/// <param name="extent">Distance between older value and newer value.</param>
		public FoldOperator(Func<double, double, double> objFunc, int extent = 1)
		{
			this.foldFunction = objFunc;
			this.extent = extent;
		}
	}

	/// <summary>
	/// The same behavior should be achieved by "serie.Select(...)"
	/// </summary>
	public class ProjectionOperator : TimeSerieUnaryOperator<double>
	{
		readonly Func<double, double> projectionFunction;

		public override TimeSerie<double> Apply(TimeSerie<double> argument)
		=> new TimeSerie<double>(argument.Select(rec =>
			new ValueRecord<double>(rec.timeStamp, projectionFunction(rec.value))
		).ToList(), $"f(x) of {argument.Name}");

		public ProjectionOperator(Func<double, double> projectionFunction)
		{
			this.projectionFunction = projectionFunction;
		}
	}

	/// <summary>
	/// The same behavior should be achieved by "serie.Select(...)"
	/// </summary>
	public class DivideOperator : TimeSerieBinaryOperator<double>
	{
		private static ValueRecord<double> divideRecords(
			ValueRecord<double> a,
			ValueRecord<double> b
		) {
			if (a.timeStamp != b.timeStamp)
				throw new ArgumentException();
			return new ValueRecord<double>(a.timeStamp, a.value / b.value);
		}

		public override TimeSerie<double> Apply(
			TimeSerie<double> firstArgument,
			TimeSerie<double> secondArgument)
		{
			var intersection = Utils.Algorithms.SetAlgorithms.Intersection(
				firstArgument.Dates,
				secondArgument.Dates
			);
			var missingValuesPolicy = ForceExactDates<double>.Singleton;
			return new TimeSerie<double>(
				firstArgument
				.Resample(intersection, missingValuesPolicy)
				.Zip(
					secondArgument.Resample(intersection, missingValuesPolicy),
					divideRecords
				).ToList(),
				firstArgument.Name + " / " + secondArgument.Name
			);
		}

		public DivideOperator()
		{
		}
	}
}
