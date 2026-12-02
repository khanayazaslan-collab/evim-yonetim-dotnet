using EvimYonetim.Models;
using Microsoft.EntityFrameworkCore;

namespace EvimYonetim.Data;

public class EvimDbContext(DbContextOptions<EvimDbContext> options) : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<MealPlan> MealPlans => Set<MealPlan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<TaskItem>().Property(x => x.Status).HasMaxLength(30).IsRequired();
        modelBuilder.Entity<TaskItem>().Property(x => x.Priority).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<Expense>().Property(x => x.Amount).HasPrecision(12, 2);
        modelBuilder.Entity<Expense>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<Expense>().Property(x => x.Category).HasMaxLength(40).IsRequired();
        modelBuilder.Entity<InventoryItem>().Property(x => x.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<InventoryItem>().Property(x => x.Quantity).HasPrecision(18, 2);
        modelBuilder.Entity<InventoryItem>().Property(x => x.MinimumQuantity).HasPrecision(18, 2);
        modelBuilder.Entity<InventoryItem>().Property(x => x.Unit).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<AppUser>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<AppUser>().Property(x => x.Email).HasMaxLength(180).IsRequired();
        modelBuilder.Entity<AppUser>().Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        modelBuilder.Entity<AppUser>().Property(x => x.Role).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<CalendarEvent>().Property(x => x.Title).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<CalendarEvent>().Property(x => x.EventTime).HasMaxLength(5);
        modelBuilder.Entity<MealPlan>().Property(x => x.MealType).HasMaxLength(30).IsRequired();
        modelBuilder.Entity<MealPlan>().Property(x => x.Dish).HasMaxLength(180).IsRequired();
    }
}
