using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Realms.Commands;
using Krakenar.Core.Realms.Queries;
using Moq;

namespace Krakenar.Core.Realms;

[Trait(Traits.Category, Categories.Unit)]
public class RealmServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly RealmService _service;

  public RealmServiceTests()
  {
    _service = new RealmService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateOrReplaceAsync: it should execute CreateOrReplaceRealmCommand.")]
  public async Task Given_Payload_When_CreateOrReplaceAsync_Then_CommandExecuted()
  {
    CreateOrReplaceRealmPayload payload = new() { UniqueSlug = "acme" };
    Guid id = Guid.NewGuid();
    CreateOrReplaceRealmResult expected = new(new RealmDto { Id = id }, Created: true);
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOrReplaceRealmCommand>(c => c.Payload == payload && c.Id == id), cts.Token))
      .ReturnsAsync(expected);

    CreateOrReplaceRealmResult result = await _service.CreateOrReplaceAsync(payload, id, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "DeleteAsync: it should execute DeleteRealmCommand.")]
  public async Task Given_Id_When_DeleteAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    RealmDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<DeleteRealmCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    RealmDto result = await _service.DeleteAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadRealmQuery.")]
  public async Task Given_IdAndSlug_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    RealmDto expected = new() { Id = id, UniqueSlug = "acme" };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadRealmQuery>(q => q.Id == id && q.UniqueSlug == "acme"), default))
      .ReturnsAsync(expected);

    RealmDto? result = await _service.ReadAsync(id, "acme", options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "RotateSigningKeyAsync: it should execute RotateRealmSigningKeyCommand.")]
  public async Task Given_Id_When_RotateSigningKeyAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    RealmDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<RotateRealmSigningKeyCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    RealmDto result = await _service.RotateSigningKeyAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchRealmsQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchRealmsPayload payload = new();
    SearchResults<RealmDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchRealmsQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<RealmDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "UpdateAsync: it should execute UpdateRealmCommand.")]
  public async Task Given_IdAndPayload_When_UpdateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    UpdateRealmPayload payload = new();
    RealmDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<UpdateRealmCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    RealmDto result = await _service.UpdateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
