using Krakenar.Contracts.Fields;

namespace Krakenar.Contracts.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class PublishedFieldTypeDtoTests
{
  [Fact(DisplayName = "Equals: it should compare published field types by identifier.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    Guid id = Guid.NewGuid();
    PublishedFieldTypeDto left = new() { Id = id, UniqueName = "string" };
    PublishedFieldTypeDto right = new() { Id = id, UniqueName = "boolean" };

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Equal(id.GetHashCode(), left.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should distinguish published field types with different identifiers.")]
  public void Given_DifferentId_When_Equals_Then_False()
  {
    PublishedFieldTypeDto left = new() { Id = Guid.NewGuid() };
    PublishedFieldTypeDto right = new() { Id = Guid.NewGuid() };

    Assert.False(left.Equals(right));
  }

  [Fact(DisplayName = "Equals: it should return false for null and other types.")]
  public void Given_OtherObject_When_Equals_Then_False()
  {
    PublishedFieldTypeDto fieldType = new() { Id = Guid.NewGuid() };

    Assert.False(fieldType.Equals(null));
    Assert.False(fieldType.Equals("string"));
    Assert.False(fieldType.Equals(new FieldTypeDto { Id = fieldType.Id }));
  }

  [Fact(DisplayName = "ToString: it should use the display name when present.")]
  public void Given_DisplayName_When_ToString_Then_DisplayNameUsed()
  {
    Guid id = Guid.NewGuid();
    PublishedFieldTypeDto fieldType = new()
    {
      Id = id,
      UniqueName = "string",
      DisplayName = "String"
    };

    Assert.Contains("String", fieldType.ToString());
    Assert.Contains($"Id={id}", fieldType.ToString());
  }

  [Fact(DisplayName = "ToString: it should fall back to the unique name when the display name is missing.")]
  public void Given_NoDisplayName_When_ToString_Then_UniqueNameUsed()
  {
    PublishedFieldTypeDto fieldType = new() { UniqueName = "string" };

    Assert.StartsWith("string |", fieldType.ToString());
  }

  [Fact(DisplayName = "ctor: it should leave settings unset by default.")]
  public void Given_DefaultConstructor_When_Constructed_Then_SettingsUnset()
  {
    PublishedFieldTypeDto fieldType = new();

    Assert.Equal(Guid.Empty, fieldType.Id);
    Assert.Equal(string.Empty, fieldType.UniqueName);
    Assert.Equal(DataType.Boolean, fieldType.DataType);
    Assert.Null(fieldType.Boolean);
    Assert.Null(fieldType.DateTime);
    Assert.Null(fieldType.Number);
    Assert.Null(fieldType.RelatedContent);
    Assert.Null(fieldType.RichText);
    Assert.Null(fieldType.Select);
    Assert.Null(fieldType.String);
    Assert.Null(fieldType.Tags);
  }
}
