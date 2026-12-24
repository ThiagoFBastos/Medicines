namespace Medicines.Interfaces
{
    public interface IReminderSender
    {
        Task SendAsync(long userId, string text, CancellationToken cancellationToken);
    }
}
