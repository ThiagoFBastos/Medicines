using Medicines.Commands;
using Medicines.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Medicines.Services
{
    public class CommandExtraction: ICommandExtraction
    {
        /// <summary>
        /// A number too big for an int becomes the closest int, so the command is still valid and the service refuses it with the proper message.
        /// </summary>
        private static int ParseQuantity(string text)
        {
            if (int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int quantity))
                return quantity;

            return text.StartsWith('-') ? int.MinValue : int.MaxValue;
        }

        /// <summary>
        /// Explains why the command wasn't recognized: the medicine name is invalid, or the command as a whole is unknown.
        /// </summary>
        private static Command ExtractInvalidMedicineName(string text, string commandName, string argumentsPattern = "")
        {
            var match = Regex.Match(text, $@"^{commandName}\s+(\S.*?){argumentsPattern}$", RegexOptions.Singleline);

            if (!match.Success)
                return new UnknownCommand();

            string medicine = match.Groups[1].Value;

            // A loose minus sign or time before the arguments is a mistake in them, not in the name
            if (argumentsPattern != "" && Regex.IsMatch(medicine, @"(?:^|\s)(?:-|[0-9]+:[0-9]+)(?:\s|$)"))
                return new UnknownCommand();

            return new InvalidMedicineNameCommand(medicine);
        }

        /// <summary>
        /// Explains why a command with a pills quantity wasn't recognized: the quantity isn't an integer, the medicine name is invalid, or the command as a whole is unknown.
        /// </summary>
        private static Command ExtractInvalidArguments(string text, string commandName, string timePattern = "")
        {
            // A minus sign apart from the number is still part of the quantity
            var match = Regex.Match(text, $@"^{commandName}\s+(\S.*?)\s+((?:-\s+)?\S+){timePattern}$", RegexOptions.Singleline);

            if (match.Success && !Regex.IsMatch(match.Groups[2].Value, "^-?[0-9]+$"))
                return new InvalidPillsQuantityCommand(match.Groups[2].Value);

            return ExtractInvalidMedicineName(text, commandName, @"\s+-?[0-9]+" + timePattern);
        }

        private Command ExtractStartCommand(string text)
        {
            var match = Regex.Match(text, @"^/start\s+([A-Za-z0-9\._]+)$");

            if(!match.Success)
                return new UnknownCommand();

            string username = match.Groups[1].Value;

            return new StartCommand(username);
        }

        private Command ExtractRenameCommand(string text)
        {
            var match = Regex.Match(text, @"^/rename\s+([A-Za-z0-9\._]+)$");

            if (!match.Success)
                return new UnknownCommand();

            string username = match.Groups[1].Value;

            return new RenameCommand(username);
        }

        private Command ExtractAddCommand(string text)
        {
            var match = Regex.Match(text, @"^/add\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)\s+(-?[0-9]+)\s+([01][0-9]|2[0-3]):([0-5][0-9])$");

            if (!match.Success)
                return ExtractInvalidMedicineName(text, "/add", @"\s+-?[0-9]+\s+(?:[01][0-9]|2[0-3]):[0-5][0-9]");

            string medicine = match.Groups[1].Value;
            int quantity = ParseQuantity(match.Groups[2].Value);
            int hours = int.Parse(match.Groups[3].Value);
            int minutes = int.Parse(match.Groups[4].Value);

            return new AddCommand(medicine, quantity, hours, minutes);
        }

        private Command ExtractRemoveCommand(string text)
        {
            var match = Regex.Match(text, @"^/remove\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)$");

            if(!match.Success)
                return ExtractInvalidMedicineName(text, "/remove");

            string medicine = match.Groups[1].Value;

            return new RemoveCommand(medicine);
        }

        private Command ExtractLookupCommand(string text)
        {
            var match = Regex.Match(text, @"^/lookup\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)$");

            if(!match.Success)
                return ExtractInvalidMedicineName(text, "/lookup");

            string medicine = match.Groups[1].Value;

            return new LookupCommand(medicine);
        }

        private Command ExtractPillsCommand(string text)
        {
            var match = Regex.Match(text, @"^/pills\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)\s+(-?[0-9]+)$");

            if(!match.Success)
                return ExtractInvalidArguments(text, "/pills");

            string medicine = match.Groups[1].Value;
            int quantity = ParseQuantity(match.Groups[2].Value);

            return new PillsCommand(medicine, quantity);
        }

        private Command ExtractScheduleCommand(string text)
        {
            var match = Regex.Match(text, @"^/schedule\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)(?:\s+([01][0-9]|2[0-3]):([0-5][0-9]))?\s+([01][0-9]|2[0-3]):([0-5][0-9])$");

            if(!match.Success)
                return ExtractInvalidMedicineName(text, "/schedule", @"(?:\s+(?:[01][0-9]|2[0-3]):[0-5][0-9]){1,2}");

            string medicine = match.Groups[1].Value;
            TimeOnly? currentTime = match.Groups[2].Success
                ? new TimeOnly(int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value))
                : null;
            int hours = int.Parse(match.Groups[4].Value);
            int minutes = int.Parse(match.Groups[5].Value);

            return new ScheduleCommand(medicine, hours, minutes, currentTime);
        }

        private Command ExtractAddTimeCommand(string text)
        {
            var match = Regex.Match(text, @"^/addtime\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)\s+([01][0-9]|2[0-3]):([0-5][0-9])$");

            if (!match.Success)
                return ExtractInvalidMedicineName(text, "/addtime", @"\s+(?:[01][0-9]|2[0-3]):[0-5][0-9]");

            string medicine = match.Groups[1].Value;
            int hours = int.Parse(match.Groups[2].Value);
            int minutes = int.Parse(match.Groups[3].Value);

            return new AddTimeCommand(medicine, hours, minutes);
        }

        private Command ExtractRemoveTimeCommand(string text)
        {
            var match = Regex.Match(text, @"^/removetime\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)\s+([01][0-9]|2[0-3]):([0-5][0-9])$");

            if (!match.Success)
                return ExtractInvalidMedicineName(text, "/removetime", @"\s+(?:[01][0-9]|2[0-3]):[0-5][0-9]");

            string medicine = match.Groups[1].Value;
            int hours = int.Parse(match.Groups[2].Value);
            int minutes = int.Parse(match.Groups[3].Value);

            return new RemoveTimeCommand(medicine, hours, minutes);
        }

        private Command ExtractUpdateCommand(string text)
        {
            var match = Regex.Match(text, @"^/update\s+([\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*)\s+(-?[0-9]+)$");

            if(!match.Success)
                return ExtractInvalidMedicineName(text, "/update", @"\s+-?[0-9]+");

            string medicine = match.Groups[1].Value;
            int quantity = ParseQuantity(match.Groups[2].Value);

            return new UpdateCommand(medicine, quantity);
        }

        public Command Extract(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new UnknownCommand();

            text = text.Trim();

            if (text.StartsWith("/start"))
            {
                return ExtractStartCommand(text);
            }
            else if (text.StartsWith("/rename"))
            {
                return ExtractRenameCommand(text);
            }
            else if (text.StartsWith("/addtime")) // must come before /add
            {
                return ExtractAddTimeCommand(text);
            }
            else if (text.StartsWith("/removetime")) // must come before /remove
            {
                return ExtractRemoveTimeCommand(text);
            }
            else if (text.StartsWith("/add"))
            {
               return ExtractAddCommand(text);
            }
            else if (text.StartsWith("/remove"))
            {
                return ExtractRemoveCommand(text);
            }
            else if (text.StartsWith("/lookup"))
            {
               return ExtractLookupCommand(text);
            }
            else if (text == "/list")
            {
                return new ListCommand();
            }
            else if (text.StartsWith("/pills"))
            {
                return ExtractPillsCommand(text);
            }
            else if (text.StartsWith("/schedule"))
            {
                return ExtractScheduleCommand(text);
            }
            else if (text.StartsWith("/update"))
            {
               return ExtractUpdateCommand(text);
            }
            else if (text == "/help")
            {
                return new HelpCommand();   
            }

            return new UnknownCommand();
        }
    }
}
