using Medicines.Commands;
using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Models;
using Medicines.Utils;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
using Telegram.Bot;
using Telegram.Bot.Extensions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using static System.Net.Mime.MediaTypeNames;

namespace Medicines.Services
{
    public class TelegramBotService: ITelegramBotService
    {
        private readonly CancellationTokenSource _cts;
        private readonly TelegramBotClient _bot;
        private readonly ILogger<TelegramBotService> _logger;
        private readonly TelegramBotOptions _options;
        private readonly IMedicinesService _medicinesService;
        private readonly IUserService _userService;
        private readonly ICommandExtraction _commandExtraction;
        private readonly IReminderService _reminderService;

        public TelegramBotService(ILogger<TelegramBotService> logger, IOptions<TelegramBotOptions> options, IMedicinesService medicinesService, IUserService userService, ICommandExtraction commandExtraction, IReminderService reminderService)
        {
            _logger = logger;
            _cts = new CancellationTokenSource();
            _options = options.Value;
            _bot = new TelegramBotClient(_options.Token, cancellationToken: _cts.Token);

            _bot.OnError += OnError;
            _bot.OnMessage += OnMessage;
            _bot.OnUpdate += OnUpdate;
            _medicinesService = medicinesService;
            _userService = userService;
            _commandExtraction = commandExtraction;
            _reminderService = reminderService;
        }

        private static string FormatTimes(Medicine? medicine)
            => string.Join(", ", medicine?.Schedules.Select(s => s.Time.ToString("HH:mm")) ?? []);

        private async Task Help(Chat chat, UpdateType type, HelpCommand helpCommand)
        {
            await _bot.SendHtml(chat, """
            Os seguintes comandos estão disponíveis:

            • <b>/start [username]</b> - Inicia a interação com o bot e registra o usuário com o nome de usuário especificado.
            • <b>/rename [novo username]</b> - Altera o nome de usuário registrado.
            • <b>/add [remédio] [quantidade] [horário]</b> - Adiciona um remédio com a quantidade especificada e um horário para tomar. Máximo de 1000 comprimidos.
            • <b>/remove [remédio]</b> - Remove um remédio da lista.
            • <b>/lookup [remédio]</b> - Procura por um remédio específico. Se não encontrar, sugere até 5 com nomes parecidos.
            • <b>/list</b> - Exibe a lista de remédios.
            • <b>/pills [remédio] [quantidade]</b> - Adiciona uma quantidade de comprimidos a um remédio existente, ou remove se for negativa. Máximo de 1000 por vez.
            • <b>/addtime [remédio] [horário]</b> - Adiciona mais um horário a um remédio existente.
            • <b>/removetime [remédio] [horário]</b> - Remove um dos horários de um remédio existente.
            • <b>/schedule [remédio] [horário atual] [novo horário]</b> - Troca um horário de um remédio existente. O horário atual pode ser omitido se houver apenas um.
            • <b>/update [remédio] [quantidade]</b> - Define a quantidade de um remédio existente. Máximo de 1000 comprimidos.
            • <b>/help</b> - Exibe esta mensagem de ajuda.

            O lembrete se repete a cada 5 minutos, até 3 vezes, ou até você tocar em <b>Parar lembrete</b>. Os comprimidos são descontados automaticamente em cada horário; o botão apenas para o lembrete.
            """);
        }

        private async Task StartAsync(Message msg, UpdateType type, StartCommand startCommand)
        {
            if (msg is null)
                return;

            var username = startCommand.Username;

            var result = await _userService.AddUserAsync(msg.From!.Id, username);

            if (result.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"Seja bem vindo ao Medicines, {username}!");
            }
            else
            {
                var resultUser = await _userService.GetUserByUserIdAsync(msg.From!.Id);

                if (resultUser.IsSuccess)
                {
                    var user = resultUser.Value;
                    var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                    await _bot.SendMessage(msg.Chat, $"{user!.Username}, {errorDetails}!");
                }
                else
                {
                    var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);
                    await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                }
            }
        }

        private async Task RenameAsync(Message msg, UpdateType type, RenameCommand renameCommand)
        {
            if (msg is null)
                return;

            var username = renameCommand.Username;

            var result = await _userService.UpdateUserAsync(msg.From!.Id, username);

            if (result.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"{username}, seu nome de usuário foi atualizado");
            }
            else
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);
                await _bot.SendMessage(msg.Chat, $"Não foi possível alterar o nome de usuário\nMotivo: {errorDetails}");
            }
        }

        private async Task AddAsync(Message msg, UpdateType type, AddCommand addCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            string medicine = addCommand.Medicine;
            int quantity = addCommand.PillsQuantity;
            int hours = addCommand.Hours;
            int minutes = addCommand.Minutes;
            var scheduledTime = new TimeOnly(hours, minutes);

            var addResult = await _medicinesService.AddMedicineAsync(medicine, quantity, scheduledTime, msg.From!.Id);

            if(addResult.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"{username}, você adicionou o remédio {medicine} com quantidade {quantity} no horário {scheduledTime:HH:mm}");
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(addResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }   
        }

        private async Task RemoveAsync(Message msg, UpdateType type, RemoveCommand removeCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            string medicine = removeCommand.Medicine;

            var deleteResult = await _medicinesService.DeleteMedicineAsync(medicine, msg.From.Id);

            if (deleteResult.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"{username}, você removeu o remédio {medicine}");
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(deleteResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task LookupAsync(Message msg, UpdateType type, LookupCommand lookupCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";
           
            string medicine = lookupCommand.Medicine;

            var getResult = await _medicinesService.GetMedicineByNameAsync(medicine, msg.From!.Id);

            if (getResult.IsSuccess)
            {
                var medicineInfo = getResult.Value;

                if (medicineInfo is null)
                {
                    await SendSuggestionsAsync(msg, username, medicine);
                    return;
                }

                await _bot.SendHtml(msg.Chat, $"""
                    {username}, você procurou pelo remédio {medicine}:
                    • <b>Nome:</b> {medicineInfo.Name}
                    • <b>Quantidade:</b> {medicineInfo.PillsQuantity}
                    • <b>Horários:</b> {FormatTimes(medicineInfo)}
                """);
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(getResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task SendSuggestionsAsync(Message msg, string username, string medicine)
        {
            var similarResult = await _medicinesService.GetSimilarMedicineNamesAsync(medicine, msg.From!.Id);
            var names = similarResult.Value?.ToList() ?? [];

            if (names.Count == 0)
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(EMedicinesStatusCode.MEDICINE_NOT_FOUND, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
                return;
            }

            var suggestions = string.Join("\n", names.Select((name, index) => $"{index + 1}. {name}"));

            await _bot.SendMessage(msg.Chat, $"{username}, o remédio {medicine} não foi encontrado.\nVocê quis dizer:\n{suggestions}");
        }

        private async Task ListAsync(Message msg, UpdateType type, ListCommand listCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            var getResult = await _medicinesService.GetAllMedicinesAsync(msg.From!.Id);

            if (getResult.IsSuccess)
            {
                var medicines = getResult.Value!;

                var details = medicines.Select(med =>
                    $"""
                  • <b>Nome</b>: {med.Name}
                  • <b>Quantidade</b>: {med.PillsQuantity}
                  • <b>Horários</b>: {FormatTimes(med)}
                """
                ).ToList();

                var detailsResult = string.Join("\n\n", details);

                await _bot.SendHtml(msg.Chat,
                $"""
                {username}, foram encontrados {details.Count} remédios disponíveis:
                {detailsResult}
                """);
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(getResult.Error, null);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task PillsAsync(Message msg, UpdateType update, PillsCommand pillsCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            string medicine = pillsCommand.Medicine;
            int pills = pillsCommand.PillsQuantity;

            var addPillsResult = await _medicinesService.AddMedicinePillsAsync(medicine, pills, msg.From!.Id);

            if (addPillsResult.IsSuccess)
            {
                var action = pills < 0 ? "removidos" : "adicionados";
                await _bot.SendMessage(msg.Chat, $"{username}, {Math.Abs(pills)} comprimidos do remédio {medicine} foram {action}");
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(addPillsResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task ScheduleAsync(Message msg, UpdateType update, ScheduleCommand scheduleCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            string medicine = scheduleCommand.Medicine;
            int hours = scheduleCommand.Hours;
            int minutes = scheduleCommand.Minutes;
            var scheduledTime = new TimeOnly(hours, minutes);

            var updateScheduleResult = await _medicinesService.UpdateMedicineScheduledTime(medicine, scheduleCommand.CurrentTime, scheduledTime, msg.From!.Id);

            if (updateScheduleResult.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"{username}, o horário do remédio {medicine} foi atualizado para {scheduledTime:HH:mm}");
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(updateScheduleResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task AddTimeAsync(Message msg, UpdateType type, AddTimeCommand addTimeCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            string medicine = addTimeCommand.Medicine;
            var time = new TimeOnly(addTimeCommand.Hours, addTimeCommand.Minutes);

            var addTimeResult = await _medicinesService.AddMedicineTimeAsync(medicine, time, msg.From.Id);

            if (addTimeResult.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"{username}, você adicionou o horário {time:HH:mm} ao remédio {medicine}");
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(addTimeResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task RemoveTimeAsync(Message msg, UpdateType type, RemoveTimeCommand removeTimeCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            string medicine = removeTimeCommand.Medicine;
            var time = new TimeOnly(removeTimeCommand.Hours, removeTimeCommand.Minutes);

            var removeTimeResult = await _medicinesService.RemoveMedicineTimeAsync(medicine, time, msg.From.Id);

            if (removeTimeResult.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"{username}, você removeu o horário {time:HH:mm} do remédio {medicine}");
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(removeTimeResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task UpdateAsync(Message msg, UpdateType update, UpdateCommand updateCommand)
        {
            if (msg is null)
                return;

            var result = await _userService.GetUserByUserIdAsync(msg.From!.Id);

            if (!result.IsSuccess)
            {
                var errorDetails = UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);

                await _bot.SendMessage(msg.Chat, $"Ocorreu um erro ao recuperar as informações do usuário com id {msg.From.Id}\nMotivo: {errorDetails}");
                return;
            }

            var user = result.Value;

            var username = user?.Username ?? "Usuário";

            string medicine = updateCommand.Medicine;
            int pillsQuantity = updateCommand.PillsQuantity;

            var updateResult = await _medicinesService.UpdateMedicineAsync(medicine, pillsQuantity, msg.From!.Id);

            if (updateResult.IsSuccess)
            {
                await _bot.SendMessage(msg.Chat, $"{username}, o remédio {medicine} foi atualizado com quantidade {pillsQuantity}");
            }
            else
            {
                var errorDetails = MedicinesStatusCodeTranslator.TranslateStatusCode(updateResult.Error, medicine);
                await _bot.SendMessage(msg.Chat, $"{username}, {errorDetails}");
            }
        }

        private async Task OnError(Exception exception, HandleErrorSource source)
        {
            _logger.LogError(exception, exception.Message);
            await Task.CompletedTask;
        }

        private async Task OnMessage(Message msg, UpdateType type)
        {
            if (msg?.Text is null)
            {
                _logger.LogWarning("Received a message with no text.");
                return;
            }

            try
            {
                var command = _commandExtraction.Extract(msg.Text);

                var blockMessage = await RegistrationGuard.GetBlockMessageAsync(command, msg.From!.Id, _userService);

                if (blockMessage is not null)
                {
                    await _bot.SendMessage(msg.Chat, blockMessage);
                    return;
                }

                await (command switch
                {   
                    StartCommand start => StartAsync(msg, type, start),
                    RenameCommand rename => RenameAsync(msg, type, rename),
                    AddCommand add => AddAsync(msg, type, add),
                    RemoveCommand remove => RemoveAsync(msg, type, remove),
                    LookupCommand lookup => LookupAsync(msg, type, lookup),
                    ListCommand list => ListAsync(msg, type, list),
                    PillsCommand pills => PillsAsync(msg, type, pills),
                    ScheduleCommand schedule => ScheduleAsync(msg, type, schedule),
                    AddTimeCommand addTime => AddTimeAsync(msg, type, addTime),
                    RemoveTimeCommand removeTime => RemoveTimeAsync(msg, type, removeTime),
                    UpdateCommand update => UpdateAsync(msg, type, update),
                    HelpCommand help => Help(msg.Chat, type, help),
                    _ => Help(msg.Chat, type, new HelpCommand())
                });
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, $"An error occurred while processing the message: {exception.Message}");
            }
        }

        private async Task StopReminderAsync(CallbackQuery query)
        {
            string? answer = null;

            try
            {
                if (!StopReminderData.TryParse(query.Data, out var data))
                {
                    _logger.LogWarning("Received a button click with unknown data.");
                    return;
                }

                var result = await _reminderService.StopReminderAsync(data, query.From.Id);

                if (!result.IsSuccess)
                {
                    answer = "Não foi possível parar o lembrete. Tente novamente.";
                    return;
                }

                answer = "Lembrete parado";

                if (query.Message is not null)
                    await _bot.EditMessageReplyMarkup(query.Message.Chat, query.Message.Id, replyMarkup: null);
            }
            finally
            {
                // Without an answer the button keeps loading
                await _bot.AnswerCallbackQuery(query.Id, answer);
            }
        }

        private async Task OnUpdate(Update update)
        {
            if (update.CallbackQuery is null)
                return;

            try
            {
                await StopReminderAsync(update.CallbackQuery);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, $"An error occurred while processing the button click: {exception.Message}");
            }
        }
    }
}
