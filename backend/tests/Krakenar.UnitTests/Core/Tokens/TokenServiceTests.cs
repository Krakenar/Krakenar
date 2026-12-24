using Krakenar.Contracts;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Tokens.Commands;
using Moq;

namespace Krakenar.Core.Tokens;

[Trait(Traits.Category, Categories.Unit)]
public class TokenServiceTests
{
  private readonly Mock<ICommandBus> _commandBus = new();
  private readonly TokenService _service;

  public TokenServiceTests()
  {
    _service = new TokenService(_commandBus.Object);
  }

  [Fact(DisplayName = "CreateAsync: it should execute CreateTokenCommand.")]
  public async Task Given_Payload_When_CreateAsync_Then_CommandExecuted()
  {
    CreateTokenPayload payload = new() { Subject = "user-1" };
    CreatedToken expected = new("jwt-token");
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<CreateTokenCommand>(c => c.Payload == payload), cts.Token))
      .ReturnsAsync(expected);

    CreatedToken result = await _service.CreateAsync(payload, options.Object);

    Assert.Same(expected, result);
    _commandBus.Verify(x => x.ExecuteAsync(It.Is<CreateTokenCommand>(c => c.Payload == payload), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ValidateAsync: it should execute ValidateTokenCommand.")]
  public async Task Given_Payload_When_ValidateAsync_Then_CommandExecuted()
  {
    ValidateTokenPayload payload = new("jwt-token");
    ValidatedToken expected = new() { Subject = "user-1" };
    using CancellationTokenSource cts = new();
    Mock<IRequestOptions> options = new();
    options.SetupGet(x => x.CancellationToken).Returns(cts.Token);

    _commandBus.Setup(x => x.ExecuteAsync(It.Is<ValidateTokenCommand>(c => c.Payload == payload), cts.Token))
      .ReturnsAsync(expected);

    ValidatedToken result = await _service.ValidateAsync(payload, options.Object);

    Assert.Same(expected, result);
    _commandBus.Verify(x => x.ExecuteAsync(It.Is<ValidateTokenCommand>(c => c.Payload == payload), cts.Token), Times.Once);
  }
}
