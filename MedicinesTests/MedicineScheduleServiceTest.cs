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
        public async Task AddTimeSuccessTest()
        {
            var medicine = SetupMedicine(Morning);

            var result = await CreateService().AddMedicineTimeAsync(Name, Night, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(29, medicine.PillsQuantity);
            Assert.Equal(Noon, medicine.PillsCountedAt);
            _medicines.Verify(m => m.UpdateMedicine(medicine), Times.Once);
            _schedules.Verify(m => m.AddSchedule(It.Is<MedicineSchedule>(s => s.MedicineId == medicine.Id && s.Time == Night)), Times.Once);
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
            _schedules.Verify(m => m.AddSchedule(It.Is<MedicineSchedule>(s => s.MedicineId == medicine.Id && s.Time == Other)), Times.Once);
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
        public async Task AddPillsSettlesConsumptionTest()
        {
            var medicine = SetupMedicine(Morning, Night);

            var result = await CreateService().AddMedicinePillsAsync(Name, 10, UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(38, medicine.RemainingPills(Noon));
        }

        [Fact]
        public async Task GetMedicineOrdersSchedulesTest()
        {
            SetupMedicine(Night, Morning);

            var result = await CreateService().GetMedicineByNameAsync(Name, UserId);

            Assert.Equal([Morning, Night], result.Value!.Schedules.Select(s => s.Time));
            Assert.Equal(28, result.Value.PillsQuantity);
        }

        [Theory]
        [InlineData(18, 1)]
        [InlineData(19, 0)]
        public async Task GetMedicinesWithFewPillsTest(int utcHour, int expectedCount)
        {
            var few = CreateMedicine(Morning);
            few.PillsQuantity = 20;
            var many = CreateMedicine(Morning);
            many.PillsQuantity = 60;
            _medicines.Setup(m => m.GetAllMedicinesAsync(UserId)).ReturnsAsync([few, many]);

            var result = await CreateService(new DateTimeOffset(2026, 5, 10, utcHour, 0, 0, TimeSpan.Zero)).GetMedicinesWithFewPills(UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(expectedCount, result.Value!.Count());
            Assert.All(result.Value!, m => Assert.Equal(few.Id, m.Id));
        }

        [Theory]
        [InlineData(12, 0, true)]
        [InlineData(13, 30, true)]
        [InlineData(14, 0, true)]
        [InlineData(13, 10, false)]
        [InlineData(14, 30, false)]
        [InlineData(11, 30, false)]
        public async Task GetMedicinesToTakeTodayConsidersAnyTimeTest(int hours, int minutes, bool expected)
        {
            _medicines.Setup(m => m.GetAllMedicinesAsync(UserId)).ReturnsAsync([CreateMedicine(Morning, new TimeOnly(hours, minutes))]);

            var result = await CreateService().GetMedicinesToTakeTodayAsync(UserId);

            Assert.True(result.IsSuccess);
            Assert.Equal(expected, result.Value!.Any());
        }
    }
}
