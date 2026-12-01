using Gridly.Entities;
using Gridly.Factories;
using Gridly.Models;

namespace Gridly.Tests.Factories;

public class CardFactoryTests
{
    [Fact]
    public void Create_FromEntity_MapsCardIconAndSettings()
    {
        var entity = new CardEntity
        {
            Id = 8,
            IndexPosition = 3,
            RowColumnId = 1,
            Name = "Docs",
            Url = "https://example.test",
            Type = "Custom",
            IconUrl = "/icons/docs.svg",
            Settings = new SettingsEntity { Id = 13, CardId = 8, Width = 500, Height = 300, TitleHidden = true, ImageHidden = null },
            IconsConnected = new IconsConnectedEntity
            {
                Icon = new IconEntity { Id = 21, Name = "grid", Type = "svg", Base64Data = "Zm9v", MaterialIcon = "dashboard" }
            }
        };

        var result = CardFactory.Create(entity);

        Assert.Equal(8, result.Id);
        Assert.Equal(3, result.IndexPosition);
        Assert.Equal(1, result.RowColumnId);
        Assert.Equal("Docs", result.Name);
        Assert.Equal("https://example.test", result.Url);
        Assert.Equal("Custom", result.Type);
        Assert.Equal("/icons/docs.svg", result.IconUrl);

        Assert.NotNull(result.Settings);
        Assert.Equal(13, result.Settings.Id);
        Assert.Equal(500, result.Settings.Width);
        Assert.Equal(300, result.Settings.Height);
        Assert.True(result.Settings.TitleHidden);
        Assert.False(result.Settings.ImageHidden);

        Assert.NotNull(result.IconData);
        Assert.Equal(21, result.IconData.Id);
        Assert.Equal("grid", result.IconData.Name);
        Assert.Equal("dashboard", result.IconData.MaterialIcon);
    }

    [Fact]
    public void Create_FromEntity_WithoutSettingsOrIcon_LeavesThemNull()
    {
        var result = CardFactory.Create(new CardEntity { Id = 1 });

        Assert.Null(result.Settings);
        Assert.Null(result.IconData);
    }

    [Fact]
    public void Create_FromModel_MapsFieldsIconAndSettings()
    {
        var model = new CardModel
        {
            Id = 4,
            IndexPosition = 2,
            Name = "Router",
            Url = "http://router.local",
            Type = "Custom",
            IconData = new IconModel { Name = "wifi", Type = "material", Base64Data = "", MaterialIcon = "wifi" },
            Settings = new SettingsModel { Width = 300, Height = 200, TitleHidden = true, ImageHidden = true }
        };

        var result = CardFactory.Create(model);

        Assert.Equal(4, result.Id);
        Assert.Equal("Router", result.Name);
        Assert.Equal("http://router.local", result.Url);
        Assert.NotNull(result.Settings);
        Assert.Equal(300, result.Settings.Width);
        Assert.Equal(200, result.Settings.Height);
        Assert.True(result.Settings.TitleHidden);
        Assert.True(result.Settings.ImageHidden);
        Assert.Equal("wifi", result.IconsConnected?.Icon?.MaterialIcon);
    }

    [Fact]
    public void Create_FromModel_WithoutSettingsOrIcon_UsesDefaultSizeAndNoIcon()
    {
        var result = CardFactory.Create(new CardModel { Name = "Bare" });

        Assert.NotNull(result.Settings);
        Assert.Equal(CardFactory.DefaultWidth, result.Settings.Width);
        Assert.Equal(CardFactory.DefaultHeight, result.Settings.Height);
        Assert.False(result.Settings.TitleHidden);
        Assert.False(result.Settings.ImageHidden);
        Assert.Null(result.IconsConnected);
    }

    [Fact]
    public void CreateSettings_WithZeroSize_FallsBackToDefaultSize()
    {
        var result = CardFactory.CreateSettings(new SettingsModel { Width = 0, Height = 0 });

        Assert.Equal(CardFactory.DefaultWidth, result.Width);
        Assert.Equal(CardFactory.DefaultHeight, result.Height);
    }
}
