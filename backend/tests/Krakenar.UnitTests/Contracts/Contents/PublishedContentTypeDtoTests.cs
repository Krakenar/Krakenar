using Krakenar.Contracts.Contents;

namespace Krakenar.Contracts.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class PublishedContentTypeDtoTests
{
  [Fact(DisplayName = "Equals: it should compare published content types by identifier.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    Guid id = Guid.NewGuid();
    PublishedContentTypeDto left = new() { Id = id, UniqueName = "page" };
    PublishedContentTypeDto right = new() { Id = id, UniqueName = "article" };

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Equal(id.GetHashCode(), left.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should distinguish published content types with different identifiers.")]
  public void Given_DifferentId_When_Equals_Then_False()
  {
    PublishedContentTypeDto left = new() { Id = Guid.NewGuid() };
    PublishedContentTypeDto right = new() { Id = Guid.NewGuid() };

    Assert.False(left.Equals(right));
  }

  [Fact(DisplayName = "Equals: it should return false for null and other types.")]
  public void Given_OtherObject_When_Equals_Then_False()
  {
    PublishedContentTypeDto contentType = new() { Id = Guid.NewGuid() };

    Assert.False(contentType.Equals(null));
    Assert.False(contentType.Equals("page"));
    Assert.False(contentType.Equals(new ContentTypeDto { Id = contentType.Id }));
  }

  [Fact(DisplayName = "ToString: it should use the display name when present.")]
  public void Given_DisplayName_When_ToString_Then_DisplayNameUsed()
  {
    Guid id = Guid.NewGuid();
    PublishedContentTypeDto contentType = new()
    {
      Id = id,
      UniqueName = "page",
      DisplayName = "Page"
    };

    Assert.Contains("Page", contentType.ToString());
    Assert.Contains($"Id={id}", contentType.ToString());
  }

  [Fact(DisplayName = "ToString: it should fall back to the unique name when the display name is missing.")]
  public void Given_NoDisplayName_When_ToString_Then_UniqueNameUsed()
  {
    PublishedContentTypeDto contentType = new() { UniqueName = "page" };

    Assert.StartsWith("page |", contentType.ToString());
  }
}
