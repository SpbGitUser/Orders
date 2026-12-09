using Microsoft.EntityFrameworkCore;
using Practice.Data;
using Practice.Data.Entities;
using StackExchange.Redis;
using System.Text.Json;

namespace Practice.Api.Services
{
    public class WeatherForecastService
    {
        private const string CacheKey = "weatherforecasts";
        private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

        private static readonly string[] Summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };

        private readonly AppDbContext _db;
        private readonly IConnectionMultiplexer _redis;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<WeatherForecastService> _logger;

        public WeatherForecastService(
            AppDbContext db,
            IConnectionMultiplexer redis,
            TimeProvider timeProvider,
            ILogger<WeatherForecastService> logger)
        {
            _db = db;
            _redis = redis;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<WeatherForecast> GetAsync()
        {
            while (true)
            {
                var today = Today();

                var forecast = await GetCachedAsync(today) ?? await GetOrCreateAsync(today);
                await CacheAsync(forecast);

                // The day can change while Redis/Postgres are answering; never return yesterday's forecast.
                if (forecast.Date == Today())
                {
                    return forecast;
                }
            }
        }

        private DateOnly Today() => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        private async Task<WeatherForecast> GetOrCreateAsync(DateOnly today)
        {
            var forecast = await _db.WeatherForecasts
                .AsNoTracking()
                .FirstOrDefaultAsync(forecast => forecast.Date == today);

            // shortcut: two parallel first requests can each seed a row; add a unique key on Date if this gets real traffic.
            if (forecast is null)
            {
                forecast = new WeatherForecast
                {
                    Date = today,
                    TemperatureC = Random.Shared.Next(-20, 55),
                    Summary = Summaries[Random.Shared.Next(Summaries.Length)]
                };

                _db.WeatherForecasts.Add(forecast);
                await _db.SaveChangesAsync();
            }

            return forecast;
        }

        private static string ToCacheField(DateOnly date) => date.ToString("yyyy-MM-dd");

        private async Task<WeatherForecast?> GetCachedAsync(DateOnly date)
        {
            try
            {
                var value = await _redis.GetDatabase().HashGetAsync(CacheKey, ToCacheField(date));
                if (value.IsNullOrEmpty)
                {
                    return null;
                }

                var forecast = JsonSerializer.Deserialize<WeatherForecast>(value.ToString());
                return forecast?.Date == date ? forecast : null;
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis is unavailable, reading today's weather forecast from the database");
                return null;
            }
        }

        private async Task CacheAsync(WeatherForecast forecast)
        {
            try
            {
                var database = _redis.GetDatabase();
                await database.HashSetAsync(
                    CacheKey,
                    ToCacheField(forecast.Date),
                    JsonSerializer.Serialize(forecast));
                await database.KeyExpireAsync(CacheKey, CacheTtl);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Could not cache today's weather forecast in Redis");
            }
        }
    }
}
