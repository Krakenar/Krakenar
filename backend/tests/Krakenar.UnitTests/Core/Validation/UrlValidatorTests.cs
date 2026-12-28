using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class UrlValidatorTests
{
  private readonly ValidationContext<UrlValidatorTests> _context;
  private readonly UrlValidator<UrlValidatorTests> _validator = new();

  public UrlValidatorTests()
  {
    _context = new ValidationContext<UrlValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should list the accepted schemes.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_SchemesListed()
  {
    string template = _validator.GetDefaultMessageTemplate(errorCode: string.Empty);

    Assert.Contains("http", template);
    Assert.Contains("https", template);
    Assert.Equal(_validator.Schemes, ["http", "https"]);
  }

  [Theory(DisplayName = "IsValid: it should return false when the value is not an absolute http(s) URL.")]
  [InlineData("")]
  [InlineData("/relative")]
  [InlineData("ftp://example.com/file")]
  [InlineData("file:///etc/passwd")]
  [InlineData("javascript:alert(1)")]
  [InlineData("not a url")]
  public void Given_Invalid_When_IsValid_Then_FalseReturned(string value)
  {
    Assert.False(_validator.IsValid(_context, value));
  }

  [Theory(DisplayName = "IsValid: it should return true for an absolute http or https URL.")]
  [InlineData("http://example.com")]
  [InlineData("https://example.com/a.png")]
  [InlineData("HTTPS://example.com")]
  public void Given_Url_When_IsValid_Then_TrueReturned(string value)
  {
    Assert.True(_validator.IsValid(_context, value));
  }

  [Fact(DisplayName = "IsValid: it should accept a custom scheme supplied to the constructor.")]
  public void Given_CustomScheme_When_IsValid_Then_SchemeAccepted()
  {
    UrlValidator<UrlValidatorTests> validator = new(["FTP"]);

    Assert.True(validator.IsValid(_context, "ftp://example.com/file"));
    Assert.False(validator.IsValid(_context, "https://example.com"));
    Assert.Contains("ftp", validator.GetDefaultMessageTemplate(errorCode: string.Empty));
  }

  [Fact(DisplayName = "IsValid: it should reject a null value.")]
  public void Given_Null_When_IsValid_Then_FalseReturned()
  {
    Assert.False(_validator.IsValid(_context, null!));
  }
}
