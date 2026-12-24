using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Sessions.Commands;
using Krakenar.Core.Sessions.Queries;
using Moq;

namespace Krakenar.Core.Sessions;

[Trait(Traits.Category, Categories.Unit)]
public class SessionServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly SessionService _service;

  public SessionServiceTests()
  {
    _service = new SessionService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateAsync: it should execute CreateSessionCommand.")]
  public async Task Given_Payload_When_CreateAsync_Then_CommandExecuted()
  {
    CreateSessionPayload payload = new();
    SessionDto expected = new();
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateSessionCommand>(c => c.Payload == payload), cts.Token))
      .ReturnsAsync(expected);

    SessionDto result = await _service.CreateAsync(payload, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadSessionQuery.")]
  public async Task Given_Id_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    SessionDto expected = new() { Id = id };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadSessionQuery>(q => q.Id == id), default))
      .ReturnsAsync(expected);

    SessionDto? result = await _service.ReadAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "RenewAsync: it should execute RenewSessionCommand.")]
  public async Task Given_Payload_When_RenewAsync_Then_CommandExecuted()
  {
    RenewSessionPayload payload = new();
    SessionDto expected = new();

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<RenewSessionCommand>(c => c.Payload == payload), default))
      .ReturnsAsync(expected);

    SessionDto result = await _service.RenewAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchSessionsQuery.")]
  public async Task Given_Payload_When_SearchAsync_Then_QueryExecuted()
  {
    SearchSessionsPayload payload = new();
    SearchResults<SessionDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchSessionsQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<SessionDto> result = await _service.SearchAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SignInAsync: it should execute SignInSessionCommand.")]
  public async Task Given_Payload_When_SignInAsync_Then_CommandExecuted()
  {
    SignInSessionPayload payload = new();
    SessionDto expected = new();

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SignInSessionCommand>(c => c.Payload == payload), default))
      .ReturnsAsync(expected);

    SessionDto result = await _service.SignInAsync(payload, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SignOutAsync: it should execute SignOutSessionCommand.")]
  public async Task Given_Id_When_SignOutAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    SessionDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<SignOutSessionCommand>(c => c.Id == id), default))
      .ReturnsAsync(expected);

    SessionDto result = await _service.SignOutAsync(id, options: null);

    Assert.Same(expected, result);
  }
}
