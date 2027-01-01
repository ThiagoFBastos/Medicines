using Medicines.Interfaces;

namespace Medicines.Commands
{
    /// <summary>A command whose pills quantity isn't an integer.</summary>
    public record InvalidPillsQuantityCommand(string Quantity): Command;
}
