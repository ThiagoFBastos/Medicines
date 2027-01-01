using Medicines.Commands;
using Medicines.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicinesTests
{
    public class CommandExtractionTest
    {
        [Theory]
        [InlineData("/start usertest$")]
        [InlineData("/start")]
        [InlineData("/start user test")]
        [InlineData("/startusertest")]
        [InlineData("")]
        public void StartCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("usertest")]
        [InlineData("user_test")]
        [InlineData("usertest100")]
        [InlineData("user.test100")]
        public void StartCommandSuccessTest(string username)
        {
            var commandExtraction = new CommandExtraction();
            string command = $"    /start     {username}    ";

            var result = commandExtraction.Extract(command);

            Assert.IsType<StartCommand>(result);

            var start = result as StartCommand;

            Assert.NotNull(start);
            Assert.Equal(start.Username, username);
        }

        [Theory]
        [InlineData("/rename usertest$")]
        [InlineData("/rename")]
        [InlineData("/rename user test")]
        [InlineData("/renameusertest")]
        public void RenameCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("usertest")]
        [InlineData("user_test")]
        [InlineData("usertest100")]
        [InlineData("user.test100")]
        public void RenameCommandSuccessTest(string username)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract($"    /rename     {username}    ");

            Assert.Equal(new RenameCommand(username), result);
        }

        [Theory]
        [InlineData("/add medicine abc 24:30")]
        [InlineData("/add medic$ine")]
        [InlineData("/add medic$ine 10 24:30")]
        [InlineData("/add medicine 08:00 10 09:00")]
        [InlineData("/add medicine 10:00")]
        [InlineData("/add   10 08:00")]
        [InlineData("/add - 10 08:00")]
        [InlineData("/add more than one word 10 12")]
        [InlineData("/addmedicine1012:00")]
        [InlineData("/add medicine 10 2:00")]
        [InlineData("/add medicine")]
        [InlineData("/add 10")]
        [InlineData("/add 16:00")]
        [InlineData("/add")]
        [InlineData("/add medicine 10 24:30")]
        [InlineData("/add medicine 10 10:60")]
        [InlineData("")]
        public void AddCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("medic$ine", "10")]
        [InlineData("1medicine", "10")]
        [InlineData("medicine 12", "10")]
        [InlineData("medicine\nmedic$ine", "10")]
        [InlineData("medic$ine", "-10")]
        [InlineData("medic$ine", "99999999999999999999")]
        public void AddCommandInvalidNameTest(string medicine, string quantity)
        {
            var result = new CommandExtraction().Extract($"  /add   {medicine}   {quantity}  10:30  ");

            Assert.Equal(new InvalidMedicineNameCommand(medicine), result);
        }

        [Theory]
        [InlineData("medicine", "abc")]
        [InlineData("medicine", "10a")]
        [InlineData("medicine", "10.5")]
        [InlineData("medicine", "10,5")]
        [InlineData("medicine", "-10.5")]
        [InlineData("medicine", "--10")]
        [InlineData("medicine", "- 10")]
        [InlineData("medicine", "-")]
        [InlineData("medicine", "+10")]
        [InlineData("medicine", "08:00")]
        [InlineData("medicine 10", "08:00")]
        [InlineData("medicine", "\u0661\u0660")] // 10 in Arabic digits
        [InlineData("more than one word", "abc")]
        [InlineData("medic$ine", "abc")] // the quantity comes before the name
        public void AddCommandInvalidQuantityTest(string medicine, string quantity)
        {
            var result = new CommandExtraction().Extract($"  /add   {medicine}   {quantity}   10:30  ");

            Assert.Equal(new InvalidPillsQuantityCommand(quantity), result);
        }

        [Theory]
        [InlineData("medicine", 1, 15, 0)]
        [InlineData("medicine", 10, 15, 0)]
        [InlineData("medicine", 100, 15, 0)]
        [InlineData("medicine", 1000, 15, 0)]
        [InlineData("more than one word", 0, 16, 30)]
        [InlineData("more3 than1 one2 word3", 0, 16, 30)]
        [InlineData("moré3 thân1 õne2 wòrd3", 0, 16, 30)]
        [InlineData("medicine", -1, 15, 0)]
        [InlineData("more than one word", -1000, 16, 30)]
        public void AddCommandSuccessTest(string medicine, int pillsQuantitity, int hours, int minutes)
        {
            var commandExtraction = new CommandExtraction();
            string command = $"     /add    {medicine}   {pillsQuantitity}  {hours:D2}:{minutes:D2}     ";

            var result = commandExtraction.Extract(command);

            Assert.IsType<AddCommand>(result);

            var add = result as AddCommand;

            Assert.NotNull(add);
            Assert.Equal(add.Medicine, medicine);
            Assert.Equal(add.PillsQuantity, pillsQuantitity);
            Assert.Equal(add.Hours, hours);
            Assert.Equal(add.Minutes, minutes);
        }

        [Theory]
        [InlineData("99999999999999999999", int.MaxValue)]
        [InlineData("-99999999999999999999", int.MinValue)]
        public void AddCommandNumberTooBigTest(string number, int expectedQuantity)
        {
            var result = new CommandExtraction().Extract($"/add medicine {number} 10:30");

            Assert.Equal(new AddCommand("medicine", expectedQuantity, 10, 30), result);
        }

        [Theory]
        [InlineData("/remove ")]
        [InlineData("/remove")]
        [InlineData("/removemedic$ine")]
        [InlineData("")]
        public void RemoveCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("medic$ine")]
        [InlineData("1medicine")]
        [InlineData("medicine 12")]
        [InlineData("medicine\nmedic$ine")]
        public void RemoveCommandInvalidNameTest(string medicine)
        {
            var result = new CommandExtraction().Extract($"  /remove   {medicine}  ");

            Assert.Equal(new InvalidMedicineNameCommand(medicine), result);
        }

        [Theory]
        [InlineData("medicine")]
        [InlineData("more than one word")]
        [InlineData("more3 than1 one2 word3")]
        [InlineData("moré3 thân1 õne2 wòrd3")]
        public void RemoveCommandSuccessTest(string medicine)
        {
            var commandExtraction = new CommandExtraction();
            string command = $"     /remove   {medicine}     ";
            var result = commandExtraction.Extract(command);

            Assert.IsType<RemoveCommand>(result);

            var remove = result as RemoveCommand;

            Assert.NotNull(remove);
            Assert.Equal(remove.Medicine, medicine);
        }

        [Theory]
        [InlineData("/lookup ")]
        [InlineData("/lookup")]
        [InlineData("/lookupmedic$ine")]
        [InlineData("")]
        public void LookupCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("medic$ine")]
        [InlineData("1medicine")]
        [InlineData("medicine 12")]
        [InlineData("medicine\nmedic$ine")]
        public void LookupCommandInvalidNameTest(string medicine)
        {
            var result = new CommandExtraction().Extract($"  /lookup   {medicine}  ");

            Assert.Equal(new InvalidMedicineNameCommand(medicine), result);
        }

        [Theory]
        [InlineData("medicine")]
        [InlineData("more than one word")]
        [InlineData("more3 than1 one2 word3")]
        [InlineData("moré3 thân1 õne2 wòrd3")]
        public void LookupCommandSuccessTest(string medicine)
        {
            var commandExtraction = new CommandExtraction();
            string command = $"      /lookup   {medicine}      ";
            var result = commandExtraction.Extract(command);

            Assert.IsType<LookupCommand>(result);

            var lookup = result as LookupCommand;

            Assert.NotNull(lookup);
            Assert.Equal(lookup.Medicine, medicine);
        }

        [Theory]
        [InlineData("/pills medic$ine")]
        [InlineData("/pills   10")]
        [InlineData("/pills - 10")]
        [InlineData("/pills medicine")]
        [InlineData("/pills")]
        [InlineData("")]
        public void PillsCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("medic$ine", "10")]
        [InlineData("1medicine", "10")]
        [InlineData("medicine 12", "10")]
        [InlineData("medicine\nmedic$ine", "10")]
        [InlineData("medic$ine", "-10")]
        [InlineData("medic$ine", "99999999999999999999")]
        public void PillsCommandInvalidNameTest(string medicine, string quantity)
        {
            var result = new CommandExtraction().Extract($"  /pills   {medicine}   {quantity}  ");

            Assert.Equal(new InvalidMedicineNameCommand(medicine), result);
        }

        [Theory]
        [InlineData("medicine", "x")]
        [InlineData("medicine", "1.5")]
        [InlineData("medicine", "1,5")]
        [InlineData("medicine", "-1.5")]
        [InlineData("medicine", "--1")]
        [InlineData("medicine", "- 1")]
        [InlineData("medicine", "-")]
        [InlineData("medicine", "+5")]
        [InlineData("medicine", "10a")]
        [InlineData("medicine", "\u0661\u0660")] // 10 in Arabic digits
        [InlineData("more than one word", "x")]
        [InlineData("medic$ine", "abc")] // the quantity comes before the name
        public void PillsCommandInvalidQuantityTest(string medicine, string quantity)
        {
            var result = new CommandExtraction().Extract($"  /pills   {medicine}   {quantity}  ");

            Assert.Equal(new InvalidPillsQuantityCommand(quantity), result);
        }

        [Theory]
        [InlineData("medicine", 1)]
        [InlineData("more than one word", 0)]
        [InlineData("more3 than1 one2 word3", 10)]
        [InlineData("moré3 thân1 õne2 wòrd3", 5)]
        [InlineData("medicine", -1)]
        [InlineData("more than one word", -1000)]
        public void PillsCommandSuccessTest(string medicine, int pillsQuantity)
        {
            var commandExtraction = new CommandExtraction();
            string command = $"      /pills   {medicine}   {pillsQuantity}      ";

            var result = commandExtraction.Extract(command);

            Assert.IsType<PillsCommand>(result);

            var pills = result as PillsCommand;

            Assert.NotNull(pills);
            Assert.Equal(pills.Medicine, medicine);
            Assert.Equal(pills.PillsQuantity, pillsQuantity);
        }

        [Theory]
        [InlineData("99999999999999999999", int.MaxValue)]
        [InlineData("-99999999999999999999", int.MinValue)]
        public void PillsCommandNumberTooBigTest(string quantity, int expectedQuantity)
        {
            var result = new CommandExtraction().Extract($"/pills medicine {quantity}");

            Assert.Equal(new PillsCommand("medicine", expectedQuantity), result);
        }

        [Theory]
        [InlineData("/schedule medic$ine")]
        [InlineData("/schedule medic$ine 24:00 10:00")]
        [InlineData("/schedule medic$ine 08:00 09:00 10:00")]
        [InlineData("/schedule 16:00 17:00")]
        [InlineData("/schedule   16:00")]
        [InlineData("/schedule medicine 10:0")]
        [InlineData("/schedule medicine 1:00")]
        [InlineData("/schedule medicine 10:00a")]
        [InlineData("/schedule medicine 10:00:00")]
        [InlineData("/schedule medicine aa:bb")]
        [InlineData("/schedule medicine")]
        [InlineData("/schedule 16:00")]
        [InlineData("/schedule")]
        [InlineData("/schedule medicine 24:00")]
        [InlineData("/schedule medicine 10:60")]
        [InlineData("/schedule medicine 24:00 10:00")]
        [InlineData("/schedule medicine 08:00 25:00")]
        [InlineData("/schedule medicine 08:00 09:00 10:00")]
        [InlineData("")]
        public void ScheduleCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("medic$ine")]
        [InlineData("1medicine")]
        [InlineData("medicine 12")]
        [InlineData("medicine\nmedic$ine")]
        public void ScheduleCommandInvalidNameTest(string medicine)
        {
            var commandExtraction = new CommandExtraction();
            var expected = new InvalidMedicineNameCommand(medicine);

            Assert.Equal(expected, commandExtraction.Extract($"  /schedule   {medicine}   10:30  "));
            Assert.Equal(expected, commandExtraction.Extract($"  /schedule   {medicine}   08:15   21:45  "));
        }

        [Theory]
        [InlineData("medicine", 10, 0)]
        [InlineData("more than one word", 0, 16)]
        [InlineData("more3 than1 one2 word3", 16, 30)]
        [InlineData("moré3 thân1 õne2 wòrd3", 23, 59)]
        public void ScheduleCommandSuccessTest(string medicine, int hours, int minutes)
        {
            var commandExtraction = new CommandExtraction();
            string command = $"      /schedule   {medicine}   {hours:D2}:{minutes:D2}      ";

            var result = commandExtraction.Extract(command);

            Assert.IsType<ScheduleCommand>(result);

            var schedule = result as ScheduleCommand;

            Assert.NotNull(schedule);
            Assert.Equal(schedule.Medicine, medicine);
            Assert.Equal(schedule.Hours, hours);
            Assert.Equal(schedule.Minutes, minutes);
            Assert.Null(schedule.CurrentTime);
        }

        [Theory]
        [InlineData("medicine")]
        [InlineData("moré3 thân1 õne2 wòrd3")]
        public void ScheduleCommandWithCurrentTimeSuccessTest(string medicine)
        {
            var result = new CommandExtraction().Extract($"  /schedule  {medicine}  08:15   21:45 ");

            Assert.Equal(new ScheduleCommand(medicine, 21, 45, new TimeOnly(8, 15)), result);
        }

        [Theory]
        [InlineData("medicine", 0, 0)]
        [InlineData("more than one word", 9, 5)]
        [InlineData("moré3 thân1 õne2 wòrd3", 23, 59)]
        public void AddAndRemoveTimeCommandSuccessTest(string medicine, int hours, int minutes)
        {
            var commandExtraction = new CommandExtraction();
            string arguments = $"  {medicine}   {hours:D2}:{minutes:D2}  ";

            Assert.Equal(new AddTimeCommand(medicine, hours, minutes), commandExtraction.Extract("/addtime" + arguments));
            Assert.Equal(new RemoveTimeCommand(medicine, hours, minutes), commandExtraction.Extract("/removetime" + arguments));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" medicine")]
        [InlineData(" 10:00")]
        [InlineData("medicine 10:00")]
        [InlineData("   10:00")]
        [InlineData(" medic$ine")]
        [InlineData(" medic$ine 24:00")]
        [InlineData(" medicine 1:00")]
        [InlineData(" medicine 24:00")]
        [InlineData(" medicine 10:60")]
        [InlineData(" medicine 10:00 11:00")]
        public void AddAndRemoveTimeCommandInvalidTest(string arguments)
        {
            var commandExtraction = new CommandExtraction();

            Assert.IsType<UnknownCommand>(commandExtraction.Extract("/addtime" + arguments));
            Assert.IsType<UnknownCommand>(commandExtraction.Extract("/removetime" + arguments));
        }

        [Theory]
        [InlineData("medic$ine")]
        [InlineData("1medicine")]
        [InlineData("medicine 12")]
        [InlineData("medicine\nmedic$ine")]
        public void AddAndRemoveTimeCommandInvalidNameTest(string medicine)
        {
            var commandExtraction = new CommandExtraction();
            var expected = new InvalidMedicineNameCommand(medicine);

            Assert.Equal(expected, commandExtraction.Extract($"  /addtime   {medicine}   10:30  "));
            Assert.Equal(expected, commandExtraction.Extract($"  /removetime   {medicine}   10:30  "));
        }

        [Theory]
        [InlineData("/update medic$ine")]
        [InlineData("/update   30")]
        [InlineData("/update - 30")]
        [InlineData("/update medicine")]
        [InlineData("/update")]
        [InlineData("")]
        public void UpdateCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Theory]
        [InlineData("medic$ine", "30")]
        [InlineData("1medicine", "30")]
        [InlineData("medicine 12", "30")]
        [InlineData("medicine\nmedic$ine", "30")]
        [InlineData("medic$ine", "-30")]
        [InlineData("medic$ine", "99999999999999999999")]
        public void UpdateCommandInvalidNameTest(string medicine, string quantity)
        {
            var result = new CommandExtraction().Extract($"  /update   {medicine}   {quantity}  ");

            Assert.Equal(new InvalidMedicineNameCommand(medicine), result);
        }

        [Theory]
        [InlineData("medicine", "abc")]
        [InlineData("medicine", "30.5")]
        [InlineData("medicine", "30,5")]
        [InlineData("medicine", "-30.5")]
        [InlineData("medicine", "--30")]
        [InlineData("medicine", "- 30")]
        [InlineData("medicine", "-")]
        [InlineData("medicine", "+30")]
        [InlineData("medicine", "30a")]
        [InlineData("medicine", "10:00")]
        [InlineData("medicine 30", "10:00")]
        [InlineData("medicine", "\u0661\u0660")] // 10 in Arabic digits
        [InlineData("more than one word", "abc")]
        [InlineData("medic$ine", "abc")] // the quantity comes before the name
        public void UpdateCommandInvalidQuantityTest(string medicine, string quantity)
        {
            var result = new CommandExtraction().Extract($"  /update   {medicine}   {quantity}  ");

            Assert.Equal(new InvalidPillsQuantityCommand(quantity), result);
        }

        [Theory]
        [InlineData("medicine", 1)]
        [InlineData("medicine", 30)]
        [InlineData("medicine", 895)]
        [InlineData("medicine", 1000)]
        [InlineData("more than one word", 0)]
        [InlineData("more3 than1 one2 word3", 10)]
        [InlineData("moré3 thân1 õne2 wòrd3", 5)]
        [InlineData("medicine", -1)]
        [InlineData("more than one word", -1000)]
        public void UpdateCommandSuccessTest(string medicine, int pillsQuantity)
        {
            var commandExtraction = new CommandExtraction();

            string command = $"      /update   {medicine}   {pillsQuantity}      ";

            var result = commandExtraction.Extract(command);

            Assert.IsType<UpdateCommand>(result);

            var update = result as UpdateCommand;

            Assert.NotNull(update);
            Assert.Equal(update.Medicine, medicine);
            Assert.Equal(update.PillsQuantity, pillsQuantity);
        }

        [Theory]
        [InlineData("99999999999999999999", int.MaxValue)]
        [InlineData("-99999999999999999999", int.MinValue)]
        public void UpdateCommandNumberTooBigTest(string number, int expectedQuantity)
        {
            var result = new CommandExtraction().Extract($"/update medicine {number}");

            Assert.Equal(new UpdateCommand("medicine", expectedQuantity), result);
        }

        [Theory]
        [InlineData("/list extra")]
        [InlineData("")]
        public void ListCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Fact]
        public void ListCommandSuccessTest()
        {
            var commandExtraction = new CommandExtraction();
            string command = $"      /list      ";

            var result = commandExtraction.Extract(command);

            Assert.IsType<ListCommand>(result);
        }

        [Theory]
        [InlineData("/help extra")]
        [InlineData("")]
        public void HelpCommandInvalidTest(string command)
        {
            var commandExtraction = new CommandExtraction();

            var result = commandExtraction.Extract(command);

            Assert.IsType<UnknownCommand>(result);
        }

        [Fact]
        public void HelpCommandSuccessTest()
        {
            var commandExtraction = new CommandExtraction();
            string command = $"      /help      ";

            var result = commandExtraction.Extract(command);

            Assert.IsType<HelpCommand>(result);
        }
    }
}
