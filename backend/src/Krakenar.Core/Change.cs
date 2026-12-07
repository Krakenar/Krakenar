namespace Krakenar.Core;

public record Change<T>(T? Old, T? New);
