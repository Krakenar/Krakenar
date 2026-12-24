using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization.Commands;
using Krakenar.Core.Localization.Queries;
using Moq;

namespace Krakenar.Core.Localization;

[Trait(Traits.Category, Categories.Unit)]
public class LanguageServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly LanguageService _service;

  public LanguageServiceTests()
  {
    _service = new LanguageService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceLanguageCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceLanguagePayload payload = new("fr-CA");
    Guid id = Guid.NewGuid();
    CreateOrReplaceLanguageResult expected = new(new LanguageDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceLanguageCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceLanguageResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteLanguageCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    LanguageDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteLanguageCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    LanguageDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadLanguageQuery.")]
  public async Task Given_Criteria_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    LanguageDto expected = new() { Id = id };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadLanguageQuery>(q => q.Id == id && q.Locale == "fr-CA" && q.IsDefault), default))
      .ReturnsAsync(expected);

    LanguageDto? result = await _service.ReadAsync(id, "fr-CA", isDefault: true, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchLanguagesQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchLanguagesPayload payload = new();
    SearchResults<LanguageDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchLanguagesQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<LanguageDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SetDefaultAsync: it should execute SetDefaultLanguageCommand.")]
  public async Task Given_Id_When_SetDefaultAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    LanguageDto expected = new() { Id = id, IsDefault = true };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SetDefaultLanguageCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    LanguageDto result = await _service.SetDefaultAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateTranslationsAsync: it should execute UpdateLanguageTranslationsCommand.")]
  public async Task Given_IdAndPayload_When_UpdateTranslationsAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateLanguageTranslationsPayload payload = new();
    LanguageDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateLanguageTranslationsCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    LanguageDto result = await _service.UpdateTranslationsAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
