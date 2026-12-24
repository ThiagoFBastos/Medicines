using Medicines.Interfaces;

namespace Medicines.Commands
{
    public record AddTimeCommand(string Medicine, int Hours, int Minutes): Command;
}
