using Gridly.Constants;
using Gridly.Dtos;
using Gridly.EndPoints.Interfaces;
using Gridly.Enums;
using Gridly.Repositories.Interfaces;
using Gridly.Services;
using Gridly.Tests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gridly.Tests.Services;

public class WeatherPeriodicRefreshBackgroundServiceTests
{
    private sealed class TestableRefreshService(IServiceScopeFactory scopeFactory)
        : WeatherPeriodicRefreshBackgroundService(
            NullLogger<WeatherPeriodicRefreshBackgroundService>.Instance,
            scopeFactory,
            new FakeProviderKeysProtectionService())
    {
        public Task Run() => RunRefresh(CancellationToken.None);

        public TestableRefreshService WithoutDelay()
        {
            Delay = (_, _) => Task.CompletedTask;
            return this;
        }
    }

    private sealed class ThrowingWeatherRepository : IWeatherRepository
    {
        public Task<WeatherDataModel?> Get(string address) => throw new InvalidOperationException();
        public Task<IEnumerable<StoredWeatherDataDto>?> GetStoredWeatherData() => throw new InvalidOperationException("db down");
        public Task<WeatherDataModel> Upsert(WeatherDataModel weather) => throw new InvalidOperationException();
    }

    private static StoredWeatherDataDto MakeStored(string address) => new()
    {
        Id = 1,
        CardId = 1,
        Address = address,
        Timezone = "Europe/Stockholm",
        Description = "old",
        FetchedAt = DateTime.UtcNow.AddHours(-2),
    };

    private static FakeLocalProvidersRepository MakeProviders() => new()
    {
        StoredKey = new ProviderKeyDtoModel
        {
            Provider = EndpointStrings.VisualCrossingProvider,
            EncryptedKey = "protected:key",
            Status = nameof(ProvidersKeyStatusEnum.Valid),
        }
    };

    private static TestableRefreshService MakeService(
        IWeatherRepository weatherRepository,
        IWeatherEndPoint weatherEndPoint,
        ILocalProvidersRepository providersRepository)
    {
        var provider = new ServiceCollection()
            .AddSingleton(weatherRepository)
            .AddSingleton(weatherEndPoint)
            .AddSingleton(providersRepository)
            .BuildServiceProvider();
        return new TestableRefreshService(provider.GetRequiredService<IServiceScopeFactory>()).WithoutDelay();
    }

    [Fact]
    public async Task Refresh_WhenProviderReturnsWeather_UpsertsEachStoredAddress()
    {
        var weatherRepository = new FakeWeatherRepository
        {
            StoredWeatherData = [MakeStored("Stockholm"), MakeStored("Oslo")]
        };
        var endPoint = new FakeWeatherEndPoint
        {
            Result = (StatusCodes.Status200OK,
                new WeatherDataDto("Stockholm", "Europe/Stockholm", "Clear", [new DaysDto(20, 20, 50, 5, 180)], DateTime.UtcNow))
        };
        var providers = MakeProviders();

        await MakeService(weatherRepository, endPoint, providers).Run();

        Assert.Equal(2, endPoint.GetCallCount);
        Assert.Equal(2, weatherRepository.UpsertCallCount);
        Assert.Equal(nameof(ProvidersKeyStatusEnum.Valid), providers.LastUpdatedStatus);
    }

    [Fact]
    public async Task Refresh_WhenProviderRejectsTheKey_MarksTheKeyInvalid()
    {
        var weatherRepository = new FakeWeatherRepository { StoredWeatherData = [MakeStored("Stockholm")] };
        var endPoint = new FakeWeatherEndPoint { Result = (StatusCodes.Status401Unauthorized, null) };
        var providers = MakeProviders();

        await MakeService(weatherRepository, endPoint, providers).Run();

        Assert.Equal(0, weatherRepository.UpsertCallCount);
        Assert.Equal(nameof(ProvidersKeyStatusEnum.Invalid), providers.LastUpdatedStatus);
    }

    [Fact]
    public async Task Refresh_WhenProviderIsUnavailable_KeepsTheKeyStatus()
    {
        var weatherRepository = new FakeWeatherRepository { StoredWeatherData = [MakeStored("Stockholm")] };
        var endPoint = new FakeWeatherEndPoint { Result = (0, null) };
        var providers = MakeProviders();

        await MakeService(weatherRepository, endPoint, providers).Run();

        Assert.Equal(0, providers.UpdateStatusCallCount);
    }

    [Fact]
    public async Task Refresh_WhenNoKeyIsStored_SkipsTheProvider()
    {
        var weatherRepository = new FakeWeatherRepository { StoredWeatherData = [MakeStored("Stockholm")] };
        var endPoint = new FakeWeatherEndPoint();

        await MakeService(weatherRepository, endPoint, new FakeLocalProvidersRepository()).Run();

        Assert.Equal(0, endPoint.GetCallCount);
    }

    [Fact]
    public async Task Refresh_WhenTheDatabaseFails_DoesNotThrow()
    {
        var service = MakeService(new ThrowingWeatherRepository(), new FakeWeatherEndPoint(), MakeProviders());

        var exception = await Record.ExceptionAsync(service.Run);

        Assert.Null(exception);
    }
}
