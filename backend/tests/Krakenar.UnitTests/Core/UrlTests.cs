using FluentValidation;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class UrlTests
{
  [Fact(DisplayName = "It should trim the value and keep it as an absolute URI.")]
  public void Given_PaddedHttpsUrl_When_ctor_Then_Trimmed()
  {
    Url url = new("  https://example.com/a.png  ");
    Url same = Url.TryCreate("https://example.com/a.png")!;
    Url fromUri = new(new Uri("https://example.com/a.png"));

    Assert.Equal("https://example.com/a.png", url.Value);
    Assert.Equal("https://example.com/a.png", url.Uri.AbsoluteUri);
    Assert.Equal(url, same);
    Assert.Equal(url, fromUri);
    Assert.Equal(url.GetHashCode(), same.GetHashCode());
    Assert.Equal(url.Value, url.ToString());
    Assert.False(url.Equals(url.Value));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(Url.TryCreate(value));
  }

  [Theory(DisplayName = "It should reject a value that is not an absolute http(s) URL.")]
  [InlineData("ftp://example.com/file")]
  [InlineData("/relative")]
  public void Given_Invalid_When_ctor_Then_ValidationException(string value)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Url(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "UrlValidator");
  }

  [Fact(DisplayName = "It should reject a URL longer than the identifier maximum.")]
  public void Given_LongUrl_When_ctor_Then_ValidationException()
  {
    string value = "https://example.com/" + new string('a', Identifier.MaximumLength);
    Assert.True(value.Length < Url.MaximumLength);

    ValidationException exception = Assert.Throws<ValidationException>(() => new Url(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}
