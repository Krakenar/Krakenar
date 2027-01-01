using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;
using Logitar;
using Moq;

namespace Krakenar.Core.Users.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadUserQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly ReadUserQueryHandler _handler;

  private readonly UserDto _admin;
  private readonly UserDto _editor;

  public ReadUserQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ReadUserQueryHandler(_applicationContext.Object, _userQuerier.Object);
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(false);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((UserDto?)null);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((UserDto?)null);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<CustomIdentifierDto>(), It.IsAny<CancellationToken>())).ReturnsAsync((UserDto?)null);
    _userQuerier.Setup(x => x.ReadAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<UserDto>());
    _admin = User("admin");
    _editor = User("editor");
    _userQuerier.Setup(x => x.ReadAsync(_admin.Id, _cancellationToken)).ReturnsAsync(_admin);
    _userQuerier.Setup(x => x.ReadAsync(_editor.Id, _cancellationToken)).ReturnsAsync(_editor);
    _userQuerier.Setup(x => x.ReadAsync(_admin.UniqueName, _cancellationToken)).ReturnsAsync(_admin);
    _userQuerier.Setup(x => x.ReadAsync(_editor.UniqueName, _cancellationToken)).ReturnsAsync(_editor);
  }

  [Fact(DisplayName = "It should return null when no user was found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_NullReturned()
  {
    ReadUserQuery query = new(_faker.Random.Guid(), _faker.Internet.UserName(), new CustomIdentifierDto("external", _faker.Random.AlphaNumeric(6)));

    Assert.Null(await _handler.HandleAsync(query, _cancellationToken));
  }

  [Fact(DisplayName = "It should return the user found by identifier.")]
  public async Task Given_FoundById_When_HandleAsync_Then_UserReturned()
  {
    ReadUserQuery query = new(_admin.Id, null, null);

    UserDto? user = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, user);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<CustomIdentifierDto>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the user found by unique name.")]
  public async Task Given_FoundByUniqueName_When_HandleAsync_Then_UserReturned()
  {
    ReadUserQuery query = new(Id: null, _admin.UniqueName, CustomIdentifier: null);

    UserDto? user = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, user);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the user found by custom identifier.")]
  public async Task Given_FoundByCustomIdentifier_When_HandleAsync_Then_UserReturned()
  {
    CustomIdentifierDto identifier = new("external", _faker.Random.AlphaNumeric(8));
    _userQuerier.Setup(x => x.ReadAsync(identifier, _cancellationToken)).ReturnsAsync(_admin);

    UserDto? user = await _handler.HandleAsync(new ReadUserQuery(null, null, identifier), _cancellationToken);

    Assert.Same(_admin, user);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should ignore a blank unique name.")]
  public async Task Given_BlankUniqueName_When_HandleAsync_Then_IdUsed()
  {
    ReadUserQuery query = new(_admin.Id, "   ", null);

    UserDto? user = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, user);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the user when every criterion selects it.")]
  public async Task Given_SameUser_When_HandleAsync_Then_UserReturned()
  {
    CustomIdentifierDto identifier = new("external", "ada");
    _userQuerier.Setup(x => x.ReadAsync(identifier, _cancellationToken)).ReturnsAsync(_admin);
    ReadUserQuery query = new(_admin.Id, _admin.UniqueName, identifier);

    UserDto? user = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, user);
    _userQuerier.Verify(x => x.ReadAsync(_admin.Id, _cancellationToken), Times.Once);
    _userQuerier.Verify(x => x.ReadAsync(_admin.UniqueName, _cancellationToken), Times.Once);
    _userQuerier.Verify(x => x.ReadAsync(identifier, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple users were found.")]
  public async Task Given_MultipleFound_When_HandleAsync_Then_TooManyResultsException()
  {
    CustomIdentifierDto identifier = new("external", "editor");
    _userQuerier.Setup(x => x.ReadAsync(identifier, _cancellationToken)).ReturnsAsync(_editor);
    ReadUserQuery query = new(_admin.Id, _editor.UniqueName, identifier);

    var exception = await Assert.ThrowsAsync<TooManyResultsException<UserDto>>(
      () => _handler.HandleAsync(query, _cancellationToken));

    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
    Assert.Equal(typeof(UserDto).GetNamespaceQualifiedName(), exception.Data["TypeName"]);
  }

  [Theory(DisplayName = "It should return null without querying when no criterion is usable.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public async Task Given_NoCriterion_When_HandleAsync_Then_NullWithoutQuery(string? uniqueName)
  {
    Assert.Null(await _handler.HandleAsync(new ReadUserQuery(null, uniqueName, null), _cancellationToken));

    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<CustomIdentifierDto>(), It.IsAny<CancellationToken>()), Times.Never);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the user found by email when the unique name misses and a unique email is required.")]
  public async Task Given_EmailMatch_When_HandleAsync_Then_UserReturned()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    string address = "ada@example.com";
    _userQuerier.Setup(x => x.ReadAsync(It.Is<IEmail>(email => email.Address == address), _cancellationToken))
      .ReturnsAsync(new List<UserDto> { _admin });

    UserDto? user = await _handler.HandleAsync(new ReadUserQuery(null, address, null), _cancellationToken);

    Assert.Same(_admin, user);
    _userQuerier.Verify(x => x.ReadAsync(address, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should not search by email when a unique email is not required.")]
  public async Task Given_EmailNotRequired_When_HandleAsync_Then_EmailNotQueried()
  {
    string address = "ada@example.com";

    Assert.Null(await _handler.HandleAsync(new ReadUserQuery(null, address, null), _cancellationToken));

    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should ignore an email that matches more than one user.")]
  public async Task Given_SeveralEmails_When_HandleAsync_Then_NullReturned()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);
    string address = "shared@example.com";
    _userQuerier.Setup(x => x.ReadAsync(It.Is<IEmail>(email => email.Address == address), _cancellationToken))
      .ReturnsAsync(new List<UserDto> { _admin, _editor });

    Assert.Null(await _handler.HandleAsync(new ReadUserQuery(null, address, null), _cancellationToken));
  }

  [Fact(DisplayName = "It should not search by email when the unique name already matches.")]
  public async Task Given_UniqueNameHit_When_HandleAsync_Then_EmailNotQueried()
  {
    _applicationContext.SetupGet(x => x.RequireUniqueEmail).Returns(true);

    UserDto? user = await _handler.HandleAsync(new ReadUserQuery(null, _admin.UniqueName, null), _cancellationToken);

    Assert.Same(_admin, user);
    _userQuerier.Verify(x => x.ReadAsync(It.IsAny<IEmail>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  private UserDto User(string uniqueName) => new()
  {
    Id = _faker.Random.Guid(),
    UniqueName = uniqueName,
    FirstName = _faker.Name.FirstName()
  };
}
