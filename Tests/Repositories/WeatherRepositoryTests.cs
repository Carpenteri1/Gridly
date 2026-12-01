using Gridly.Dtos;
using Gridly.Entities;
using Gridly.Repositories;
using Gridly.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Gridly.Tests.Repositories;

public class WeatherRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private static WeatherDataModel MakeWeather(double temp, string address = "Stockholm") => new()
    {
        Address = address,
        Timezone = "Europe/Stockholm",
        Description = "Clear",
        Temp = temp,
        FeelsLike = temp,
        Humidity = 50,
        WindSpeed = 5,
        WindDir = 180,
        FetchedAt = DateTime.UtcNow,
    };

    [Fact]
    public async Task Upsert_WhenAddressIsNew_InsertsWeather()
    {
        await using var context = _database.CreateContext();

        var saved = await new WeatherRepository(context).Upsert(MakeWeather(20));

        Assert.NotEqual(0, saved.Id);
        Assert.Equal(20, (await new WeatherRepository(context).Get("Stockholm"))?.Temp);
    }

    [Fact]
    public async Task Upsert_WhenAddressIsStored_UpdatesTheSameRow()
    {
        int firstId;
        await using (var context = _database.CreateContext())
            firstId = (await new WeatherRepository(context).Upsert(MakeWeather(20))).Id;

        await using (var context = _database.CreateContext())
        {
            var updated = await new WeatherRepository(context).Upsert(MakeWeather(-3));
            Assert.Equal(firstId, updated.Id);
        }

        await using var verify = _database.CreateContext();
        var row = Assert.Single(await verify.WeatherData.ToListAsync());
        Assert.Equal(-3, row.Temp);
    }

    [Fact]
    public async Task GetStoredWeatherData_ReturnsWeatherLinkedToCards()
    {
        await using var context = _database.CreateContext();
        var card = new CardEntity { Name = "Weather", Settings = new SettingsEntity { Width = 250, Height = 250 } };
        context.RowColumns.Add(new ColumnRowEntity { RowPosition = 1, Cards = [card] });
        await context.SaveChangesAsync();
        var repository = new WeatherRepository(context);
        var weather = await repository.Upsert(MakeWeather(12));
        await repository.Upsert(MakeWeather(5, "Oslo"));
        context.WeatherDataConnections.Add(new WeatherDataConnectionEntity { CardId = card.Id, WeatherId = weather.Id });
        await context.SaveChangesAsync();

        var stored = (await repository.GetStoredWeatherData())!.ToList();

        var entry = Assert.Single(stored);
        Assert.Equal(card.Id, entry.CardId);
        Assert.Equal("Stockholm", entry.Address);
        Assert.Equal(weather.Id, entry.Id);
    }
}
