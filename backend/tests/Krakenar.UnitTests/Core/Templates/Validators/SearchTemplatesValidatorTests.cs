using FluentValidation.Results;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SearchTemplatesValidatorTests
{
  private readonly SearchTemplatesValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for valid ContentType, null/whitespace ContentType, and valid Sort.")]
  public void Given_ValidPayloads_When_Validate_Then_Valid()
  {
    SearchTemplatesPayload empty = new();
    SearchTemplatesPayload html = new()
    {
      ContentType = MediaTypeNames.Text.Html,
      Sort = [new SortOption<TemplateSort>(TemplateSort.UniqueName)]
    };
    SearchTemplatesPayload whitespace = new() { ContentType = "   " };

    Assert.True(_validator.Validate(empty).IsValid);
    Assert.True(_validator.Validate(html).IsValid);
    Assert.True(_validator.Validate(whitespace).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when ContentType is unsupported or Sort has duplicate fields.")]
  public void Given_InvalidContentTypeAndDuplicateSort_When_Validate_Then_Invalid()
  {
    SearchTemplatesPayload payload = new()
    {
      ContentType = "application/pdf",
      Sort =
      [
        new SortOption<TemplateSort>(TemplateSort.Subject),
        new SortOption<TemplateSort>(TemplateSort.Subject, SortDirection.Descending)
      ]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchTemplatesPayload.ContentType));
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SearchTemplatesPayload.Sort) && e.ErrorCode == "UniqueSortValidator");
  }
}
