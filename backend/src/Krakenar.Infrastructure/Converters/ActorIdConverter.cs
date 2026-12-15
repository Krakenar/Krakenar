using Krakenar.Core.Actors;

namespace Krakenar.Infrastructure.Converters;

public sealed class ActorIdConverter : JsonConverter<ActorId>
{
  public override ActorId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new ActorId(value);
  }

  public override void Write(Utf8JsonWriter writer, ActorId actorId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(actorId.Value);
  }
}
