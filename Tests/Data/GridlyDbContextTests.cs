using Gridly.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Gridly.Tests.Data;

public class GridlyDbContextTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Migrations_SeedWidgetsAndWidgetTypes()
    {
        await using var context = _database.CreateContext();

        var widgets = await context.Widgets.OrderBy(w => w.Id).ToListAsync();
        var types = await context.WidgetTypes.OrderBy(t => t.Id).Select(t => t.Name).ToListAsync();

        Assert.Equal(["Weather", "Custom", "Empty"], widgets.Select(w => w.Label));
        Assert.Equal(["cloud", "box", "box"], widgets.Select(w => w.Icon));
        Assert.Equal(["Empty", "Custom", "Weather"], types);
    }

    [Fact]
    public async Task Migrations_DoNotSeedWeatherData()
    {
        await using var context = _database.CreateContext();

        Assert.Empty(await context.WeatherData.ToListAsync());
    }

    [Fact]
    public void Model_HasNoPendingChangesComparedToTheMigrations()
    {
        using var context = _database.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }
}
