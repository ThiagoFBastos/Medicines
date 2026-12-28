using Medicines.Interfaces;
using Medicines.Utils;
using Microsoft.Extensions.Options;
using Telegram.Bot;

namespace Medicines.Services
{
    /// <summary>Uses its own client because it only sends: a second <see cref="TelegramBotService"/> would start another polling.</summary>
    public class TelegramReminderSender : IReminderSender
    {
        private readonly TelegramBotClient _bot;

        public TelegramReminderSender(IOptions<TelegramBotOptions> options)
        {
            _bot = new TelegramBotClient(options.Value.Token);
        }

        // In a private chat the chat id is the user id
        public Task SendAsync(long userId, string text, bool silent, CancellationToken cancellationToken)
            => _bot.SendMessage(userId, text, disableNotification: silent, cancellationToken: cancellationToken);
    }
}
