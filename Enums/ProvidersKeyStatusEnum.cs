using System.Text.Json.Serialization;

namespace Gridly.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<ProvidersKeyStatusEnum>))]
public enum ProvidersKeyStatusEnum
{
    Unknown,
    Valid,
    Invalid,
}
