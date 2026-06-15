namespace LabApp.Models;

public class WeatherNote
{
    public int Id { get; set; }
    public string City { get; set; } = string.Empty;
    public int TemperatureC { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}
