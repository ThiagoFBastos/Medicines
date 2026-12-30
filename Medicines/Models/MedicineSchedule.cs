using Medicines.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Medicines.Models
{
    [Table("medicine_schedules")]
    public class MedicineSchedule: IEntity
    {
        public static readonly TimeSpan ReminderInterval = TimeSpan.FromMinutes(5);

        public const int MaxRepetitions = 3;

        /// <summary>A dose is reminded for this long: it fits the first reminder and <see cref="MaxRepetitions"/> repetitions.</summary>
        public static readonly TimeSpan ReminderWindow = ReminderInterval * (MaxRepetitions + 1);

        [Key]
        public Guid Id { get; set; }

        public Guid MedicineId { get; set; }

        /// <summary>Local time in <see cref="Medicine.TimeZone"/>, with minute precision.</summary>
        public required TimeOnly Time { get; set; }

        /// <summary>Moment of the last reminder, or the end of the dose's <see cref="ReminderWindow"/> if its reminders were stopped.</summary>
        public DateTimeOffset RemindedUntil { get; set; } = DateTimeOffset.UtcNow;

        /// <summary>New schedule that doesn't remind a dose from before <paramref name="now"/>.</summary>
        public static MedicineSchedule Create(TimeOnly time, DateTimeOffset now)
        {
            var schedule = new MedicineSchedule { Time = time, RemindedUntil = now };
            var windowEnd = GetReminderEnd(schedule.GetLastDose(now));

            if (windowEnd > now)
                schedule.RemindedUntil = windowEnd;

            return schedule;
        }

        /// <summary>Reminding until this moment (in UTC) means that <paramref name="dose"/> has no more reminders.</summary>
        public static DateTimeOffset GetReminderEnd(DateTimeOffset dose) => (dose + ReminderWindow).ToUniversalTime();

        /// <summary>Latest dose at or before <paramref name="now"/>, or null if there is no reminder to send for it at this moment.</summary>
        public DateTimeOffset? GetDueDose(DateTimeOffset now)
        {
            var dose = GetLastDose(now);

            if (now - dose >= ReminderWindow)
                return null;

            return RemindedUntil < dose || now - RemindedUntil >= ReminderInterval ? dose : null;
        }

        private DateTimeOffset GetLastDose(DateTimeOffset now)
        {
            var localNow = TimeZoneInfo.ConvertTime(now, Medicine.TimeZone).DateTime;
            var localDose = localNow.Date + Time.ToTimeSpan();

            if (localDose > localNow)
                localDose = localDose.AddDays(-1);

            return new DateTimeOffset(localDose, Medicine.TimeZone.GetUtcOffset(localDose));
        }

        public bool IsValid() => Time.Ticks % TimeSpan.TicksPerMinute == 0 && RemindedUntil.Offset == TimeSpan.Zero;
    }
}
