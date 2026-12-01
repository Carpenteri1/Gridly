using Gridly.Enums;
using Gridly.Models;
using Gridly.Querys;
using Gridly.Repositories.Interfaces;
using MediatR;

namespace Gridly.Handlers;

public class LocalProvidersHandler(ILocalProvidersRepository localProvidersRepository):
    IRequestHandler<GetLocalProviderKeyStatusQuery, IResult>
{
    public async Task<IResult> Handle(GetLocalProviderKeyStatusQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.Provider)) return Results.BadRequest();
        
        var storedKey = await localProvidersRepository.Get(query.Provider);
        if (storedKey is null) return Results.Ok(new ProviderKeyStatusModel { Exists = false, KeyStatus = ProvidersKeyStatusEnum.Unknown });

        // Reading the local status must not change it; only a remote check or provider call does that.
        var status = Enum.TryParse<ProvidersKeyStatusEnum>(storedKey.Status, out var parsed)
            ? parsed
            : ProvidersKeyStatusEnum.Unknown;

        return Results.Ok(new ProviderKeyStatusModel { Exists = true, KeyStatus = status });
    }
}
