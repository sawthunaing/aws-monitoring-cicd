using Microsoft.EntityFrameworkCore;
using LabApp.Models;

namespace LabApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<WeatherNote> WeatherNotes => Set<WeatherNote>();
}
