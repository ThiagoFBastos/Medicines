using Medicines.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Medicines.Models
{
    [Table("medicines")]
    public class Medicine: IEntity
    {
        public static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

        [Key]
        public Guid Id { get; set; }

        public required string Name { get; set; }

        public int PillsQuantity { get; set; } = 0;

        public required long UserId { get; set; }

        public List<MedicineSchedule> Schedules { get; set; } = new();

        public DateTimeOffset RegisteredDate { get; set; } = DateTimeOffset.UtcNow;

        /// <summary>Moment at which <see cref="PillsQuantity"/> was the actual number of pills.</summary>
        public DateTimeOffset PillsCountedAt { get; set; } = DateTimeOffset.UtcNow;

        /// <summary>Moment of the last low stock alert, or null if there was none.</summary>
        public DateTimeOffset? StockAlertedAt { get; set; }

        public int RemainingPills(DateTimeOffset now)
        {
            if (now <= PillsCountedAt)
                return Math.Max(0, PillsQuantity);

            var from = TimeZoneInfo.ConvertTime(PillsCountedAt, TimeZone).DateTime;
            var to = TimeZoneInfo.ConvertTime(now, TimeZone).DateTime;
            int days = (to.Date - from.Date).Days;

            // Doses taken in the interval (from, to]
            int taken = Schedules.Sum(s => days
                + (s.Time <= TimeOnly.FromDateTime(to) ? 1 : 0)
                - (s.Time <= TimeOnly.FromDateTime(from) ? 1 : 0));

            return Math.Max(0, PillsQuantity - taken);
        }

        /// <summary>Must be called before changing the schedules or the quantity, so past doses keep the old rate.</summary>
        public void SettlePills(DateTimeOffset now)
        {
            PillsQuantity = RemainingPills(now);
            PillsCountedAt = now;
        }

        public bool IsValid()
        {
            var match = Regex.Match(Name, @"^[\p{L}][\p{L}\d]*(?:\s+[\p{L}][\p{L}\d]*)*$");

            return !string.IsNullOrEmpty(Name) && PillsQuantity >= 0 && match.Success && RegisteredDate.Offset == TimeSpan.Zero && PillsCountedAt.Offset == TimeSpan.Zero
                && Schedules.Count > 0 && Schedules.All(s => s.IsValid()) && Schedules.DistinctBy(s => s.Time).Count() == Schedules.Count;
        }
    }
}
