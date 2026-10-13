using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utils.Transformations
{
	/// <summary>
	/// Maps given interval into another interval.
	/// </summary>
	public abstract class Mapping
	{
		protected double inputMin, inputMax, outputMin, outputMax;

		public abstract double getVal(double inputVal);

		protected Mapping(double inputMin, double inputMax, double outputMin, double outputMax)
		{
			this.inputMin = inputMin;
			this.inputMax = inputMax;
			this.outputMin = outputMin;
			this.outputMax = outputMax;
		}
	}

	/// <summary>
	/// Maps given interval into another interval linearly.
	/// </summary>
	public class LinearMapping : Mapping
	{
		private double A, B;

		public override double getVal(double inputVal)
		{
			return A * inputVal + B;
		}

		public LinearMapping(double inputMin, double inputMax, double outputMin, double outputMax)
			:base(inputMin, inputMax, outputMin, outputMax)
		{
			A = (outputMax - outputMin) / (inputMax - inputMin);
			B = (inputMax * outputMin - inputMin * outputMax) / (inputMax - inputMin);
		}
	}

	/// <summary>
	/// Maps given interval into another interval in a logarithmic manner.
	/// </summary>
	public class LogMapping : Mapping
	{
		private double A, B, C;

		public override double getVal(double inputVal)
		{
			return A * Math.Log(inputVal - B) + C;
		}

		public LogMapping(double inputMin, double inputMax, double outputMin, double outputMax)
			: base(inputMin, inputMax, outputMin, outputMax)
		{
			A = (outputMax - outputMin) / Math.Log(inputMax - inputMin + 1);
			B = inputMin - 1;
			C = outputMin;

		}
	}

	/// <summary>
	/// Maps given interval into another interval in an exponential manner.
	/// </summary>
	public class ExpMapping : Mapping
	{
		private double A, B, C;

		public override double getVal(double inputVal)
		{
			return A * Math.Exp(inputVal - B) + C;
		}

		public ExpMapping(double inputMin, double inputMax, double outputMin, double outputMax, double exponent = Math.E)
			: base(inputMin, inputMax, outputMin, outputMax)
		{
			A = (outputMax - outputMin) / (Math.Pow(exponent, inputMax - inputMin) - 1);
			B = inputMin;
			C = outputMin - A;
		}
	}
}
