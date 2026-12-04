using System.Text.Json;
using CAR.Application.Common.Abstractions;

namespace CAR.Infrastructure.Common;

public sealed class SystemTextJsonSerializer : IJsonSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
    };

    public string Serialize<T>(T value)
    {
        return JsonSerializer.Serialize(value, Options);
    }
}
