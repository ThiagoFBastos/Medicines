using Medicines.Interfaces;
using Medicines.Utils;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Types.ReplyMarkups;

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
        public Task SendAsync(long userId, string text, bool silent, StopReminderData? stopButton, CancellationToken cancellationToken)
        {
            var markup = stopButton is null
                ? null
                : new InlineKeyboardMarkup(InlineKeyboardButton.WithCallbackData("🔕 Parar lembrete", stopButton.ToCallbackData()));

            return _bot.SendMessage(userId, text, replyMarkup: markup, disableNotification: silent, cancellationToken: cancellationToken);
        }
    }
}
