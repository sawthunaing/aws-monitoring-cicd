using Microsoft.EntityFrameworkCore;
using LabApp.Data;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// MySQL connection string comes from appsettings / env (set by Ansible)
var connString = builder.Configuration.GetConnectionString("Default")
    ?? "server=localhost;port=3306;database=labdb;user=appuser;password=changeme";

// Pin server version so EF design-time (migrations) doesn't need a live DB
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(connString, new MySqlServerVersion(new Version(8, 0, 0))));

builder.Services.AddControllers();

var app = builder.Build();

// --- Prometheus metrics ---
// UseHttpMetrics() auto-collects per-request duration, count, and status code.
// It must come early so it wraps the whole request pipeline.
app.UseHttpMetrics();

// Health endpoints
app.MapGet("/", () => Results.Ok(new { status = "ok", app = "LabApp", time = DateTime.UtcNow }));
app.MapGet("/health", () => Results.Ok("healthy"));

app.MapControllers();

// Exposes GET /metrics for Prometheus to scrape
app.MapMetrics();

app.Run("http://0.0.0.0:5000");