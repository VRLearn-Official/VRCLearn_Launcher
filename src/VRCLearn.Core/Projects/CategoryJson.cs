using System.Text.Json;
using System.Text.Json.Serialization;

namespace VRCLearn.Core.Projects;

// 只跳过类型不符的分类字段或元素，避免整个设置文件被当作损坏文件处理。
internal sealed class CategoryNamesConverter : JsonConverter<List<string>>
{
    internal static List<string> ReadNames(JsonElement value) =>
        value.ValueKind == JsonValueKind.Array
            ? [.. value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!)]
            : [];

    public override List<string> Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        ReadNames(JsonElement.ParseValue(ref reader));

    public override void Write(Utf8JsonWriter writer, List<string> value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}

internal sealed class CategoryAssignmentsConverter : JsonConverter<Dictionary<string, List<string>>>
{
    public override Dictionary<string, List<string>> Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        var assignments = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var value = JsonElement.ParseValue(ref reader);
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
            {
                var names = CategoryNamesConverter.ReadNames(property.Value);
                if (assignments.TryGetValue(property.Name, out var existing))
                {
                    existing.AddRange(names);
                }
                else
                {
                    assignments[property.Name] = names;
                }
            }
        }

        return assignments;
    }

    public override void Write(Utf8JsonWriter writer, Dictionary<string, List<string>> value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}

internal sealed class CategoryFilterConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return reader.GetString()!;
        }

        reader.Skip();
        return "";
    }

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}
