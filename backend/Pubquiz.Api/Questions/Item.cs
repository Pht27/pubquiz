using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pubquiz.Api;

/// <summary>
/// Something to match or group. <paramref name="Name"/> stays hidden until the reveal.
/// <paramref name="Alt"/> says what a picture like a logo shows, for places that only have text.
/// </summary>
[JsonConverter(typeof(ItemConverter))]
public record Item(string? Text = null, string[]? Images = null, string? Name = null, string? Alt = null);

/// <summary>Allows plain strings as a short form for items that only have text.</summary>
public class ItemConverter : JsonConverter<Item>
{
    private record Data(string? Text = null, string[]? Images = null, string? Name = null, string? Alt = null);

    public override Item Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String) return new Item(reader.GetString());
        var data = JsonSerializer.Deserialize<Data>(ref reader, options)!;
        return new Item(data.Text, data.Images, data.Name, data.Alt);
    }

    public override void Write(Utf8JsonWriter writer, Item value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, new Data(value.Text, value.Images, value.Name, value.Alt), options);
}

/// <summary>
/// Shuffles depending only on the content. Answers are stored as positions, so the order must survive a restart.
/// </summary>
public static class Shuffling
{
    public static string Key(Item item) => $"{item.Text}|{string.Join('|', item.Images ?? [])}";

    public static bool AreAllDifferent(Item[] items) => items.DistinctBy(Key).Count() == items.Length;

    public static Item[] Shuffle(Item[] items)
    {
        Random(string.Concat(items.Select(Key))).Shuffle(items);
        return items;
    }

    /// <summary>A random generator that always behaves the same for the same text.</summary>
    public static Random Random(string text) => new(text.Aggregate(17, (hash, c) => unchecked(hash * 31 + c)));
}
