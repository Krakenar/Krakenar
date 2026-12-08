namespace Krakenar.Core;

public sealed record Change<T>(T? Old, T? New);
