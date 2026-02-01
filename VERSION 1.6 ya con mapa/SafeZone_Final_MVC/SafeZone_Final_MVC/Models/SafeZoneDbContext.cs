using SafeZone_Final_MVC.Models;
using SafeZone_Final_MVC.Models.Models;
using System.Data.Entity;

public class SafeZoneDbContext : DbContext
{
    public SafeZoneDbContext() : base("SafeZoneDB_Quito_2026") { }

    public DbSet<Parish> Parishes { get; set; }
    public DbSet<Location> Locations { get; set; }
    // public DbSet<Alert> Alerts { get; set; } // ya lo debes tener

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Parish>().ToTable("Parishes");
        modelBuilder.Entity<Location>().ToTable("Locations");

        modelBuilder.Entity<Location>()
            .HasRequired(l => l.Parish)
            .WithMany()
            .HasForeignKey(l => l.ParishId);
    }
}
