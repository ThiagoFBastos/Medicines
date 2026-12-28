using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Models;
using Medicines.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Telegram.Bot.Exceptions;

namespace MedicinesTests
{
    public class ReminderServiceTest
    {
        private const long UserId = 1;

        // 08:00:10 in Sao Paulo
        private static readonly DateTimeOffset Now = new(2026, 5, 10, 11, 0, 10, TimeSpan.Zero);
        private static readonly DateTimeOffset Yesterday = Now.AddDays(-1);
        private static readonly TimeOnly Morning = new(8, 0);

        private class FixedTimeProvider(DateTimeOffset now) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => now;
        }

        private readonly Mock<IRepositoryManager> _manager = new();
        private readonly Mock<IMedicineRepository> _medicines = new();
        private readonly Mock<IMedicineScheduleRepository> _schedules = new();
        private readonly Mock<IUserRepository> _users = new();
        private readonly Mock<IReminderSender> _sender = new();
        private readonly List<string> _sent = [];

        public ReminderServiceTest()
        {
            _manager.SetupGet(m => m.MedicineRepository).Returns(_medicines.Object);
            _manager.SetupGet(m => m.MedicineScheduleRepository).Returns(_schedules.Object);
            _manager.SetupGet(m => m.UserRepository).Returns(_users.Object);
            _manager.Setup(m => m.SaveAsync()).Returns(Task.CompletedTask);
            _users.Setup(u => u.GetUserByUserIdAsync(UserId)).ReturnsAsync(new User { UserId = UserId, Username = "thiago" });
            _sender.Setup(s => s.SendAsync(UserId, It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .Callback((long _, string text, bool _, CancellationToken _) => _sent.Add(text))
                .Returns(Task.CompletedTask);
        }

        private ReminderService CreateService(DateTimeOffset? now = null)
            => new(_manager.Object, _sender.Object, NullLogger<ReminderService>.Instance, new FixedTimeProvider(now ?? Now));

        private static Medicine CreateMedicine(string name, int pills, params TimeOnly[] times) => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            UserId = UserId,
            PillsQuantity = pills,
            RegisteredDate = Yesterday,
            PillsCountedAt = Yesterday,
            Schedules = times.Select(t => new MedicineSchedule { Id = Guid.NewGuid(), Time = t, RemindedUntil = Yesterday }).ToList()
        };

        private void SetupMedicines(params Medicine[] medicines)
            => _medicines.Setup(m => m.GetMedicinesScheduledBetweenAsync(new TimeOnly(7, 45, 10), new TimeOnly(8, 0, 10))).ReturnsAsync(medicines);

        private void SetupStock(params Medicine[] medicines)
            => _medicines.Setup(m => m.GetMedicinesNotStockAlertedSinceAsync(Now.AddHours(-2))).ReturnsAsync(medicines);

        /// <summary>Has exactly this number of pills at <see cref="Now"/>.</summary>
        private static Medicine CreateStock(string name, int pills)
        {
            var medicine = CreateMedicine(name, pills, Morning);
            medicine.PillsCountedAt = Now;
            medicine.StockAlertedAt = Yesterday;
            return medicine;
        }

        private void SetupSendError(string name, Exception exception)
            => _sender.Setup(s => s.SendAsync(UserId, It.Is<string>(t => t.Contains(name)), It.IsAny<bool>(), It.IsAny<CancellationToken>())).ThrowsAsync(exception);

        [Fact]
        public async Task SendsOnlyOncePerDoseTest()
        {
            var medicine = CreateMedicine("dipirona", 30, Morning, new TimeOnly(20, 0));
            SetupMedicines(medicine);
            var service = CreateService();

            var first = await service.SendDueRemindersAsync(CancellationToken.None);
            var second = await service.SendDueRemindersAsync(CancellationToken.None);

            Assert.True(first.IsSuccess);
            Assert.Equal(1, first.Value);
            Assert.Equal(0, second.Value);
            Assert.Equal(["thiago, está na hora de tomar o remédio dipirona (08:00)"], _sent);
            Assert.Equal(Now, medicine.Schedules[0].RemindedUntil);
            Assert.Equal(Yesterday, medicine.Schedules[1].RemindedUntil);
            _schedules.Verify(s => s.UpdateSchedule(medicine.Schedules[0]), Times.Once);
            _manager.Verify(m => m.SaveAsync(), Times.Once);
        }

        [Fact]
        public async Task SendsOneMessagePerTimeTest()
        {
            SetupMedicines(CreateMedicine("dipirona", 30, new TimeOnly(7, 50), Morning));

            var result = await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.Equal(2, result.Value);
            Assert.Equal(2, _sent.Count);
        }

        [Fact]
        public async Task SavesBeforeSendingTest()
        {
            SetupMedicines(CreateMedicine("dipirona", 30, Morning));
            _manager.Setup(m => m.SaveAsync()).Callback(() => Assert.Empty(_sent)).Returns(Task.CompletedTask);

            var result = await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.Equal(1, result.Value);
        }

        [Fact]
        public async Task ReminderDoesNotMentionStockTest()
        {
            SetupMedicines(CreateMedicine("dipirona", 0, Morning));

            await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.Equal(["thiago, está na hora de tomar o remédio dipirona (08:00)"], _sent);
        }

        [Fact]
        public async Task ReminderIsSentWithSoundTest()
        {
            SetupMedicines(CreateMedicine("dipirona", 30, Morning));

            await CreateService().SendDueRemindersAsync(CancellationToken.None);

            _sender.Verify(s => s.SendAsync(UserId, It.IsAny<string>(), false, It.IsAny<CancellationToken>()), Times.Once);
            _sender.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task StockAlertIsSentSilentlyTest()
        {
            SetupStock(CreateStock("dipirona", 3));

            await CreateService().SendStockAlertsAsync(CancellationToken.None);

            _sender.Verify(s => s.SendAsync(UserId, It.IsAny<string>(), true, It.IsAny<CancellationToken>()), Times.Once);
            _sender.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task UnknownUserTest()
        {
            _users.Setup(u => u.GetUserByUserIdAsync(UserId)).ReturnsAsync((User?)null);
            SetupMedicines(CreateMedicine("dipirona", 30, Morning));

            await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.StartsWith("Usuário,", Assert.Single(_sent));
        }

        [Fact]
        public async Task SendErrorAllowsRetryAndKeepsOthersTest()
        {
            var failed = CreateMedicine("dipirona", 30, Morning);
            var other = CreateMedicine("losartana", 30, Morning);
            SetupMedicines(failed, other);
            SetupSendError("dipirona", new HttpRequestException());

            var result = await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, result.Value);
            Assert.Contains("losartana", Assert.Single(_sent));
            Assert.Equal(Yesterday, failed.Schedules[0].RemindedUntil);
            Assert.Equal(Now, other.Schedules[0].RemindedUntil);
            _manager.Verify(m => m.SaveAsync(), Times.Exactly(3));
        }

        [Fact]
        public async Task BlockedBotIsNotRetriedTest()
        {
            var medicine = CreateMedicine("dipirona", 30, Morning);
            SetupMedicines(medicine);
            SetupSendError("dipirona", new ApiRequestException("Forbidden: bot was blocked by the user", 403));

            var result = await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(0, result.Value);
            Assert.Equal(Now, medicine.Schedules[0].RemindedUntil);
        }

        [Fact]
        public async Task SaveErrorDoesNotSendTest()
        {
            SetupMedicines(CreateMedicine("dipirona", 30, Morning));
            _manager.Setup(m => m.SaveAsync()).ThrowsAsync(new Exception());

            var result = await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(0, result.Value);
            Assert.Empty(_sent);
        }

        [Fact]
        public async Task ListErrorTest()
        {
            _medicines.Setup(m => m.GetMedicinesScheduledBetweenAsync(It.IsAny<TimeOnly>(), It.IsAny<TimeOnly>())).ThrowsAsync(new Exception());

            var result = await CreateService().SendDueRemindersAsync(CancellationToken.None);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.MEDICINE_LIST_ERROR, result.Error);
        }

        [Theory]
        [InlineData(4, "thiago, restam apenas 4 comprimidos do remédio dipirona. Use /pills para adicionar mais.")]
        [InlineData(1, "thiago, resta apenas 1 comprimido do remédio dipirona. Use /pills para adicionar mais.")]
        [InlineData(0, "thiago, o remédio dipirona acabou. Use /pills para adicionar mais.")]
        public async Task StockAlertTextTest(int pills, string expected)
        {
            var medicine = CreateStock("dipirona", pills);
            SetupStock(medicine);

            var result = await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, result.Value);
            Assert.Equal([expected], _sent);
            _medicines.Verify(m => m.SetStockAlertedAtAsync(medicine.Id, Now), Times.Once);
        }

        [Fact]
        public async Task EnoughStockIsNotAlertedTest()
        {
            SetupStock(CreateStock("dipirona", 5));

            var result = await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(0, result.Value);
            Assert.Empty(_sent);
            _medicines.Verify(m => m.SetStockAlertedAtAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset?>()), Times.Never);
        }

        [Fact]
        public async Task StockAlertDiscountsTakenDosesTest()
        {
            // Counted yesterday at 08:00:10, so only today's 08:00 dose was taken since then
            SetupStock(CreateMedicine("dipirona", 5, Morning));

            await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.Contains("restam apenas 4 comprimidos", Assert.Single(_sent));
        }

        [Fact]
        public async Task SavesStockAlertBeforeSendingTest()
        {
            var medicine = CreateStock("dipirona", 3);
            SetupStock(medicine);
            _medicines.Setup(m => m.SetStockAlertedAtAsync(medicine.Id, Now)).Callback(() => Assert.Empty(_sent)).Returns(Task.CompletedTask);

            var result = await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.Equal(1, result.Value);
        }

        [Theory]
        [InlineData(7, 59, false)]
        [InlineData(8, 0, true)]
        [InlineData(21, 59, true)]
        [InlineData(22, 0, false)]
        [InlineData(3, 0, false)]
        public async Task StockAlertsOnlyDuringTheDayTest(int hour, int minute, bool expected)
        {
            var now = new DateTimeOffset(2026, 5, 10, hour, minute, 0, TimeSpan.FromHours(-3)).ToUniversalTime();
            _medicines.Setup(m => m.GetMedicinesNotStockAlertedSinceAsync(It.IsAny<DateTimeOffset>())).ReturnsAsync([CreateStock("dipirona", 0)]);

            var result = await CreateService(now).SendStockAlertsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(expected ? 1 : 0, result.Value);
            _medicines.Verify(m => m.GetMedicinesNotStockAlertedSinceAsync(now.AddHours(-2)), expected ? Times.Once() : Times.Never());
        }

        [Fact]
        public async Task StockAlertSendErrorAllowsRetryAndKeepsOthersTest()
        {
            var failed = CreateStock("dipirona", 3);
            var other = CreateStock("losartana", 3);
            SetupStock(failed, other);
            SetupSendError("dipirona", new HttpRequestException());

            var result = await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, result.Value);
            Assert.Contains("losartana", Assert.Single(_sent));
            _medicines.Verify(m => m.SetStockAlertedAtAsync(failed.Id, Yesterday), Times.Once);
            _medicines.Verify(m => m.SetStockAlertedAtAsync(other.Id, Yesterday), Times.Never);
        }

        [Fact]
        public async Task StockAlertToBlockedBotIsNotRetriedTest()
        {
            var medicine = CreateStock("dipirona", 3);
            SetupStock(medicine);
            SetupSendError("dipirona", new ApiRequestException("Forbidden: bot was blocked by the user", 403));

            var result = await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(0, result.Value);
            _medicines.Verify(m => m.SetStockAlertedAtAsync(medicine.Id, Now), Times.Once);
            _medicines.Verify(m => m.SetStockAlertedAtAsync(medicine.Id, Yesterday), Times.Never);
        }

        [Fact]
        public async Task StockAlertSaveErrorDoesNotSendTest()
        {
            SetupStock(CreateStock("dipirona", 3));
            _medicines.Setup(m => m.SetStockAlertedAtAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset?>())).ThrowsAsync(new Exception());

            var result = await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(0, result.Value);
            Assert.Empty(_sent);
        }

        [Fact]
        public async Task StockAlertListErrorTest()
        {
            _medicines.Setup(m => m.GetMedicinesNotStockAlertedSinceAsync(It.IsAny<DateTimeOffset>())).ThrowsAsync(new Exception());

            var result = await CreateService().SendStockAlertsAsync(CancellationToken.None);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.MEDICINE_LIST_ERROR, result.Error);
        }
    }
}
