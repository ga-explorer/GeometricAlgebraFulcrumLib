namespace GeometricAlgebraFulcrumLib.Modeling.Morphogenesis;

/// <summary>
/// Represents an autonomous element acting as a biological cell.
/// It has no global awareness of the array, only a localized target and simple rules.
/// </summary>
public class Agent
{
    public int Value { get; private set; }
    public int CurrentIndex { get; set; }
    public int TargetIndex { get; set; }
    public bool IsDamaged { get; private set; }

    /// <summary>
    /// Initializes a new autonomous sorting agent.
    /// </summary>
    /// <param name="value">The numerical value of the agent.</param>
    /// <param name="startIndex">The agent's initial physical position.</param>
    /// <param name="isDamaged">If true, simulates hardware fault; the agent cannot initiate actions.</param>
    public Agent(int value, int startIndex, bool isDamaged = false)
    {
        Value = value;
        CurrentIndex = startIndex;
        TargetIndex = 0; // Per the paper, Selection Sort agents start targeting the far-left (index 0)
        IsDamaged = isDamaged;
    }

    /// <summary>
    /// Executes the localized rule for Cell-View Selection Sort.
    /// </summary>
    /// <param name="environment">The shared physical space (array) the agents exist within.</param>
    public void Act(Agent[] environment)
    {
        // Damaged agents cannot initiate actions, though they can still be moved by healthy agents.
        if (IsDamaged) return;

        // The agent looks at the cell currently occupying its ideal position.
        var occupant = environment[TargetIndex];

        // If the active cell is smaller than the occupant, they swap.
        if (Value < occupant.Value)
        {
            // Execute swap in the physical environment
            var tempIndex = CurrentIndex;

            environment[CurrentIndex] = occupant;
            environment[TargetIndex] = this;

            // Update internal spatial awareness for both agents
            occupant.CurrentIndex = tempIndex;
            CurrentIndex = TargetIndex;
        }
        else if (Value > occupant.Value)
        {
            // If not smaller, update ideal target position one step to the right.
            if (TargetIndex < environment.Length - 1)
            {
                TargetIndex++;
            }
        }
        // If values are equal, no action is taken to prevent infinite swapping.
    }
}