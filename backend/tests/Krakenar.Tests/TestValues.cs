using Krakenar.Core;

namespace Krakenar;

public static class TestValues
{
  public static UniqueName UniqueName(string value) => new(new FakeUniqueNameSettings(), value);
}
