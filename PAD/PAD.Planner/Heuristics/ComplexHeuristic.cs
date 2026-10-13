
namespace PAD.Planner.Heuristics
{
    /// <summary>
    /// Base class for complex PDDL or SAS+ heuristics using the preceding entities to determine the heuristic value.
    /// The evaluation with the predecessor and the applied operator is now provided by the Heuristic base class
    /// (GetValue(state, predecessor, appliedOperator) / GetValueImpl(state, predecessor, appliedOperator)) and used by A* for
    /// all heuristics; this class is kept for compatibility.
    /// </summary>
    public abstract class ComplexHeuristic : Heuristic
    {
    }
}
