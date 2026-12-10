using System.Text.Json;

namespace VAES.Core.Persistence;

public class ComponentSaveData
{
    public string Type { get; set; } 
    public JsonElement Data { get; set; }
}