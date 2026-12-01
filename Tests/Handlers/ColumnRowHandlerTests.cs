using Gridly.Commands;
using Gridly.Entities;
using Gridly.Handlers;
using Gridly.Models;
using Gridly.Querys;
using Gridly.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Gridly.Tests.Handlers;

public class ColumnRowHandlerTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private static CardModel MakeCard(int id = 0, string name = "Router", int indexPosition = 1, bool withIcon = true) =>
        new()
        {
            Id = id,
            IndexPosition = indexPosition,
            Name = name,
            Url = $"http://{name.ToLowerInvariant()}.local",
            Type = "Custom",
            IconData = withIcon
                ? new IconModel { Name = name, Type = "material", Base64Data = "", MaterialIcon = "wifi" }
                : null,
            Settings = new SettingsModel { Width = 250, Height = 250 },
        };

    private static ColumnRowModel MakeRow(int id, int rowPosition, params CardModel[] cards) =>
        new() { Id = id, RowPosition = rowPosition, RowWidth = 1000, Cards = cards };

    private async Task Save(params ColumnRowModel[] rows)
    {
        await using var context = _database.CreateContext();
        var commands = new BatchSaveColumnRowCommands();
        commands.AddRange(rows);

        var result = await new ColumnRowHandler(context).Handle(commands, CancellationToken.None);

        ResultAssertions.AssertStatusCode(result, StatusCodes.Status200OK);
    }

    private async Task<List<ColumnRowModel>> Get()
    {
        await using var context = _database.CreateContext();
        var result = await new ColumnRowHandler(context).Handle(new GetAllRowColumnsQuery(), CancellationToken.None);
        return ResultAssertions.AssertOk<List<ColumnRowModel>>(result);
    }

    private async Task<CardModel> SaveSingleCard(CardModel card)
    {
        await Save(MakeRow(0, 1, card));
        return (await Get()).Single().Cards.Single();
    }

    [Fact]
    public async Task HandleGet_WhenNothingIsStored_ReturnsNoContent()
    {
        await using var context = _database.CreateContext();

        var result = await new ColumnRowHandler(context).Handle(new GetAllRowColumnsQuery(), CancellationToken.None);

        ResultAssertions.AssertStatusCode(result, StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task HandleBatchSave_WithNewRowAndCards_StoresThemInOrder()
    {
        await Save(
            MakeRow(0, 1, MakeCard(name: "Router", indexPosition: 1), MakeCard(name: "Nas", indexPosition: 2)),
            MakeRow(0, 2, MakeCard(name: "Printer", indexPosition: 1)));

        var rows = await Get();

        Assert.Equal(2, rows.Count);
        Assert.Equal(["Router", "Nas"], rows[0].Cards.Select(c => c.Name));
        Assert.Equal(["Printer"], rows[1].Cards.Select(c => c.Name));
        var router = rows[0].Cards.First();
        Assert.Equal("wifi", router.IconData?.MaterialIcon);
        Assert.Equal(250, router.Settings?.Width);
    }

    [Fact]
    public async Task HandleBatchSave_WhenExistingCardIsEdited_SavesAllFieldsSettingsAndIcon()
    {
        var stored = await SaveSingleCard(MakeCard());
        var rowId = (await Get()).Single().Id;

        var edited = MakeCard(stored.Id, "Gateway");
        edited.Url = "http://gateway.local";
        edited.IconUrl = "/icons/gateway.png";
        edited.Settings = new SettingsModel { Width = 600, Height = 400, TitleHidden = true, ImageHidden = true };
        edited.IconData = new IconModel { Name = "Gateway", Type = "material", Base64Data = "", MaterialIcon = "router" };
        await Save(MakeRow(rowId, 1, edited));

        var card = (await Get()).Single().Cards.Single();
        Assert.Equal(stored.Id, card.Id);
        Assert.Equal("Gateway", card.Name);
        Assert.Equal("http://gateway.local", card.Url);
        Assert.Equal("/icons/gateway.png", card.IconUrl);
        Assert.Equal(600, card.Settings?.Width);
        Assert.Equal(400, card.Settings?.Height);
        Assert.True(card.Settings?.TitleHidden);
        Assert.True(card.Settings?.ImageHidden);
        Assert.Equal("router", card.IconData?.MaterialIcon);

        await using var context = _database.CreateContext();
        Assert.Equal(1, await context.Icons.CountAsync());
        Assert.Equal(1, await context.Settings.CountAsync());
    }

    [Fact]
    public async Task HandleBatchSave_WhenCardIsRemoved_DeletesCardSettingsIconAndWeatherLink()
    {
        await Save(MakeRow(0, 1, MakeCard(name: "Keep", indexPosition: 1), MakeCard(name: "Remove", indexPosition: 2)));
        var row = (await Get()).Single();
        var keep = row.Cards.Single(c => c.Name == "Keep");
        var remove = row.Cards.Single(c => c.Name == "Remove");

        await using (var setup = _database.CreateContext())
        {
            var weather = new WeatherDataEntity { Address = "Stockholm", Timezone = "Europe/Stockholm", Description = "Clear" };
            setup.WeatherData.Add(weather);
            await setup.SaveChangesAsync();
            setup.WeatherDataConnections.Add(new WeatherDataConnectionEntity { CardId = remove.Id, WeatherId = weather.Id });
            await setup.SaveChangesAsync();
        }

        await Save(MakeRow(row.Id, 1, keep));

        await using var context = _database.CreateContext();
        Assert.Equal(["Keep"], await context.Cards.Select(c => c.Name).ToListAsync());
        Assert.Equal(1, await context.Settings.CountAsync());
        Assert.Equal(1, await context.IconsConnected.CountAsync());
        Assert.Equal(1, await context.Icons.CountAsync());
        Assert.Empty(await context.WeatherDataConnections.ToListAsync());
    }

    [Fact]
    public async Task HandleBatchSave_WhenAllCardsAreRemoved_LeavesNoRowsCardsOrIcons()
    {
        await SaveSingleCard(MakeCard());

        await Save();

        await using var context = _database.CreateContext();
        Assert.Empty(await context.RowColumns.ToListAsync());
        Assert.Empty(await context.Cards.ToListAsync());
        Assert.Empty(await context.Settings.ToListAsync());
        Assert.Empty(await context.Icons.ToListAsync());
        Assert.Empty(await context.IconsConnected.ToListAsync());
    }

    [Fact]
    public async Task HandleBatchSave_WhenIconIsCleared_DeletesTheIcon()
    {
        var stored = await SaveSingleCard(MakeCard());
        var rowId = (await Get()).Single().Id;

        await Save(MakeRow(rowId, 1, MakeCard(stored.Id, withIcon: false)));

        var card = (await Get()).Single().Cards.Single();
        Assert.Null(card.IconData);
        await using var context = _database.CreateContext();
        Assert.Empty(await context.Icons.ToListAsync());
        Assert.Empty(await context.IconsConnected.ToListAsync());
    }

    [Fact]
    public async Task HandleBatchSave_WhenCardIdIsUnknown_StoresItAsANewCard()
    {
        await Save(MakeRow(0, 1, MakeCard(id: 999, name: "Stale")));

        var card = (await Get()).Single().Cards.Single();
        Assert.Equal("Stale", card.Name);
        Assert.NotEqual(999, card.Id);
    }

    [Fact]
    public async Task HandleBatchSave_WhenNewCardHasNoSettings_UsesTheDefaultSize()
    {
        var card = MakeCard();
        card.Settings = null;

        var stored = await SaveSingleCard(card);

        Assert.Equal(250, stored.Settings?.Width);
        Assert.Equal(250, stored.Settings?.Height);
    }

    [Fact]
    public async Task HandleBatchSave_WhenRowHasNullCards_SkipsTheRow()
    {
        await Save(new ColumnRowModel { Id = 0, RowPosition = 1, Cards = null! }, MakeRow(0, 2, MakeCard()));

        var rows = await Get();
        Assert.Single(rows);
    }

    [Fact]
    public async Task HandleBatchSave_WhenCardMovesToAnotherRow_KeepsTheCardAndRemovesTheEmptyRow()
    {
        await Save(MakeRow(0, 1, MakeCard(name: "Mover")), MakeRow(0, 2, MakeCard(name: "Stay")));
        var rows = await Get();
        var mover = rows[0].Cards.Single();
        var stay = rows[1].Cards.Single();

        mover.IndexPosition = 2;
        await Save(MakeRow(rows[1].Id, 1, stay, mover));

        var result = (await Get()).Single();
        Assert.Equal(rows[1].Id, result.Id);
        Assert.Equal(["Stay", "Mover"], result.Cards.Select(c => c.Name));
        Assert.Equal(mover.Id, result.Cards.Last().Id);
    }
}
