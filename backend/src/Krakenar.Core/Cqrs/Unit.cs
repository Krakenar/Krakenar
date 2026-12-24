using System.Diagnostics.CodeAnalysis;

namespace Krakenar.Core.Cqrs;

public readonly struct Unit
{
  public static readonly Unit Value = new();

  public static Task<Unit> CompletedTask => Task.FromResult(Value);

  public static bool operator ==(Unit left, Unit right) => left.Equals(right);
  public static bool operator !=(Unit left, Unit right) => !(left == right);

  public override bool Equals([NotNullWhen(true)] object? obj) => obj is Unit;
  public override int GetHashCode() => 0;
  public override string ToString() => "()";
}
