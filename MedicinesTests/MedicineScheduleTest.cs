using Medicines.Models;

namespace MedicinesTests
{
    public class MedicineScheduleTest
    {
        // Sao Paulo is UTC-3
        private static DateTimeOffset Local(int day, int hour, int minute, int second = 0)
            => new DateTimeOffset(2026, 5, day, hour, minute, second, TimeSpan.FromHours(-3)).ToUniversalTime();

        private static MedicineSchedule CreateSchedule(TimeOnly time, DateTimeOffset remindedUntil)
            => new() { Time = time, RemindedUntil = remindedUntil };

        [Theory]
        [InlineData(7, 59, 59, false)]
        [InlineData(8, 0, 0, true)]
        [InlineData(8, 0, 29, true)]
        [InlineData(8, 19, 59, true)]
        [InlineData(8, 20, 0, false)]
        public void DueWithinWindowTest(int hour, int minute, int second, bool expected)
        {
            var schedule = CreateSchedule(new TimeOnly(8, 0), Local(9, 12, 0));

            var dose = schedule.GetDueDose(Local(10, hour, minute, second));

            Assert.Equal(expected ? Local(10, 8, 0) : null, dose);
        }

        [Theory]
        [InlineData(8, 0, 40, false)]
        [InlineData(8, 5, 9, false)]
        [InlineData(8, 5, 10, true)]
        public void RepeatsAfterIntervalTest(int hour, int minute, int second, bool expected)
        {
            var schedule = CreateSchedule(new TimeOnly(8, 0), Local(10, 8, 0, 10));

            var dose = schedule.GetDueDose(Local(10, hour, minute, second));

            Assert.Equal(expected ? Local(10, 8, 0) : null, dose);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(17)]
        [InlineData(29)]
        public void SendsFourRemindersPerDoseTest(int firstSecond)
        {
            var schedule = CreateSchedule(new TimeOnly(8, 0), Local(9, 12, 0));
            int sent = 0;

            // The worker checks every 30 seconds
            for (var now = Local(10, 7, 50, firstSecond); now < Local(10, 9, 0); now = now.AddSeconds(30))
            {
                if (schedule.GetDueDose(now) is null)
                    continue;

                schedule.RemindedUntil = now;
                sent++;
            }

            Assert.Equal(1 + MedicineSchedule.MaxRepetitions, sent);
        }

        [Fact]
        public void StoppedUntilNextDoseTest()
        {
            var schedule = CreateSchedule(new TimeOnly(8, 0), MedicineSchedule.GetReminderEnd(Local(10, 8, 0)));

            for (var now = Local(10, 8, 0); now < Local(11, 8, 0); now = now.AddSeconds(30))
                Assert.Null(schedule.GetDueDose(now));

            Assert.Equal(Local(11, 8, 0), schedule.GetDueDose(Local(11, 8, 0)));
        }

        [Fact]
        public void ReminderEndIsUtcTest()
        {
            var end = MedicineSchedule.GetReminderEnd(Local(10, 8, 0).ToOffset(TimeSpan.FromHours(-3)));

            Assert.Equal(TimeSpan.Zero, end.Offset);
            Assert.Equal(Local(10, 8, 20), end);
        }

        [Fact]
        public void DoseBeforeMidnightTest()
        {
            var schedule = CreateSchedule(new TimeOnly(23, 55), Local(10, 12, 0));

            Assert.Equal(Local(10, 23, 55), schedule.GetDueDose(Local(11, 0, 5)));
        }

        [Fact]
        public void ScheduleCreatedAfterItsTimeTest()
        {
            var schedule = MedicineSchedule.Create(new TimeOnly(8, 0), Local(10, 8, 2));

            for (var now = Local(10, 8, 2); now < Local(11, 8, 0); now = now.AddSeconds(30))
                Assert.Null(schedule.GetDueDose(now));

            Assert.True(schedule.IsValid());
            Assert.Equal(Local(11, 8, 0), schedule.GetDueDose(Local(11, 8, 0)));
        }

        [Fact]
        public void ScheduleCreatedBeforeItsTimeTest()
        {
            var schedule = MedicineSchedule.Create(new TimeOnly(8, 0), Local(10, 7, 59));

            Assert.Equal(Local(10, 7, 59), schedule.RemindedUntil);
            Assert.Equal(Local(10, 8, 0), schedule.GetDueDose(Local(10, 8, 0)));
        }

        [Fact]
        public void RemindedUntilMustBeUtcTest()
        {
            Assert.True(CreateSchedule(new TimeOnly(8, 0), Local(10, 8, 0)).IsValid());
            Assert.False(CreateSchedule(new TimeOnly(8, 0), Local(10, 8, 0).ToOffset(TimeSpan.FromHours(-3))).IsValid());
        }
    }
}
