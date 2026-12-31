using Medicines.Commands;
using Medicines.Enums;
using Medicines.Interfaces;

namespace Medicines.Utils
{
    public static class RegistrationGuard
    {
        public const string StartRequiredMessage = """
            Antes de usar o bot, você precisa se registrar. Envie /start seguido do seu nome de usuário.
            Exemplo: /start maria

            O nome pode ter letras sem acento, números, ponto e underline, sem espaços.
            """;

        /// <summary>
        /// Returns the message to send instead of running the command, or null when the command is allowed.
        /// </summary>
        public static async Task<string?> GetBlockMessageAsync(Command command, long userId, IUserService userService)
        {
            if (command is StartCommand)
                return null;

            var result = await userService.GetUserByUserIdAsync(userId);

            if (result.IsSuccess)
                return null;

            // Other errors don't mean that the user isn't registered
            return result.Error == EUserStatusCode.USER_NOT_FOUND
                ? StartRequiredMessage
                : UserStatusCodeTranslator.TranslateUserStatusCode(result.Error);
        }
    }
}
