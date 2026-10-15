namespace PADD_Support.KnowledgeExtraction
{
	/// <summary>
	/// SAS state that carries data computed by a heuristic for it, so that it is computed only once per state (thesis, section 4.5.1:
	/// the data is stored together with the state when it is added to the open list).
	///
	/// PAD creates successors by <see cref="Clone"/>, so when the search starts from a <see cref="StateWithFeatures"/>, all generated
	/// states are <see cref="StateWithFeatures"/> too. A clone doesn't take over the data. Equality and hash code depend only on the
	/// values of the variables, as in the base class.
	/// </summary>
	public class StateWithFeatures : PAD.Planner.SAS.State
	{
		/// <summary>
		/// Features of the state (as used by the heuristic), null if not computed yet.
		/// </summary>
		public float[] Features;

		/// <summary>
		/// Heuristic value of the state, NaN if not computed yet.
		/// </summary>
		public double HeuristicValue = double.NaN;

		public StateWithFeatures(params int[] values) : base(values)
		{
		}

		public StateWithFeatures(PAD.Planner.SAS.IState state) : base(state.GetAllValues())
		{
		}

		public override PAD.Planner.IState Clone()
		{
			return new StateWithFeatures(Values);
		}
	}
}
