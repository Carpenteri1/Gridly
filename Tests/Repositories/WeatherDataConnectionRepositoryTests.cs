using Gridly.Dtos;
using Gridly.Entities;
using Gridly.Repositories;
using Gridly.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Gridly.Tests.Repositories;

public class WeatherDataConnectionRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private async Task<(int CardId, int FirstWeatherId, int SecondWeatherId)> SeedCardAndWeather()
    {
        await using var context = _database.CreateContext();
        var card = new CardEntity { Name = "Weather", Settings = new SettingsEntity { Width = 250, Height = 250 } };
        context.RowColumns.Add(new ColumnRowEntity { RowPosition = 1, Cards = [card] });
        var first = new WeatherDataEntity { Address = "Stockholm", Timezone = "Europe/Stockholm", Description = "Clear" };
        var second = new WeatherDataEntity { Address = "Oslo", Timezone = "Europe/Oslo", Description = "Rain" };
        context.WeatherData.AddRange(first, second);
        await context.SaveChangesAsync();
        return (card.Id, first.Id, second.Id);
    }

    [Fact]
    public async Task Upsert_WhenCardDoesNotExist_ReturnsNullWithoutStoring()
    {
        var (_, weatherId, _) = await SeedCardAndWeather();
        await using var context = _database.CreateContext();

        var result = await new WeatherDataConnectionRepository(context)
            .Upsert(new WeatherDataConnectionDtoModel { CardId = 999, WeatherId = weatherId });

        Assert.Null(result);
        Assert.Empty(await context.WeatherDataConnections.ToListAsync());
    }

    [Fact]
    public async Task Upsert_WhenCardIsAlreadyLinked_ReplacesTheWeather()
    {
        var (cardId, firstId, secondId) = await SeedCardAndWeather();
        await using (var context = _database.CreateContext())
            await new WeatherDataConnectionRepository(context)
                .Upsert(new WeatherDataConnectionDtoModel { CardId = cardId, WeatherId = firstId });

        await using (var context = _database.CreateContext())
            await new WeatherDataConnectionRepository(context)
                .Upsert(new WeatherDataConnectionDtoModel { CardId = cardId, WeatherId = secondId });

        await using var verify = _database.CreateContext();
        var link = Assert.Single(await new WeatherDataConnectionRepository(verify).GetManyById(cardId, null));
        Assert.Equal(secondId, link.WeatherId);
    }

    [Fact]
    public async Task Link_WithUnknownCard_IsRejectedByTheDatabase()
    {
        var (_, weatherId, _) = await SeedCardAndWeather();
        await using var context = _database.CreateContext();
        context.WeatherDataConnections.Add(new WeatherDataConnectionEntity { CardId = 0, WeatherId = weatherId });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }
}
