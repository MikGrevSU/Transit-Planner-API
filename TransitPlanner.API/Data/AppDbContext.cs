using Microsoft.EntityFrameworkCore;
using TransitPlanner.API.Models;

namespace TransitPlanner.API.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Stop> Stops => Set<Stop>();
    public DbSet<TransportRoute> TransportRoutes => Set<TransportRoute>();
    public DbSet<RouteStop> RouteStops => Set<RouteStop>();
    public DbSet<Schedule> Schedules => Set<Schedule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var stop = modelBuilder.Entity<Stop>();
        stop.Property(s => s.Name).HasMaxLength(150);
        stop.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Stop_Name", "\"Name\" ~ '[^[:space:]]'");
            t.HasCheckConstraint("CK_Stop_Latitude", "\"Latitude\" BETWEEN -90 AND 90");
            t.HasCheckConstraint("CK_Stop_Longitude", "\"Longitude\" BETWEEN -180 AND 180");
        });

        var route = modelBuilder.Entity<TransportRoute>();
        route.Property(r => r.Number).HasMaxLength(20);
        route.Property(r => r.Name).HasMaxLength(150);
        route.Property(r => r.Direction).HasMaxLength(150);
        route.Property(r => r.IsActive).HasDefaultValue(true);
        route.HasIndex(r => new { r.Number, r.Direction }).IsUnique();
        route.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Route_Number", "\"Number\" ~ '[^[:space:]]'");
            t.HasCheckConstraint("CK_Route_Name", "\"Name\" ~ '[^[:space:]]'");
            t.HasCheckConstraint("CK_Route_Direction", "\"Direction\" ~ '[^[:space:]]'");
        });

        var point = modelBuilder.Entity<RouteStop>();
        point.HasOne(p => p.Route).WithMany(r => r.RouteStops)
            .HasForeignKey(p => p.RouteId).OnDelete(DeleteBehavior.Cascade);
        point.HasOne(p => p.Stop).WithMany(s => s.RouteStops)
            .HasForeignKey(p => p.StopId).OnDelete(DeleteBehavior.Restrict);
        point.HasIndex(p => new { p.RouteId, p.StopOrder }).IsUnique();
        point.ToTable(t =>
        {
            t.HasCheckConstraint("CK_RouteStop_Order", "\"StopOrder\" > 0");
            t.HasCheckConstraint("CK_RouteStop_Minutes",
                "(\"StopOrder\" = 1 AND \"MinutesFromStart\" = 0) OR " +
                "(\"StopOrder\" > 1 AND \"MinutesFromStart\" > 0)");
        });

        var schedule = modelBuilder.Entity<Schedule>();
        schedule.HasOne(s => s.Route).WithMany(r => r.Schedules)
            .HasForeignKey(s => s.RouteId).OnDelete(DeleteBehavior.Cascade);
        schedule.HasIndex(s => new { s.RouteId, s.DepartureTime }).IsUnique();
    }
}
