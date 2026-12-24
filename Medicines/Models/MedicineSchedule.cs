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

        public bool IsValid() => Time.Ticks % TimeSpan.TicksPerMinute == 0;
    }
}
