using Gridly.Constants;
using Gridly.Dtos;
using Gridly.Enums;
using Gridly.Handlers;
using Gridly.Models;
using Gridly.Querys;
using Gridly.Tests.Infrastructure;

namespace Gridly.Tests.Handlers;

public class LocalProvidersHandlerTests
{
    private static FakeLocalProvidersRepository MakeRepository(string? status) => new()
    {
        StoredKey = status is null
            ? null
            : new ProviderKeyDtoModel
            {
                Provider = EndpointStrings.VisualCrossingProvider,
                EncryptedKey = "protected:key",
                Status = status,
            }
    };

    private static Task<IResult> Handle(FakeLocalProvidersRepository repository, string provider = EndpointStrings.VisualCrossingProvider) =>
        new LocalProvidersHandler(repository)
            .Handle(new GetLocalProviderKeyStatusQuery { Provider = provider }, CancellationToken.None);

    [Theory]
    [InlineData(nameof(ProvidersKeyStatusEnum.Unknown), ProvidersKeyStatusEnum.Unknown)]
    [InlineData(nameof(ProvidersKeyStatusEnum.Valid), ProvidersKeyStatusEnum.Valid)]
    [InlineData(nameof(ProvidersKeyStatusEnum.Invalid), ProvidersKeyStatusEnum.Invalid)]
    [InlineData("garbage", ProvidersKeyStatusEnum.Unknown)]
    public async Task Handle_ReturnsTheStoredStatusWithoutChangingIt(string stored, ProvidersKeyStatusEnum expected)
    {
        var repository = MakeRepository(stored);

        var payload = ResultAssertions.AssertOk<ProviderKeyStatusModel>(await Handle(repository));

        Assert.True(payload.Exists);
        Assert.Equal(expected, payload.KeyStatus);
        Assert.Equal(0, repository.UpdateStatusCallCount);
    }

    [Fact]
    public async Task Handle_WhenNoKeyIsStored_ReturnsExistsFalse()
    {
        var payload = ResultAssertions.AssertOk<ProviderKeyStatusModel>(await Handle(MakeRepository(null)));

        Assert.False(payload.Exists);
        Assert.Equal(ProvidersKeyStatusEnum.Unknown, payload.KeyStatus);
    }

    [Fact]
    public async Task Handle_WhenProviderIsBlank_ReturnsBadRequest()
    {
        ResultAssertions.AssertStatusCode(await Handle(MakeRepository(null), " "), StatusCodes.Status400BadRequest);
    }

    [Fact]
    public void KeyStatus_IsSerializedAsAString()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(
            new ProviderKeyStatusModel { Exists = true, KeyStatus = ProvidersKeyStatusEnum.Valid });

        Assert.Contains("\"Valid\"", json);
    }
}
