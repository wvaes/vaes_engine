using System.Text.Json;

namespace VAES.Core.Persistence;

public class ComponentSaveData
{
    public string Type { get; set; } = string.Empty;
    public JsonElement Data { get; set; }
}