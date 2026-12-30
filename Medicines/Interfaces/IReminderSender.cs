using Medicines.Utils;

namespace Medicines.Interfaces
{
    public interface IReminderSender
    {
        /// <param name="silent">The user still receives the notification, but without sound.</param>
        /// <param name="stopButton">Adds a button that stops the reminders of this dose, or no button if null.</param>
        Task SendAsync(long userId, string text, bool silent, StopReminderData? stopButton, CancellationToken cancellationToken);
    }
}
