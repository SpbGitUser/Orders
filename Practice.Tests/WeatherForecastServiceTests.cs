using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Practice.Api.Services;
using Practice.Data;
using Practice.Data.Entities;
using StackExchange.Redis;
using System.Text.Json;

namespace Practice.Tests
{
    public class WeatherForecastServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Today = new(2026, 12, 9);

        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        private static (WeatherForecastService Service, AppDbContext Db, IDatabase Cache) CreateService(
            TimeProvider? timeProvider = null)
        {
            var db = CreateContext();

            var cache = Substitute.For<IDatabase>();
            cache.HashGetAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>()).Returns(RedisValue.Null);

            var redis = Substitute.For<IConnectionMultiplexer>();
            redis.GetDatabase().Returns(cache);

            var service = new WeatherForecastService(
                db,
                redis,
                timeProvider ?? new FixedTimeProvider(Now),
                NullLogger<WeatherForecastService>.Instance);

            return (service, db, cache);
        }

        [Fact]
        public async Task GetAsync_NoForecastForToday_CreatesTodayAndCachesIt()
        {
            var (service, db, cache) = CreateService();

            var result = await service.GetAsync();

            Assert.Equal(Today, result.Date);
            Assert.NotEqual(0, result.Id);
            Assert.Equal(1, await db.WeatherForecasts.CountAsync());
            await cache.Received(1).HashSetAsync(
                Arg.Any<RedisKey>(),
                Arg.Is<RedisValue>(field => field.ToString() == Today.ToString("yyyy-MM-dd")),
                Arg.Any<RedisValue>());
            await cache.Received(1).KeyExpireAsync(Arg.Any<RedisKey>(), TimeSpan.FromSeconds(60));
        }

        [Fact]
        public async Task GetAsync_ForecastForTodayExists_ReturnsItWithoutCreatingAnother()
        {
            var (service, db, _) = CreateService();
            db.WeatherForecasts.Add(new WeatherForecast
            {
                Date = Today,
                TemperatureC = 10,
                Summary = "Today"
            });
            await db.SaveChangesAsync();

            var result = await service.GetAsync();

            Assert.Equal("Today", result.Summary);
            Assert.Equal(1, await db.WeatherForecasts.CountAsync());
        }

        [Fact]
        public async Task GetAsync_OnlyOtherDatesInDatabase_CreatesForecastForToday()
        {
            var (service, db, _) = CreateService();
            db.WeatherForecasts.Add(new WeatherForecast
            {
                Date = Today.AddDays(-1),
                TemperatureC = 10,
                Summary = "Yesterday"
            });
            await db.SaveChangesAsync();

            var result = await service.GetAsync();

            Assert.Equal(Today, result.Date);
            Assert.NotEqual("Yesterday", result.Summary);
            Assert.Equal(2, await db.WeatherForecasts.CountAsync());
        }

        [Fact]
        public async Task GetAsync_CacheHitForToday_ReturnsCachedForecastWithoutDatabase()
        {
            var (service, db, cache) = CreateService();
            var cached = new WeatherForecast
            {
                Id = 42,
                Date = Today,
                TemperatureC = 10,
                Summary = "Cached"
            };
            cache.HashGetAsync(Arg.Any<RedisKey>(), Today.ToString("yyyy-MM-dd"))
                .Returns((RedisValue)JsonSerializer.Serialize(cached));

            var result = await service.GetAsync();

            Assert.Equal(42, result.Id);
            Assert.Equal(Today, result.Date);
            Assert.Equal(0, await db.WeatherForecasts.CountAsync());
        }

        [Fact]
        public async Task GetAsync_DayChangesDuringRequest_ReturnsForecastForNewDay()
        {
            var day1 = new DateTimeOffset(2026, 12, 9, 23, 59, 59, TimeSpan.Zero);
            var day2 = new DateTimeOffset(2026, 12, 10, 0, 0, 1, TimeSpan.Zero);
            var (service, db, cache) = CreateService(new FixedTimeProvider(day1, day2));
            var cachedYesterday = new WeatherForecast
            {
                Id = 7,
                Date = new DateOnly(2026, 12, 9),
                TemperatureC = 1,
                Summary = "Yesterday"
            };
            cache.HashGetAsync(Arg.Any<RedisKey>(), "2026-12-09")
                .Returns((RedisValue)JsonSerializer.Serialize(cachedYesterday));

            var result = await service.GetAsync();

            Assert.Equal(new DateOnly(2026, 12, 10), result.Date);
            Assert.Equal(1, await db.WeatherForecasts.CountAsync(forecast => forecast.Date == result.Date));
            Assert.Equal(0, await db.WeatherForecasts.CountAsync(forecast => forecast.Date == new DateOnly(2026, 12, 9)));
        }

        [Fact]
        public async Task GetAsync_RedisUnavailable_FallsBackToDatabase()
        {
            var (service, db, cache) = CreateService();
            cache.HashGetAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>()).Returns(
                Task.FromException<RedisValue>(
                    new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis is down")));
            cache.HashSetAsync(Arg.Any<RedisKey>(), Arg.Any<RedisValue>(), Arg.Any<RedisValue>(),
                    Arg.Any<When>(), Arg.Any<CommandFlags>())
                .Returns(Task.FromException<bool>(
                    new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Redis is down")));

            var result = await service.GetAsync();

            Assert.Equal(Today, result.Date);
            Assert.Equal(1, await db.WeatherForecasts.CountAsync());
        }

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly Queue<DateTimeOffset> _times;

            public FixedTimeProvider(params DateTimeOffset[] times)
            {
                _times = new Queue<DateTimeOffset>(times);
            }

            public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

            public override DateTimeOffset GetUtcNow() =>
                _times.Count > 1 ? _times.Dequeue() : _times.Peek();
        }
    }
}
