using Bogus;
using Krakenar.Contracts.Search;
using ValidationResult = FluentValidation.Results.ValidationResult;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class TextSearchValidatorTests
{
  private readonly Faker _faker = new();
  private readonly TextSearchValidator _validator = new();

  [Fact(DisplayName = "It should accept a text search without terms.")]
  public void Given_Empty_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new TextSearch()).IsValid);
    Assert.True(_validator.Validate(new TextSearch([_faker.Random.String2(8)], SearchMode.Any)).IsValid);
  }

  [Fact(DisplayName = "It should reject more than the maximum number of terms.")]
  public void Given_TooManyTerms_When_Validate_Then_TermsValidator()
  {
    List<string> terms = [];
    for (int i = 0; i <= TextSearchValidator.MaximumCount; i++)
    {
      terms.Add(_faker.Random.String2(TextSearchValidator.MinimumLength));
    }

    AssertError(new TextSearch(terms), "TermsValidator", "Terms");
  }

  [Theory(DisplayName = "It should reject a term that is empty or white space.")]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_EmptyTerm_When_Validate_Then_NotEmptyValidator(string term)
  {
    AssertError(new TextSearch([term]), "NotEmptyValidator", "Terms[0]");
  }

  [Theory(DisplayName = "It should reject a term with an incomplete escape sequence.")]
  [InlineData(@"\")]
  [InlineData(@"abc\")]
  public void Given_InvalidEscape_When_Validate_Then_TermSyntaxValidator(string term)
  {
    ValidationResult result = _validator.Validate(new TextSearch([term]));

    Assert.Contains(result.Errors, error => error.ErrorCode == "TermSyntaxValidator" && error.PropertyName == "Terms[0]");
    Assert.DoesNotContain(result.Errors, error => error.ErrorCode == "MinimumTermLengthValidator");
  }

  [Theory(DisplayName = "It should reject a term that does not contain enough searchable characters.")]
  [InlineData("a")]
  [InlineData("*")]
  [InlineData("a*")]
  [InlineData("^a")]
  [InlineData("a$")]
  [InlineData("^^")]
  [InlineData("$$")]
  [InlineData("^$")]
  [InlineData("??")]
  [InlineData(@"\*")]
  [InlineData(@"\\")]
  public void Given_ShortTerm_When_Validate_Then_MinimumTermLengthValidator(string term)
  {
    AssertError(new TextSearch([term]), "MinimumTermLengthValidator", "Terms[0]");
  }

  [Theory(DisplayName = "It should accept a term that contains enough searchable characters.")]
  [InlineData("ab")]
  [InlineData("ab*")]
  [InlineData("a?b")]
  [InlineData("a$b")]
  [InlineData("a^")]
  [InlineData("$a")]
  [InlineData(@"\*a")]
  [InlineData(@"a\\")]
  [InlineData(@"a\b")]
  public void Given_SearchableTerm_When_Validate_Then_Valid(string term)
  {
    Assert.True(_validator.Validate(new TextSearch([term, _faker.Random.String2(4)])).IsValid);
  }

  [Fact(DisplayName = "It should reject a term that is longer than the maximum length.")]
  public void Given_LongTerm_When_Validate_Then_MaximumLengthValidator()
  {
    string term = _faker.Random.String2(TextSearchValidator.MaximumLength + 1);
    AssertError(new TextSearch([term]), "MaximumLengthValidator", "Terms[0]");
  }

  [Fact(DisplayName = "It should reject a search mode that is not defined.")]
  public void Given_InvalidMode_When_Validate_Then_EnumValidator()
  {
    TextSearch search = new([_faker.Random.String2(4)])
    {
      Mode = (SearchMode)(-1)
    };

    AssertError(search, "EnumValidator", "Mode");
  }

  [Fact(DisplayName = "It should accept the maximum number of terms and a term at the maximum length.")]
  public void Given_MaximumBoundaries_When_Validate_Then_Valid()
  {
    List<string> terms = [];
    for (int index = 0; index < TextSearchValidator.MaximumCount; index++)
    {
      terms.Add(_faker.Random.String2(TextSearchValidator.MinimumLength));
    }

    Assert.True(_validator.Validate(new TextSearch(terms)).IsValid);
    Assert.True(_validator.Validate(new TextSearch([_faker.Random.String2(TextSearchValidator.MaximumLength)])).IsValid);
  }

  [Fact(DisplayName = "It should ignore wildcards when measuring a term that is otherwise at the maximum length.")]
  public void Given_OnlyWildcards_When_Validate_Then_MinimumTermLengthValidator()
  {
    AssertError(new TextSearch([new string('*', TextSearchValidator.MaximumLength)]), "MinimumTermLengthValidator", "Terms[0]");
  }

  [Fact(DisplayName = "It should report the invalid term by its index.")]
  public void Given_SecondTermTooShort_When_Validate_Then_SecondTermInvalid()
  {
    ValidationResult result = _validator.Validate(new TextSearch([_faker.Random.String2(4), "a"]));

    Assert.Contains(result.Errors, error => error.ErrorCode == "MinimumTermLengthValidator" && error.PropertyName == "Terms[1]");
    Assert.DoesNotContain(result.Errors, error => error.PropertyName == "Terms[0]");
  }

  [Fact(DisplayName = "It should reject a null text search.")]
  public void Given_Null_When_Validate_Then_InvalidOperationException()
  {
    TextSearch search = null!;

    var exception = Assert.Throws<InvalidOperationException>(() => _validator.Validate(search));
    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  [Fact(DisplayName = "It should reject a null term.")]
  public void Given_NullTerm_When_Validate_Then_NotEmptyValidator()
  {
    AssertError(new TextSearch([null!]), "NotEmptyValidator", "Terms[0]");
  }

  private void AssertError(TextSearch search, string errorCode, string propertyName)
  {
    ValidationResult result = _validator.Validate(search);
    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, error => error.ErrorCode == errorCode && error.PropertyName == propertyName);
  }
}
