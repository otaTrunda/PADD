
namespace PAD.Planner.Heuristics
{
    /// <summary>
    /// Topmost interface for heuristics capable of being evaluated by search algorithms. Evaluates only abstracted search nodes.
    /// </summary>
    public interface ISearchableHeuristic
    {
        /// <summary>
        /// Gets the heuristic value for the given search node.
        /// </summary>
        /// <param name="node">Node to be evaluated.</param>
        /// <returns>Heuristic value for the specified node.</returns>
        double GetValue(ISearchNode node);

        /// <summary>
        /// Gets the heuristic value for the given search node, reached from the given predecessor by the given operator.
        /// </summary>
        /// <param name="node">Node to be evaluated.</param>
        /// <param name="predecessor">Preceding node (null for the initial node).</param>
        /// <param name="appliedOperator">Applied operator from the preceding node (null for the initial node).</param>
        /// <returns>Heuristic value for the specified node.</returns>
        double GetValue(ISearchNode node, ISearchNode predecessor, IOperator appliedOperator);

        /// <summary>
        /// Gives the heuristic a hint for its next evaluation, e.g. the value of another heuristic on the same node.
        /// </summary>
        /// <param name="heuristicValue">Hint value.</param>
        void SetNextCallHint(double heuristicValue);

        /// <summary>
        /// Gets the heuristic description.
        /// </summary>
        /// <returns>Heuristic description.</returns>
        string GetDescription();
    }
}
