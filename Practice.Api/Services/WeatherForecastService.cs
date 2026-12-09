using Microsoft.EntityFrameworkCore;
using Practice.Data;
using Practice.Data.Entities;

namespace Practice.Api.Services
{
    public class WeatherForecastService
    {
        private static readonly string[] Summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };

        private readonly AppDbContext _db;

        public WeatherForecastService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<WeatherForecast>> GetAsync()
        {
            var forecasts = await _db.WeatherForecasts.AsNoTracking().ToListAsync();

            // shortcut: two parallel first requests can each seed rows; add a lock or unique key if this gets real traffic.
            if (forecasts.Count == 0)
            {
                forecasts = Enumerable.Range(1, 5).Select(index => new WeatherForecast
                {
                    Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                    TemperatureC = Random.Shared.Next(-20, 55),
                    Summary = Summaries[Random.Shared.Next(Summaries.Length)]
                }).ToList();

                _db.WeatherForecasts.AddRange(forecasts);
                await _db.SaveChangesAsync();
            }

            return forecasts;
        }
    }
}
