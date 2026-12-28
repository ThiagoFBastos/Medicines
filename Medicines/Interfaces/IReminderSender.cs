namespace Medicines.Interfaces
{
    public interface IReminderSender
    {
        /// <param name="silent">The user still receives the notification, but without sound.</param>
        Task SendAsync(long userId, string text, bool silent, CancellationToken cancellationToken);
    }
}
