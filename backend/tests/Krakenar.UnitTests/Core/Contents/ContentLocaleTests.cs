namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentLocaleTests
{
  [Fact(DisplayName = "ctor: it should create a locale with unique name only.")]
  public void Given_UniqueNameOnly_When_Constructed_Then_Created()
  {
    ContentLocale locale = new(TestValues.UniqueName("Home"));

    Assert.Equal("Home", locale.UniqueName.Value);
    Assert.Null(locale.DisplayName);
    Assert.Null(locale.Description);
  }

  [Fact(DisplayName = "ctor: it should create a locale with display name and description.")]
  public void Given_Profile_When_Constructed_Then_Created()
  {
    ContentLocale locale = new(
      TestValues.UniqueName("Home"),
      new DisplayName("Home Page"),
      new Description("The home page."));

    Assert.Equal("Home", locale.UniqueName.Value);
    Assert.Equal("Home Page", locale.DisplayName?.Value);
    Assert.Equal("The home page.", locale.Description?.Value);
  }

  [Fact(DisplayName = "Equals: it should compare locales by value.")]
  public void Given_SameValues_When_Equals_Then_True()
  {
    ContentLocale left = new(TestValues.UniqueName("Home"), new DisplayName("Home"));
    ContentLocale right = new(TestValues.UniqueName("Home"), new DisplayName("Home"));

    Assert.Equal(left, right);
    Assert.True(left == right);
  }

  [Fact(DisplayName = "Equals: it should differ when unique name differs.")]
  public void Given_DifferentUniqueName_When_Equals_Then_False()
  {
    ContentLocale left = new(TestValues.UniqueName("Home"));
    ContentLocale right = new(TestValues.UniqueName("About"));

    Assert.NotEqual(left, right);
  }

  [Fact(DisplayName = "Equals: it should differ when display name differs.")]
  public void Given_DifferentDisplayName_When_Equals_Then_False()
  {
    ContentLocale left = new(TestValues.UniqueName("Home"), new DisplayName("Home"));
    ContentLocale right = new(TestValues.UniqueName("Home"), new DisplayName("Homepage"));

    Assert.NotEqual(left, right);
  }
}
