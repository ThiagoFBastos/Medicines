using Medicines.Interfaces;

namespace Medicines.Commands
{
    public record RemoveTimeCommand(string Medicine, int Hours, int Minutes): Command;
}
