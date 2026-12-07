using Krakenar.Core;

namespace Krakenar;

public static class TestValues
{
  public static UniqueName UniqueName(string value) => new(new FakeUniqueNameSettings(), value);

  public static CustomIdentifier CustomIdentifier(string key, string value) => new(new Identifier(key), value);
}
