using Medicines.Models;

namespace MedicinesTests
{
    public class MedicineScheduleTest
    {
        private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(15);

        // Sao Paulo is UTC-3
        private static DateTimeOffset Local(int day, int hour, int minute, int second = 0)
            => new DateTimeOffset(2026, 5, day, hour, minute, second, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static MedicineSchedule CreateSchedule(TimeOnly time, DateTimeOffset remindedUntil)
            => new() { Time = time, RemindedUntil = remindedUntil };

        [Theory]
        [InlineData(7, 59, 59, false)]
        [InlineData(8, 0, 0, true)]
        [InlineData(8, 0, 29, true)]
        [InlineData(8, 15, 0, true)]
        [InlineData(8, 15, 1, false)]
        public void DueWithinToleranceTest(int hour, int minute, int second, bool expected)
        {
            var schedule = CreateSchedule(new TimeOnly(8, 0), Local(9, 12, 0));

            var dose = schedule.GetDueDose(Local(10, hour, minute, second), Tolerance);

            Assert.Equal(expected ? Local(10, 8, 0) : null, dose);
        }

        [Fact]
        public void RemindedOncePerDayTest()
        {
            var schedule = CreateSchedule(new TimeOnly(8, 0), Local(10, 8, 0, 10));

            Assert.Null(schedule.GetDueDose(Local(10, 8, 0, 40), Tolerance));
            Assert.Equal(Local(11, 8, 0), schedule.GetDueDose(Local(11, 8, 0, 10), Tolerance));
        }

        [Fact]
        public void DoseBeforeMidnightTest()
        {
            var schedule = CreateSchedule(new TimeOnly(23, 55), Local(10, 12, 0));

            Assert.Equal(Local(10, 23, 55), schedule.GetDueDose(Local(11, 0, 5), Tolerance));
        }

        [Fact]
        public void ScheduleCreatedAfterItsTimeTest()
        {
            var schedule = CreateSchedule(new TimeOnly(8, 0), Local(10, 8, 5));

            Assert.Null(schedule.GetDueDose(Local(10, 8, 6), Tolerance));
        }

        [Fact]
        public void RemindedUntilMustBeUtcTest()
        {
            Assert.True(CreateSchedule(new TimeOnly(8, 0), Local(10, 8, 0)).IsValid());
            Assert.False(CreateSchedule(new TimeOnly(8, 0), Local(10, 8, 0).ToOffset(TimeSpan.FromHours(-3))).IsValid());
        }
    }
}
