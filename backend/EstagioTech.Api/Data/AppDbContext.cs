using EstagioTech.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;

namespace EstagioTech.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Job> Jobs => Set<Job>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var listConverter = new ValueConverter<List<string>, string>(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<List<string>>(value, (JsonSerializerOptions?)null) ?? new List<string>()
        );

        modelBuilder.Entity<Job>(entity =>
        {
            entity.Property(job => job.Stack).HasConversion(listConverter);
            entity.Property(job => job.Requirements).HasConversion(listConverter);
            entity.Property(job => job.Salary).HasColumnType("decimal(10,2)");
            entity.HasIndex(job => job.Url).IsUnique();
        });
    }
}