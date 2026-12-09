using Microsoft.EntityFrameworkCore;
using Practice.Api.Services;
using Practice.Data;
using Practice.Data.Entities;

namespace Practice.Tests
{
    public class WeatherForecastServiceTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        [Fact]
        public async Task GetAsync_EmptyDatabase_CreatesAndSavesFiveForecasts()
        {
            using var db = CreateContext();
            var service = new WeatherForecastService(db);

            var result = await service.GetAsync();

            Assert.Equal(5, result.Count());
            Assert.Equal(5, await db.WeatherForecasts.CountAsync());
            Assert.All(result, forecast => Assert.NotEqual(0, forecast.Id));
        }

        [Fact]
        public async Task GetAsync_ExistingForecasts_ReturnsThemWithoutSeeding()
        {
            using var db = CreateContext();
            db.WeatherForecasts.Add(new WeatherForecast
            {
                Date = new DateOnly(2026, 1, 1),
                TemperatureC = 10,
                Summary = "Test"
            });
            await db.SaveChangesAsync();
            var service = new WeatherForecastService(db);

            var result = await service.GetAsync();

            var forecast = Assert.Single(result);
            Assert.Equal("Test", forecast.Summary);
            Assert.Equal(1, await db.WeatherForecasts.CountAsync());
        }
    }
}
