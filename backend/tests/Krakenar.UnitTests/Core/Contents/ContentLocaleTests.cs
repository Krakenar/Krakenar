using Krakenar.Core.Fields;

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

  [Fact(DisplayName = "ctor: it should store field values by field definition id.")]
  public void Given_FieldValues_When_Constructed_Then_Stored()
  {
    Guid fieldId = Guid.NewGuid();
    FieldValue fieldValue = new("Hello");
    ContentLocale locale = new(
      TestValues.UniqueName("Home"),
      fieldValues: new Dictionary<Guid, FieldValue> { [fieldId] = fieldValue }.AsReadOnly());

    Assert.Equal(fieldValue, Assert.Single(locale.FieldValues).Value);
    Assert.Equal(fieldId, Assert.Single(locale.FieldValues).Key);
  }

  [Fact(DisplayName = "Equals: it should compare field values by key and value.")]
  public void Given_SameFieldValues_When_Equals_Then_True()
  {
    Guid fieldId = Guid.NewGuid();
    ContentLocale left = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [fieldId] = new("Hello")
    }.AsReadOnly());
    ContentLocale right = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [fieldId] = new("Hello")
    }.AsReadOnly());

    Assert.Equal(left, right);
  }

  [Fact(DisplayName = "Equals: it should differ when field values differ.")]
  public void Given_DifferentFieldValues_When_Equals_Then_False()
  {
    Guid fieldId = Guid.NewGuid();
    ContentLocale left = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [fieldId] = new("Hello")
    }.AsReadOnly());
    ContentLocale right = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [fieldId] = new("World")
    }.AsReadOnly());

    Assert.NotEqual(left, right);
  }
}
