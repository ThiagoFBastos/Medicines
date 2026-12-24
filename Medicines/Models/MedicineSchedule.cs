using Medicines.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Medicines.Models
{
    [Table("medicine_schedules")]
    public class MedicineSchedule: IEntity
    {
        [Key]
        public Guid Id { get; set; }

        public Guid MedicineId { get; set; }

        /// <summary>Local time in <see cref="Medicine.TimeZone"/>, with minute precision.</summary>
        public required TimeOnly Time { get; set; }

        /// <summary>Doses up to this moment don't need a reminder anymore.</summary>
        public DateTimeOffset RemindedUntil { get; set; } = DateTimeOffset.UtcNow;

        /// <summary>Latest dose at or before <paramref name="now"/>, or null if it was already reminded or is older than <paramref name="tolerance"/>.</summary>
        public DateTimeOffset? GetDueDose(DateTimeOffset now, TimeSpan tolerance)
        {
            var localNow = TimeZoneInfo.ConvertTime(now, Medicine.TimeZone).DateTime;
            var localDose = localNow.Date + Time.ToTimeSpan();

            if (localDose > localNow)
                localDose = localDose.AddDays(-1);

            var dose = new DateTimeOffset(localDose, Medicine.TimeZone.GetUtcOffset(localDose));

            return dose > RemindedUntil && now - dose <= tolerance ? dose : null;
        }

        public bool IsValid() => Time.Ticks % TimeSpan.TicksPerMinute == 0 && RemindedUntil.Offset == TimeSpan.Zero;
    }
}
