using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Search;
using Moq;

namespace Krakenar.Core.Fields.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class FieldTypeQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<IFieldTypeQuerier> _fieldTypeQuerier = new();

  public FieldTypeQueryHandlerTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ReadFieldType: it should return the field type found by Id or UniqueName.")]
  public async Task Given_FoundFieldType_When_Read_Then_Returned()
  {
    Guid id = Guid.NewGuid();
    FieldTypeDto expected = new() { Id = id, UniqueName = "Skills" };
    _fieldTypeQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);
    _fieldTypeQuerier.Setup(x => x.ReadAsync("Skills", _cancellationToken)).ReturnsAsync(expected);

    ReadFieldTypeQueryHandler handler = new(_fieldTypeQuerier.Object);
    FieldTypeDto? result = await handler.HandleAsync(new ReadFieldTypeQuery(id, "Skills"), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadFieldType: it should throw TooManyResultsException when Id and UniqueName match different field types.")]
  public async Task Given_MultipleMatches_When_Read_Then_TooManyResultsException()
  {
    Guid id1 = Guid.NewGuid();
    Guid id2 = Guid.NewGuid();
    _fieldTypeQuerier.Setup(x => x.ReadAsync(id1, _cancellationToken)).ReturnsAsync(new FieldTypeDto { Id = id1 });
    _fieldTypeQuerier.Setup(x => x.ReadAsync("Other", _cancellationToken)).ReturnsAsync(new FieldTypeDto { Id = id2 });

    ReadFieldTypeQueryHandler handler = new(_fieldTypeQuerier.Object);

    await Assert.ThrowsAsync<TooManyResultsException<FieldTypeDto>>(
      () => handler.HandleAsync(new ReadFieldTypeQuery(id1, "Other"), _cancellationToken));
  }

  [Fact(DisplayName = "SearchFieldTypes: it should validate payload and return search results.")]
  public async Task Given_ValidPayload_When_Search_Then_ResultsReturned()
  {
    SearchFieldTypesPayload payload = new() { DataType = DataType.String };
    SearchResults<FieldTypeDto> expected = new([new FieldTypeDto { UniqueName = "Skills" }], 1);
    _fieldTypeQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchFieldTypesQueryHandler handler = new(_fieldTypeQuerier.Object);
    SearchResults<FieldTypeDto> result = await handler.HandleAsync(new SearchFieldTypesQuery(payload), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchFieldTypes: it should throw ValidationException when DataType is undefined.")]
  public async Task Given_InvalidDataType_When_Search_Then_ValidationException()
  {
    SearchFieldTypesPayload payload = new() { DataType = (DataType)(-1) };
    SearchFieldTypesQueryHandler handler = new(_fieldTypeQuerier.Object);

    await Assert.ThrowsAsync<ValidationException>(
      () => handler.HandleAsync(new SearchFieldTypesQuery(payload), _cancellationToken));
  }
}
