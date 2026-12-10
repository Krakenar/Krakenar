namespace Krakenar.EventSourcing;

public sealed class StreamId
{
  public const int MaximumLength = byte.MaxValue;

  public string Value { get; }

  public StreamId(string value)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(value);
    Value = value.Trim();
  }

  public StreamId(Guid value)
  {
    Value = StringHelper.ToBase64Url(value);
  }

  public static StreamId NewId() => new(Guid.NewGuid());

  public override bool Equals(object? obj) => obj is StreamId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
