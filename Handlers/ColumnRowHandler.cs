using Gridly.Commands;
using Gridly.Data;
using Gridly.Entities;
using Gridly.Extension;
using Gridly.Factories;
using Gridly.Models;
using Gridly.Querys;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Gridly.Handlers;
public class ColumnRowHandler(
    GridlyDbContext dbContext):
    IRequestHandler<GetAllRowColumnsQuery, IResult>,
    IRequestHandler<BatchSaveColumnRowCommands, IResult>
{
    public async Task<IResult> Handle(GetAllRowColumnsQuery query, CancellationToken cancellationToken)
    {
        var storedRowColumns = await dbContext.RowColumns
            .AsNoTracking()
            .GetRowsAndConnectedCards()
            .OrderBy(row => row.RowPosition)
            .ToListAsync(cancellationToken);

        var rows = ColumnRowFactory.CreateMany(storedRowColumns).ToList();

        return rows.Any() ? Results.Ok(rows) : Results.NoContent();
    }

    public async Task<IResult> Handle(BatchSaveColumnRowCommands commands, CancellationToken cancellationToken)
    {
        var existingRows = await dbContext.RowColumns
            .ToDictionaryAsync(row => row.Id, cancellationToken);
        var existingCards = await dbContext.Cards
            .WithSettingsAndIcons()
            .ToDictionaryAsync(card => card.Id, cancellationToken);

        var keptRowIds = new HashSet<int>();
        var keptCardIds = new HashSet<int>();

        foreach (var command in commands)
        {
            var cards = command.Cards?.ToList() ?? [];
            if (cards.Count == 0) continue;

            if (!existingRows.TryGetValue(command.Id, out var rowEntity))
            {
                rowEntity = ColumnRowFactory.Create(command);
                rowEntity.Id = 0;
                dbContext.RowColumns.Add(rowEntity);
            }

            keptRowIds.Add(rowEntity.Id);
            rowEntity.RowPosition = command.RowPosition;
            rowEntity.RowWidth = command.RowWidth;
            rowEntity.Cards ??= [];

            foreach (var card in cards)
            {
                // Unknown ids (e.g. a card removed in another tab) are stored as new cards
                // instead of being treated as an update of a row that no longer exists.
                if (!existingCards.TryGetValue(card.Id, out var cardEntity) || !keptCardIds.Add(card.Id))
                {
                    var newCard = CardFactory.Create(card);
                    newCard.Id = 0;
                    rowEntity.Cards.Add(newCard);
                    continue;
                }

                UpdateCard(cardEntity, card);

                if (!rowEntity.Cards.Contains(cardEntity))
                    rowEntity.Cards.Add(cardEntity);
            }
        }

        dbContext.ChangeTracker.DetectChanges();

        var cardsToDelete = existingCards
            .Where(card => !keptCardIds.Contains(card.Key))
            .Select(card => card.Value)
            .ToList();

        if (cardsToDelete.Count > 0)
            await RemoveCards(cardsToDelete, cancellationToken);

        dbContext.RowColumns.RemoveRange(existingRows.Values
            .Where(row => !keptRowIds.Contains(row.Id)));

        await dbContext.SaveChangesAsync(cancellationToken);
        return Results.Ok();
    }

    private void UpdateCard(CardEntity entity, CardModel card)
    {
        entity.IndexPosition = card.IndexPosition;
        entity.Name = card.Name;
        entity.Url = card.Url;
        entity.Type = card.Type;
        entity.IconUrl = card.IconUrl;

        var settings = CardFactory.CreateSettings(card.Settings);
        if (entity.Settings is null)
        {
            entity.Settings = settings;
        }
        else
        {
            entity.Settings.Width = settings.Width;
            entity.Settings.Height = settings.Height;
            entity.Settings.TitleHidden = settings.TitleHidden;
            entity.Settings.ImageHidden = settings.ImageHidden;
        }

        UpdateIcon(entity, card.IconData);
    }

    private void UpdateIcon(CardEntity entity, IconModel? iconData)
    {
        if (iconData is null)
        {
            if (entity.IconsConnected is null) return;

            RemoveIconLink(entity.IconsConnected);
            entity.IconsConnected = null;
            return;
        }

        var icon = IconFactory.Create(iconData);
        if (entity.IconsConnected?.Icon is { } existingIcon)
        {
            existingIcon.Name = icon.Name;
            existingIcon.Type = icon.Type;
            existingIcon.Base64Data = icon.Base64Data;
            existingIcon.MaterialIcon = icon.MaterialIcon;
            return;
        }

        if (entity.IconsConnected is null)
            entity.IconsConnected = new IconsConnectedEntity { Icon = icon };
        else
            entity.IconsConnected.Icon = icon;
    }

    private async Task RemoveCards(List<CardEntity> cards, CancellationToken cancellationToken)
    {
        var cardIds = cards.Select(card => card.Id).ToList();

        var weatherLinks = await dbContext.WeatherDataConnections
            .Where(link => cardIds.Contains(link.CardId))
            .ToListAsync(cancellationToken);
        dbContext.WeatherDataConnections.RemoveRange(weatherLinks);

        foreach (var card in cards)
        {
            if (card.IconsConnected is not null)
                RemoveIconLink(card.IconsConnected);
            if (card.Settings is not null)
                dbContext.Settings.Remove(card.Settings);
            dbContext.Cards.Remove(card);
        }
    }

    // Every card gets its own icon row, so the icon is removed together with its link.
    private void RemoveIconLink(IconsConnectedEntity link)
    {
        if (link.Icon is not null)
            dbContext.Icons.Remove(link.Icon);
        dbContext.IconsConnected.Remove(link);
    }
}
