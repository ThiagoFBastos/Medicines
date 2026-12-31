using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Models;
using Medicines.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MedicinesTests
{
    public class MedicineScheduleServiceTest
    {
        private const string Name = "dipirona";
        private const long UserId = 1;

        // 12:00 in Sao Paulo, 15:00 UTC
        private static readonly DateTimeOffset Noon = new(2026, 5, 10, 15, 0, 0, TimeSpan.Zero);
        private static readonly TimeOnly Morning = new(8, 0);
        private static readonly TimeOnly Night = new(20, 0);
        private static readonly TimeOnly Other = new(9, 30);

        private class FixedTimeProvider(DateTimeOffset now) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => now;
        }

        private readonly Mock<IRepositoryManager> _manager = new();
        private readonly Mock<IMedicineRepository> _medicines = new();
        private readonly Mock<IMedicineScheduleRepository> _schedules = new();

        public MedicineScheduleServiceTest()
        {
            _manager.SetupGet(m => m.MedicineRepository).Returns(_medicines.Object);
            _manager.SetupGet(m => m.MedicineScheduleRepository).Returns(_schedules.Object);
            _manager.Setup(m => m.SaveAsync()).Returns(Task.CompletedTask);
        }

        private MedicinesService CreateService(DateTimeOffset? now = null)
            => new(_manager.Object, NullLogger<MedicinesService>.Instance, new FixedTimeProvider(now ?? Noon));

        /// <summary>30 pills counted exactly one day before noon.</summary>
        private static Medicine CreateMedicine(params TimeOnly[] times) => new()
        {
            Id = Guid.NewGuid(),
            Name = Name,
            UserId = UserId,
            PillsQuantity = 30,
            RegisteredDate = Noon.AddDays(-1),
            PillsCountedAt = Noon.AddDays(-1),
            Schedules = times.Select(t => new MedicineSchedule { Id = Guid.NewGuid(), Time = t }).ToList()
        };

        private Medicine SetupMedicine(params TimeOnly[] times)
        {
            var medicine = CreateMedicine(times);
            _medicines.Setup(m => m.GetMedicineByNameAsync(Name, UserId)).ReturnsAsync(medicine);
            return medicine;
        }

        private void VerifyNothingChanged(Medicine medicine)
        {
            Assert.Equal(30, medicine.PillsQuantity);
            Assert.Equal(Noon.AddDays(-1), medicine.PillsCountedAt);
            _medicines.Verify(m => m.UpdateMedicine(It.IsAny<Medicine>()), Times.Never);
            _schedules.VerifyNoOtherCalls();
            _manager.Verify(m => m.SaveAsync(), Times.Never);
        }

        [Fact]
        public async Task AddMedicineDoesNotRemindPastDosesTest()
        {
            _medicines.Setup(m => m.GetMedicineByNameAsync(Name, UserId)).ReturnsAsync((Medicine?)null);

            var result = await CreateService().AddMedicineAsync(Name, 30, Morning, UserId);

            Assert.True(result.IsSuccess);
            _medicines.Verify(m => m.AddMedicine(It.Is<Medicine>(med => med.Schedules.Single().RemindedUntil == Noon)), Times.Once);
        }

        [Fact]
        public async Task AddMedicineWithMaximumPillsTest()
        {
            var result = await CreateService().AddMedicineAsync(Name, 1000, Morning, UserId);

            Assert.True(result.IsSuccess);
            _medicines.Verify(m => m.AddMedicine(It.Is<Medicine>(med => med.PillsQuantity == 1000)), Times.Once);
            _manager.Verify(m => m.SaveAsync(), Times.Once);
        }

        [Theory]
        [InlineData(1001)]
        [InlineData(int.MaxValue)]
        public async Task AddMedicineWithTooManyPillsTest(int pillsQuantity)
        {
            var result = await CreateService().AddMedicineAsync(Name, pillsQuantity, Morning, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED, result.Error);
            _medicines.Verify(m => m.AddMedicine(It.IsAny<Medicine>()), Times.Never);
            _manager.Verify(m => m.SaveAsync(), Times.Never);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-1001)]
        [InlineData(int.MinValue)]
        public async Task AddMedicineWithNegativePillsTest(int pillsQuantity)
        {
            var result = await CreateService().AddMedicineAsync(Name, pillsQuantity, Morning, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.PILLS_NEGATIVE, result.Error);
            _medicines.Verify(m => m.AddMedicine(It.IsAny<Medicine>()), Times.Never);
            _manager.Verify(m => m.SaveAsync(), Times.Never);
        }

        [Fact]
        public async Task NewTimesDoNotRemindTheDoseThatJustPassedTest()
        {
            var justPassed = new TimeOnly(11, 58);
            var windowEnd = Noon.AddMinutes(18);
            Medicine? added = null;
            var schedules = new List<MedicineSchedule>();
            _medicines.Setup(m => m.AddMedicine(It.IsAny<Medicine>())).Callback((Medicine med) => added = med);
            _schedules.Setup(m => m.AddSchedule(It.IsAny<MedicineSchedule>())).Callback((MedicineSchedule s) => schedules.Add(s));
            var service = CreateService();

            await service.AddMedicineAsync(Name, 30, justPassed, UserId);
            SetupMedicine(Morning);
            await service.AddMedicineTimeAsync(Name, justPassed, UserId);
            await service.UpdateMedicineScheduledTime(Name, Morning, justPassed, UserId);

            Assert.Equal(windowEnd, Assert.Single(added!.Schedules).RemindedUntil);
            Assert.Equal([windowEnd, windowEnd], schedules.Select(s => s.RemindedUntil));
        }

        [Fact]
        public async Task AddTimeSuccessTest()
        {
            var medicine = SetupMedicine(Morning);

            var result = await CreateService().AddMedicineTimeAsync(Name, Night, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(29, medicine.PillsQuantity);
            Assert.Equal(Noon, medicine.PillsCountedAt);
            _medicines.Verify(m => m.UpdateMedicine(medicine), Times.Once);
            _schedules.Verify(m => m.AddSchedule(It.Is<MedicineSchedule>(s => s.MedicineId == medicine.Id && s.Time == Night && s.RemindedUntil == Noon)), Times.Once);
            _manager.Verify(m => m.SaveAsync(), Times.Once);
        }

        [Fact]
        public async Task AddTimeAlreadyExistsTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().AddMedicineTimeAsync(Name, Night, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.SCHEDULE_ALREADY_EXISTS, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Fact]
        public async Task RemoveTimeSuccessTest()
        {
            var medicine = SetupMedicine(Morning, Night);
            var removed = medicine.Schedules[1];

            var result = await CreateService().RemoveMedicineTimeAsync(Name, Night, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(28, medicine.PillsQuantity);
            _schedules.Verify(m => m.DeleteSchedule(removed), Times.Once);
            _manager.Verify(m => m.SaveAsync(), Times.Once);
        }

        [Fact]
        public async Task RemoveTimeNotFoundTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().RemoveMedicineTimeAsync(Name, Other, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.SCHEDULE_NOT_FOUND, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Fact]
        public async Task RemoveTimeLastOneTest()
        {
            var medicine = SetupMedicine(Morning);

            var result = await CreateService().RemoveMedicineTimeAsync(Name, Morning, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.SCHEDULE_LAST_ONE, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ChangeTimeSuccessTest(bool informCurrentTime)
        {
            var medicine = informCurrentTime ? SetupMedicine(Night, Morning) : SetupMedicine(Morning);
            var changed = medicine.Schedules.Single(s => s.Time == Morning);

            var result = await CreateService().UpdateMedicineScheduledTime(Name, informCurrentTime ? Morning : null, Other, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(informCurrentTime ? 28 : 29, medicine.PillsQuantity);
            _schedules.Verify(m => m.DeleteSchedule(changed), Times.Once);
            _schedules.Verify(m => m.AddSchedule(It.Is<MedicineSchedule>(s => s.MedicineId == medicine.Id && s.Time == Other && s.RemindedUntil == Noon)), Times.Once);
            _manager.Verify(m => m.SaveAsync(), Times.Once);
        }

        [Fact]
        public async Task ChangeTimeAmbiguousTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().UpdateMedicineScheduledTime(Name, null, Other, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.SCHEDULE_AMBIGUOUS, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Fact]
        public async Task ChangeTimeNotFoundTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().UpdateMedicineScheduledTime(Name, Other, new TimeOnly(10, 0), UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.SCHEDULE_NOT_FOUND, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Fact]
        public async Task ChangeTimeAlreadyExistsTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().UpdateMedicineScheduledTime(Name, Morning, Night, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.SCHEDULE_ALREADY_EXISTS, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Fact]
        public async Task MedicineNotFoundTest()
        {
            _medicines.Setup(m => m.GetMedicineByNameAsync(Name, UserId)).ReturnsAsync((Medicine?)null);
            var service = CreateService();

            Assert.Equal(EMedicinesStatusCode.MEDICINE_NOT_FOUND, (await service.AddMedicineTimeAsync(Name, Night, UserId)).Error);
            Assert.Equal(EMedicinesStatusCode.MEDICINE_NOT_FOUND, (await service.RemoveMedicineTimeAsync(Name, Night, UserId)).Error);
            Assert.Equal(EMedicinesStatusCode.MEDICINE_NOT_FOUND, (await service.UpdateMedicineScheduledTime(Name, null, Night, UserId)).Error);
        }

        [Fact]
        public async Task SaveErrorTest()
        {
            _medicines.Setup(m => m.GetMedicineByNameAsync(Name, UserId)).ReturnsAsync(() => CreateMedicine(Morning, Night));
            _manager.Setup(m => m.SaveAsync()).ThrowsAsync(new Exception());
            var service = CreateService();

            Assert.Equal(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR, (await service.AddMedicineTimeAsync(Name, Other, UserId)).Error);
            Assert.Equal(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR, (await service.RemoveMedicineTimeAsync(Name, Night, UserId)).Error);
            Assert.Equal(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR, (await service.UpdateMedicineScheduledTime(Name, Night, Other, UserId)).Error);
        }

        [Fact]
        public async Task UpdateQuantityKeepsSchedulesTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().UpdateMedicineAsync(Name, 50, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(50, medicine.RemainingPills(Noon));
            Assert.Equal([Morning, Night], medicine.Schedules.Select(s => s.Time));
            _schedules.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task UpdateToMaximumPillsTest()
        {
            var medicine = SetupMedicine(Morning);

            var result = await CreateService().UpdateMedicineAsync(Name, 1000, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(1000, medicine.PillsQuantity);
            _medicines.Verify(m => m.UpdateMedicine(medicine), Times.Once);
            _manager.Verify(m => m.SaveAsync(), Times.Once);
        }

        [Theory]
        [InlineData(1001)]
        [InlineData(int.MaxValue)]
        public async Task UpdateToTooManyPillsTest(int pillsQuantity)
        {
            var medicine = SetupMedicine(Morning);

            var result = await CreateService().UpdateMedicineAsync(Name, pillsQuantity, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-1001)]
        [InlineData(int.MinValue)]
        public async Task UpdateToNegativePillsTest(int pillsQuantity)
        {
            var medicine = SetupMedicine(Morning);

            var result = await CreateService().UpdateMedicineAsync(Name, pillsQuantity, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(EMedicinesStatusCode.PILLS_NEGATIVE, result.Error);
            VerifyNothingChanged(medicine);
        }

        [Fact]
        public async Task AddPillsSettlesConsumptionTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().AddMedicinePillsAsync(Name, 10, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(38, medicine.RemainingPills(Noon));
        }

        // One dose was taken since the pills were counted, so there is one pill less than the initial quantity
        [Theory]
        [InlineData(30, -10, 19)]
        [InlineData(30, -29, 0)]
        [InlineData(1001, -1000, 0)]
        [InlineData(30, 1000, 1029)]
        [InlineData(int.MaxValue, 1, int.MaxValue)]
        public async Task AddPillsWithinLimitsTest(int initialQuantity, int pillsToAdd, int expectedQuantity)
        {
            var medicine = SetupMedicine(Morning);
            medicine.PillsQuantity = initialQuantity;

            var result = await CreateService().AddMedicinePillsAsync(Name, pillsToAdd, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(expectedQuantity, medicine.PillsQuantity);
            Assert.Equal(Noon, medicine.PillsCountedAt);
            _medicines.Verify(m => m.UpdateMedicine(medicine), Times.Once);
            _manager.Verify(m => m.SaveAsync(), Times.Once);
        }

        [Theory]
        [InlineData(30, 1001, EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED)]
        [InlineData(30, -1001, EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED)]
        [InlineData(30, int.MaxValue, EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED)]
        [InlineData(30, int.MinValue, EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED)]
        [InlineData(30, -30, EMedicinesStatusCode.PILLS_BELOW_ZERO)]
        [InlineData(int.MaxValue, 2, EMedicinesStatusCode.PILLS_LIMIT_EXCEEDED)]
        public async Task AddPillsOutOfLimitsTest(int initialQuantity, int pillsToAdd, EMedicinesStatusCode expectedError)
        {
            var medicine = SetupMedicine(Morning);
            medicine.PillsQuantity = initialQuantity;

            var result = await CreateService().AddMedicinePillsAsync(Name, pillsToAdd, UserId);

            Assert.False(result.IsSuccess);
            Assert.Equal(expectedError, result.Error);
            Assert.Equal(initialQuantity, medicine.PillsQuantity);
            Assert.Equal(Noon.AddDays(-1), medicine.PillsCountedAt);
            _medicines.Verify(m => m.UpdateMedicine(It.IsAny<Medicine>()), Times.Never);
            _manager.Verify(m => m.SaveAsync(), Times.Never);
        }

        [Fact]
        public async Task GetMedicineOrdersSchedulesTest()
        {
            SetupMedicine(Night, Morning);

            var result = await CreateService().GetMedicineByNameAsync(Name, UserId);

            Assert.Equal([Morning, Night], result.Value!.Schedules.Select(s => s.Time));
            Assert.Equal(28, result.Value.PillsQuantity);
        }
    }
}
