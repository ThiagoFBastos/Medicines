using Medicines.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Medicines.Context
{
    public class RepositoryContext : DbContext
    {
        public DbSet<Medicine> Medicines { get; private set; }

        public DbSet<MedicineSchedule> MedicineSchedules { get; private set; }

        public DbSet<User> Users { get; private set; }

        public RepositoryContext(DbContextOptions<RepositoryContext> options) : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Medicine>(med =>
            {
                med.HasKey(m => m.Id);
                med.Property(m => m.Name).IsRequired();
                med.Property(m => m.UserId).IsRequired();
                med.HasIndex(m => new { m.UserId, m.Name })
                    .IsUnique();
                med.HasMany(m => m.Schedules)
                    .WithOne()
                    .HasForeignKey(s => s.MedicineId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<MedicineSchedule>(schedule =>
            {
                schedule.HasKey(s => s.Id);
                schedule.Property(s => s.Time).IsRequired();
                schedule.HasIndex(s => new { s.MedicineId, s.Time })
                    .IsUnique();
            });

            modelBuilder.Entity<User>(u =>
            {
                u.HasKey(u => u.Id);
                u.Property(u => u.Username).IsRequired();
                u.Property(u => u.UserId).IsRequired();
                u.HasIndex(u => new { u.UserId })
                   .IsUnique();
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
