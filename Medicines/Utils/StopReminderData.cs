using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Medicines.Utils
{
    /// <summary>Content of the button that stops the reminders of a dose. The dose is included so an old button can't stop a newer one.</summary>
    public record StopReminderData(Guid ScheduleId, DateTimeOffset Dose)
    {
        private const string Prefix = "stop";

        /// <summary>Telegram accepts at most 64 bytes.</summary>
        public string ToCallbackData() => $"{Prefix}:{ScheduleId:N}:{Dose.ToUnixTimeSeconds()}";

        public static bool TryParse(string? text, [NotNullWhen(true)] out StopReminderData? data)
        {
            data = null;

            var parts = text?.Split(':');

            if (parts is not [Prefix, var id, var dose]
                || !Guid.TryParseExact(id, "N", out var scheduleId)
                || !uint.TryParse(dose, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
                return false;

            data = new StopReminderData(scheduleId, DateTimeOffset.FromUnixTimeSeconds(seconds));
            return true;
        }
    }
}
