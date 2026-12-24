using Krakenar.Contracts.Fields;

namespace Krakenar.Contracts.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class PublishedFieldDefinitionDtoTests
{
  [Fact(DisplayName = "Equals: it should compare published field definitions by identifier.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    Guid id = Guid.NewGuid();
    PublishedFieldDefinitionDto left = new() { Id = id, UniqueName = "title" };
    PublishedFieldDefinitionDto right = new() { Id = id, UniqueName = "slug" };

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Equal(id.GetHashCode(), left.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should distinguish published field definitions with different identifiers.")]
  public void Given_DifferentId_When_Equals_Then_False()
  {
    PublishedFieldDefinitionDto left = new() { Id = Guid.NewGuid() };
    PublishedFieldDefinitionDto right = new() { Id = Guid.NewGuid() };

    Assert.False(left.Equals(right));
  }

  [Fact(DisplayName = "Equals: it should return false for null and other types.")]
  public void Given_OtherObject_When_Equals_Then_False()
  {
    PublishedFieldDefinitionDto field = new() { Id = Guid.NewGuid() };

    Assert.False(field.Equals(null));
    Assert.False(field.Equals("title"));
    Assert.False(field.Equals(new FieldDefinitionDto { Id = field.Id }));
  }

  [Fact(DisplayName = "ToString: it should use the display name when present.")]
  public void Given_DisplayName_When_ToString_Then_DisplayNameUsed()
  {
    Guid id = Guid.NewGuid();
    PublishedFieldDefinitionDto field = new()
    {
      Id = id,
      UniqueName = "title",
      DisplayName = "Title"
    };

    Assert.Contains("Title", field.ToString());
    Assert.Contains($"Id={id}", field.ToString());
  }

  [Fact(DisplayName = "ToString: it should fall back to the unique name when the display name is missing.")]
  public void Given_NoDisplayName_When_ToString_Then_UniqueNameUsed()
  {
    PublishedFieldDefinitionDto field = new() { UniqueName = "title" };

    Assert.StartsWith("title |", field.ToString());
  }

  [Fact(DisplayName = "ctor: it should use an empty field type by default.")]
  public void Given_DefaultConstructor_When_Constructed_Then_EmptyFieldType()
  {
    PublishedFieldDefinitionDto field = new();

    Assert.Equal(Guid.Empty, field.Id);
    Assert.Equal(0, field.Order);
    Assert.Equal(Guid.Empty, field.FieldType.Id);
    Assert.Equal(string.Empty, field.UniqueName);
    Assert.False(field.IsInvariant);
    Assert.False(field.IsRequired);
    Assert.False(field.IsIndexed);
    Assert.False(field.IsUnique);
  }
}
