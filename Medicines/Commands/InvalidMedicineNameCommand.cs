using Medicines.Interfaces;

namespace Medicines.Commands
{
    /// <summary>A command that would be valid if the medicine name were.</summary>
    public record InvalidMedicineNameCommand(string Medicine): Command;
}
