using Medicines.Models;

namespace MedicinesTests
{
    public class MedicineTest
    {
        /// <summary>Sao Paulo local time on a given day of May 2026, in UTC.</summary>
        private static DateTimeOffset Local(int day, int hours, int minutes = 0)
            => new DateTimeOffset(2026, 5, day, hours, minutes, 0, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static Medicine CreateMedicine(int pills, DateTimeOffset countedAt, params int[] hours) => new()
        {
            Name = "dipirona",
            UserId = 1,
            PillsQuantity = pills,
            RegisteredDate = countedAt,
            PillsCountedAt = countedAt,
            Schedules = hours.Select(h => new MedicineSchedule { Time = new TimeOnly(h, 0) }).ToList()
        };

        [Theory]
        [InlineData(10, 7, 30)]   // before the first dose
        [InlineData(10, 8, 29)]   // exactly at the dose
        [InlineData(10, 19, 29)]
        [InlineData(10, 23, 28)]  // already the next day in UTC
        [InlineData(11, 7, 28)]
        [InlineData(11, 21, 26)]
        [InlineData(20, 21, 8)]
        [InlineData(30, 21, 0)]   // never negative
        public void RemainingPillsTest(int day, int hour, int expected)
        {
            var medicine = CreateMedicine(30, Local(10, 6), 8, 20);

            Assert.Equal(expected, medicine.RemainingPills(Local(day, hour)));
        }

        [Fact]
        public void DoseBeforeCountingIsNotDiscountedTest()
        {
            var medicine = CreateMedicine(30, Local(10, 12), 8, 20);

            Assert.Equal(30, medicine.RemainingPills(Local(10, 13)));
            Assert.Equal(29, medicine.RemainingPills(Local(10, 21)));
            Assert.Equal(28, medicine.RemainingPills(Local(11, 9)));
        }

        [Fact]
        public void CountingInTheFutureDiscountsNothingTest()
            => Assert.Equal(30, CreateMedicine(30, Local(12, 12), 8).RemainingPills(Local(10, 12)));

        [Fact]
        public void SettlePillsPreservesPastWhenSchedulesChangeTest()
        {
            var medicine = CreateMedicine(30, Local(1, 12), 8);

            medicine.SettlePills(Local(11, 12));
            medicine.Schedules.Add(new MedicineSchedule { Time = new TimeOnly(20, 0) });

            Assert.Equal(20, medicine.RemainingPills(Local(11, 12)));
            Assert.Equal(18, medicine.RemainingPills(Local(12, 12)));

            medicine.SettlePills(Local(12, 12));
            medicine.Schedules.RemoveAt(0);

            Assert.Equal(18, medicine.RemainingPills(Local(12, 12)));
            Assert.Equal(17, medicine.RemainingPills(Local(13, 12)));
        }

        [Fact]
        public void SettlePillsSplitDoesNotLoseDosesTest()
        {
            var medicine = CreateMedicine(30, Local(10, 6), 8, 20);

            foreach (int hour in new[] { 7, 8, 8, 19, 20, 23 })
                medicine.SettlePills(Local(10, hour));

            Assert.Equal(28, medicine.PillsQuantity);
        }

        [Fact]
        public void IsValidSchedulesTest()
        {
            Assert.True(CreateMedicine(1, Local(10, 6), 8, 20).IsValid());
            Assert.False(CreateMedicine(1, Local(10, 6)).IsValid());
            Assert.False(CreateMedicine(1, Local(10, 6), 8, 8).IsValid());
        }
    }
}
