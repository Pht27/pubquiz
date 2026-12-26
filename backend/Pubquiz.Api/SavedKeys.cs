using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pubquiz.Api;

/// <summary>A key that is saved as text, also as the name of a JSON property.</summary>
public interface ISavedKey<T>
{
    static abstract T Parse(string text);
}

/// <summary>
/// A question of a quiz, saved as "category/key". Uses <see cref="Question.Key"/> and not the position,
/// which changes when questions are added or reordered.
/// </summary>
[JsonConverter(typeof(SavedKeyConverter<QuestionId>))]
public readonly record struct QuestionId(string CategoryId, string Key) : ISavedKey<QuestionId>
{
    public override string ToString() => $"{CategoryId}/{Key}";

    public static QuestionId Parse(string text) =>
        text.Split('/') is [var categoryId, var key] ? new(categoryId, key) : throw new JsonException($"\"{text}\" is not a question");
}

/// <summary>A team's answer to a question, saved as "category/key/team".</summary>
[JsonConverter(typeof(SavedKeyConverter<AnswerId>))]
public readonly record struct AnswerId(QuestionId Question, string TeamId) : ISavedKey<AnswerId>
{
    public override string ToString() => $"{Question}/{TeamId}";

    public static AnswerId Parse(string text) =>
        text.Split('/') is [var categoryId, var key, var teamId] ? new(new(categoryId, key), teamId) : throw new JsonException($"\"{text}\" is not an answer");
}

public class SavedKeyConverter<T> : JsonConverter<T> where T : struct, ISavedKey<T>
{
    public override T Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => T.Parse(reader.GetString() ?? "");
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
    public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => T.Parse(reader.GetString() ?? "");
    public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WritePropertyName(value.ToString()!);
}
