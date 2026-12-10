using InventoryMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Equipment> Equipments => Set<Equipment>();
        public DbSet<Borrower> Borrowers => Set<Borrower>();
        public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Each asset tag can only be used once.
            modelBuilder.Entity<Equipment>()
                .HasIndex(e => e.AssetTag)
                .IsUnique();

            // Do not delete a parent record while other records still use it.
            modelBuilder.Entity<Category>()
                .HasMany(c => c.Equipments)
                .WithOne(e => e.Category)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Borrower>()
                .HasMany(b => b.BorrowRecords)
                .WithOne(r => r.Borrower)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Equipment>()
                .HasMany(e => e.BorrowRecords)
                .WithOne(r => r.Equipment)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
