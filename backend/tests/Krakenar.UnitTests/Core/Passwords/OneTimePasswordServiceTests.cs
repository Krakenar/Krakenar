using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords.Commands;
using Krakenar.Core.Passwords.Queries;
using Moq;

namespace Krakenar.Core.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class OneTimePasswordServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly OneTimePasswordService _service;

  public OneTimePasswordServiceTests()
  {
    _service = new OneTimePasswordService(_commandBus.Object, _queryBus.Object);
  }

  [Fact(DisplayName = "CreateAsync: it should execute CreateOneTimePasswordCommand.")]
  public async Task Given_Payload_When_CreateAsync_Then_CommandExecuted()
  {
    CreateOneTimePasswordPayload payload = new();
    OneTimePasswordDto expected = new();
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateOneTimePasswordCommand>(c => c.Payload == payload), cts.Token))
      .ReturnsAsync(expected);

    OneTimePasswordDto result = await _service.CreateAsync(payload, options.Object);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadOneTimePasswordQuery.")]
  public async Task Given_Id_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = Guid.NewGuid();
    OneTimePasswordDto expected = new() { Id = id };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadOneTimePasswordQuery>(q => q.Id == id), default))
      .ReturnsAsync(expected);

    OneTimePasswordDto? result = await _service.ReadAsync(id, options: null);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ValidateAsync: it should execute ValidateOneTimePasswordCommand.")]
  public async Task Given_IdAndPayload_When_ValidateAsync_Then_CommandExecuted()
  {
    Guid id = Guid.NewGuid();
    ValidateOneTimePasswordPayload payload = new("123456");
    OneTimePasswordDto expected = new() { Id = id };

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<ValidateOneTimePasswordCommand>(c => c.Id == id && c.Payload == payload), default))
      .ReturnsAsync(expected);

    OneTimePasswordDto result = await _service.ValidateAsync(id, payload, options: null);

    Assert.Same(expected, result);
  }
}
