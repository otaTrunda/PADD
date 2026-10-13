using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.ExtensionMethods;
using UtilsNetStandard.ExtensionMethods;

namespace Utils
{
	[Serializable]
	public class NNContinueConditionFactory
	{
		public string unusedCondition { get; set; }
		public NNContinueConditionFactory(NN_ContinueCondition continueCondition)
		{
			this.unusedCondition = continueCondition.Serialize();
		}
		public NN_ContinueCondition GetNewCondition()
		{
			return NN_ContinueCondition.Deserialize(unusedCondition);
		}
	}

	public abstract class NN_ContinueCondition
	{
		[JsonProperty(Order = -2)]
		public abstract string Type { get; }
		protected int epoch;
		public virtual void NextIteration()
		{
			epoch++;
		}
		public abstract string Serialize();

		private static NN_ContinueCondition deserialize(Queue<string> tokens)
		{
			switch (tokens.Dequeue())
			{
				case "MaxTime":
					return new NNMaxTime(double.Parse(tokens.Dequeue()));
				case "MaxEpochs":
					return new NNMaxEpochs(int.Parse(tokens.Dequeue()));
				case "TestError":
					return new TestErrorCondition(double.Parse(tokens.Dequeue()));
				case "NoIncrease":
					return new NoIncreaseCondition(int.Parse(tokens.Dequeue()));
				case "&":
					return new AndCondition(
						Enumerable.Range(0, int.Parse(tokens.Dequeue()))
						.Select(_ => deserialize(tokens)).ToArray()
					);
				case "|":
					return new OrCondition(
						Enumerable.Range(0, int.Parse(tokens.Dequeue()))
						.Select(_ => deserialize(tokens)).ToArray()
					);
				case "!":
					return new NegatedCondition(
						deserialize(tokens)
					);
				default:
					throw new NotImplementedException();
			}
		}
		public static NN_ContinueCondition Deserialize(string serializedString)
		{
			var tokensQueue = new Queue<string>(serializedString.Split(' '));
			var res = deserialize(tokensQueue);
			if (tokensQueue.Count != 0)
				throw new ArgumentException();
			return res;
		}
		public abstract bool Continue();
		public virtual void ErrorImproved()
		{ }
		public virtual void AddTestErrorValue(double testError) { }
		public virtual void AddTrainErrorValue(double trainError) { }

		public static NN_ContinueCondition ParseAbstract(dynamic obj)
		{
			if (obj.unusedCondition != null)
			{
				return Deserialize((string)obj.unusedCondition);
			}
			// The code bellow is not used.
			// even though it is better and newer than text serialized condition! ??
			switch ((string)obj.Type)
			{
				case NNMaxEpochs.TypeName:
					return NNMaxEpochs.Parse(obj);
				case TestErrorCondition.TypeName:
					return TestErrorCondition.Parse(obj);
				case NegatedCondition.TypeName:
					return NegatedCondition.Parse(obj);
				case NoIncreaseCondition.TypeName:
					return NoIncreaseCondition.Parse(obj);
				case AndCondition.TypeName:
					return AndCondition.Parse(obj);
				case OrCondition.TypeName:
					return OrCondition.Parse(obj);
				case NNMaxTime.TypeName:
					return NNMaxTime.Parse(obj);
				default:
					throw new NotImplementedException();
			}
		}
	}
	[Serializable]
	public class NNMaxEpochs : NN_ContinueCondition
	{
		public readonly int NEpochs;
		public NNMaxEpochs(int nEpochs)
		{
			this.NEpochs = nEpochs;
		}

		public const string TypeName = "MaxEpochs";
		public override string Type => TypeName;

		public override string Serialize()
		=>
			"MaxEpochs " + NEpochs;
		public override bool Continue()
		{
			return epoch < NEpochs;
		}
		public override string ToString()
		{
			return Serialize();
		}

		internal static NN_ContinueCondition Parse(dynamic obj)
		{
			return new NNMaxEpochs((int)obj.NEpochs);
		}
	}
	[Serializable]
	public class TestErrorCondition : NN_ContinueCondition
	{
		private double lastTestError;
		public double GoalTestError { get; }
		public TestErrorCondition(double goalTestError)
		{
			this.GoalTestError = goalTestError;
		}

		public const string TypeName = "TestError";
		public override string Type => TypeName;

		public override string Serialize()
		=>
			"TestError " + GoalTestError;

		public override void AddTestErrorValue(double testError)
		{
			lastTestError = testError;
		}

		public override bool Continue()
		{
			return lastTestError > GoalTestError;
		}

		internal static NN_ContinueCondition Parse(dynamic obj)
		{
			return new TestErrorCondition(
				(double)obj.GoalTestError
			);
		}
	}
	[Serializable]
	public class NegatedCondition : NN_ContinueCondition
	{
		public NN_ContinueCondition InnerCondition { get; }

		public const string TypeName = "NegatedCondition";
		public override string Type => TypeName;

		public NegatedCondition(NN_ContinueCondition innerCondition)
		{
			this.InnerCondition = innerCondition;
		}

		public override string Serialize()
		=>
			"! " + InnerCondition.Serialize();

		public override bool Continue()
		{
			return !InnerCondition.Continue();
		}
		public override void NextIteration()
		{
			base.NextIteration();
			InnerCondition.NextIteration();
		}
		public override void AddTestErrorValue(double testError)
		{
			InnerCondition.AddTestErrorValue(testError);
		}
		public override void AddTrainErrorValue(double trainError)
		{
			InnerCondition.AddTrainErrorValue(trainError);
		}

		internal static NN_ContinueCondition Parse(dynamic obj)
		{
			return new NegatedCondition(
				NN_ContinueCondition.ParseAbstract(obj.InnerCondition)
			);
		}
	}
	[Serializable]
	public class NoIncreaseCondition : NN_ContinueCondition
	{
		private int stopAtEpoch;
		public int NEpochsWithoutIncrease { get; }

		public const string TypeName = "NoIncreaseCondition";
		public override string Type => TypeName;

		public NoIncreaseCondition(int nEpochsWithoutIncrease)
		{
			this.NEpochsWithoutIncrease = nEpochsWithoutIncrease;
			this.stopAtEpoch = nEpochsWithoutIncrease;
		}

		public override string Serialize()
		=>
			"NoIncrease " + NEpochsWithoutIncrease;
		public override void ErrorImproved()
		{
			stopAtEpoch = epoch + NEpochsWithoutIncrease;
		}
		public override bool Continue()
		{
			return epoch < stopAtEpoch;
		}

		internal static NN_ContinueCondition Parse(dynamic obj)
		{
			return new NoIncreaseCondition(
				(int)obj.NEpochsWithoutIncrease
			);
		}
	}
	[Serializable]
	public class AndCondition : NN_ContinueCondition
	{
		public NN_ContinueCondition[] InnerConditions { get; }

		public const string TypeName = "AndCondition";
		public override string Type => TypeName;

		public AndCondition(params NN_ContinueCondition[] innerStopConditions)
		{
			this.InnerConditions = innerStopConditions;
		}

		public override string Serialize()
		=>
			$"& {InnerConditions.Length} "
			+ string.Join(" ", InnerConditions.Select(cond => cond.Serialize()));

		public override bool Continue()
		=>
			InnerConditions.All(cond => cond.Continue());
		public override void ErrorImproved()
		{
			foreach (var innerCondition in InnerConditions)
				innerCondition.ErrorImproved();
		}
		public override void AddTestErrorValue(double testError)
		{
			foreach (var innerCondition in InnerConditions)
				innerCondition.AddTestErrorValue(testError);
		}
		public override void AddTrainErrorValue(double trainError)
		{
			foreach (var innerCondition in InnerConditions)
				innerCondition.AddTrainErrorValue(trainError);
		}
		public override void NextIteration()
		{
			base.NextIteration();
			foreach (var innerCondition in InnerConditions)
			{
				innerCondition.NextIteration();
			}
		}

		internal static NN_ContinueCondition Parse(dynamic obj)
		{
			return new AndCondition(
				((JArray)obj.InnerConditions).Map(NN_ContinueCondition.ParseAbstract)
			);
		}
	}
	[Serializable]
	public class OrCondition : NN_ContinueCondition
	{
		public NN_ContinueCondition[] InnerConditions { get; }

		public const string TypeName = "OrCondition";
		public override string Type => TypeName;

		public OrCondition(params NN_ContinueCondition[] innerStopConditions)
		{
			this.InnerConditions = innerStopConditions;
		}
		public override string Serialize()
		=>
			$"| {InnerConditions.Length} "
			+ string.Join(" ", InnerConditions.Select(cond => cond.Serialize()));
		public override bool Continue()
		=>
			!InnerConditions.All(cond => !cond.Continue());

		public override void ErrorImproved()
		{
			foreach (var innerCondition in InnerConditions)
				innerCondition.ErrorImproved();
		}
		public override void AddTestErrorValue(double testError)
		{
			foreach (var innerCondition in InnerConditions)
				innerCondition.AddTestErrorValue(testError);
		}
		public override void AddTrainErrorValue(double trainError)
		{
			foreach (var innerCondition in InnerConditions)
				innerCondition.AddTrainErrorValue(trainError);
		}
		public override void NextIteration()
		{
			base.NextIteration();
			foreach (var innerCondition in InnerConditions)
			{
				innerCondition.NextIteration();
			}
		}

		internal static NN_ContinueCondition Parse(dynamic obj)
		{
			return new OrCondition(
				((JArray)obj.InnerConditions).Map(NN_ContinueCondition.ParseAbstract)
			);
		}
	}
	[Serializable]
	public class NNMaxTime : NN_ContinueCondition
	{
		public readonly TimeSpan maxTime;
		private bool hasStarted = false;
		[NonSerialized()] private System.Diagnostics.Stopwatch watch;

		public NNMaxTime(double minutes)
		{
			this.maxTime = TimeSpan.FromMinutes(minutes);
		}

		public const string TypeName = "MaxTime";
		public override string Type => TypeName;

		public override string Serialize()
		=>
			"MaxTime " + maxTime.TotalMinutes;
		public override bool Continue()
		{
			if (!hasStarted)
			{
				watch = System.Diagnostics.Stopwatch.StartNew();
				hasStarted = true;
				return true;
			}

			return watch.Elapsed < maxTime;
		}
		public override string ToString()
		{
			return Serialize();
		}

		internal static NN_ContinueCondition Parse(dynamic obj)
		{
			return new NNMaxTime(TimeSpan.Parse((string)obj.maxTime).TotalMinutes);
		}
	}
}
