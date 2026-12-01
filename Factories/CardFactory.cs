using Gridly.Entities;
using Gridly.Models;

namespace Gridly.Factories;

public static class CardFactory
{
    public const int DefaultWidth = 250;
    public const int DefaultHeight = 250;

    public static CardModel Create(CardEntity entity)
    {
        var icon = entity.IconsConnected?.Icon;

        return new CardModel
        {
            Id = entity.Id,
            IndexPosition = entity.IndexPosition,
            RowColumnId = entity.RowColumnId,
            Name = entity.Name,
            Url = entity.Url,
            Type = entity.Type,
            IconUrl = entity.IconUrl,
            Settings = entity.Settings is null
                ? null
                : new SettingsModel
                {
                    Id = entity.Settings.Id,
                    CardId = entity.Settings.CardId,
                    Width = entity.Settings.Width,
                    Height = entity.Settings.Height,
                    TitleHidden = entity.Settings.TitleHidden ?? false,
                    ImageHidden = entity.Settings.ImageHidden ?? false,
                },
            IconData = icon is null
                ? null
                : new IconModel
                {
                    Id = icon.Id,
                    Name = icon.Name!,
                    Type = icon.Type!,
                    Base64Data = icon.Base64Data!,
                    MaterialIcon = icon.MaterialIcon!,
                },
        };
    }

    public static CardEntity Create(CardModel card)
        => new()
        {
            Id = card.Id,
            IndexPosition = card.IndexPosition,
            RowColumnId = card.RowColumnId,
            Name = card.Name,
            Url = card.Url,
            Type = card.Type,
            IconUrl = card.IconUrl,
            IconsConnected = card.IconData is null
                ? null
                : new IconsConnectedEntity
                {
                    Icon = IconFactory.Create(card.IconData)
                },
            Settings = CreateSettings(card.Settings),
        };

    public static SettingsEntity CreateSettings(SettingsModel? settings)
        => new()
        {
            Width = settings?.Width > 0 ? settings.Width : DefaultWidth,
            Height = settings?.Height > 0 ? settings.Height : DefaultHeight,
            TitleHidden = settings?.TitleHidden ?? false,
            ImageHidden = settings?.ImageHidden ?? false,
        };
}
