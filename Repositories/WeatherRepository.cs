using Gridly.Data;
using Gridly.Dtos;
using Gridly.Entities;
using Gridly.Factories;
using Gridly.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Gridly.Repositories;

public class WeatherRepository(GridlyDbContext dbContext) : IWeatherRepository
{
    public async Task<WeatherDataModel?> Get(string address)
    {
        var entity = await dbContext.WeatherData.AsNoTracking()
            .SingleOrDefaultAsync(w => w.Address == address);
        return entity is null ? null : WeatherDataFactory.Create(entity);
    }

    public async Task<IEnumerable<StoredWeatherDataDto>?> GetStoredWeatherData()
    {
        var query =
            from wc in dbContext.WeatherDataConnections.AsNoTracking()
            join w in dbContext.WeatherData.AsNoTracking() on wc.WeatherId equals w.Id
            select new StoredWeatherDataDto
            {
                Id = w.Id,
                CardId = wc.CardId,
                Address = w.Address,
                Timezone = w.Timezone,
                Description = w.Description,
                Temp = w.Temp,
                FeelsLike = w.FeelsLike,
                Humidity = w.Humidity,
                WindSpeed = w.WindSpeed,
                WindDir = w.WindDir,
                FetchedAt = w.FetchedAt,
            };
        return await query.ToListAsync();
    }

    public async Task<WeatherDataModel> Upsert(WeatherDataModel weather)
    {
        var entity = await dbContext.WeatherData
            .SingleOrDefaultAsync(w => w.Address == weather.Address);

        if (entity is null)
        {
            entity = new WeatherDataEntity
            {
                Address = weather.Address,
                Timezone = weather.Timezone,
                Description = weather.Description,
            };
            dbContext.WeatherData.Add(entity);
        }

        entity.Timezone = weather.Timezone;
        entity.Description = weather.Description;
        entity.Temp = weather.Temp;
        entity.FeelsLike = weather.FeelsLike;
        entity.Humidity = weather.Humidity;
        entity.WindSpeed = weather.WindSpeed;
        entity.WindDir = weather.WindDir;
        entity.FetchedAt = weather.FetchedAt;

        await dbContext.SaveChangesAsync();
        return WeatherDataFactory.Create(entity);
    }
}
