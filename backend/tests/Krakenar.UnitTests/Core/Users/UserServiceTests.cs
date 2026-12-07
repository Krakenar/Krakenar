using Krakenar.Contracts.Users;
using Krakenar.Core.Users.Commands;
using Logitar.CQRS;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class UserServiceTests
{
  [Fact(DisplayName = "Register: it should register the identifier commands.")]
  public void Given_Services_When_Register_Then_IdentifierHandlersRegistered()
  {
    ServiceCollection services = new();

    UserService.Register(services);

    Assert.Contains(services, service => service.ServiceType == typeof(ICommandHandler<SaveUserIdentifierCommand, UserDto>));
    Assert.Contains(services, service => service.ServiceType == typeof(ICommandHandler<RemoveUserIdentifierCommand, UserDto>));
  }
}
