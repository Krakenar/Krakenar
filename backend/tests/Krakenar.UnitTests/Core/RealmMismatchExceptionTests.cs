namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class RealmMismatchExceptionTests
{
  [Fact(DisplayName = "It should store the expected realm, the attempted realm and the parameter name.")]
  public void Given_Arguments_When_ctor_Then_Exception()
  {
    RealmMismatchException exception = new(expectedId: 1, attemptedId: 2, paramName: "role");

    Assert.Equal("The realm was not expected.", exception.Message);
    Assert.Equal(1, exception.Data["ExpectedId"]);
    Assert.Equal(2, exception.Data["AttemptedId"]);
    Assert.Equal("role", exception.Data["ParamName"]);
  }

  [Fact(DisplayName = "It should accept null realm identifiers.")]
  public void Given_NullIds_When_ctor_Then_NullStored()
  {
    RealmMismatchException exception = new(expectedId: null, attemptedId: null, paramName: "entity");

    Assert.Null(exception.Data["ExpectedId"]);
    Assert.Null(exception.Data["AttemptedId"]);
    Assert.Equal("entity", exception.Data["ParamName"]);
  }
}
