using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Logitar;
using Moq;

namespace Krakenar.Core.Roles.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadRoleQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly ReadRoleQueryHandler _handler;

  private readonly RoleDto _admin;
  private readonly RoleDto _editor;

  public ReadRoleQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ReadRoleQueryHandler(_roleQuerier.Object);
    _roleQuerier.Setup(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((RoleDto?)null);
    _roleQuerier.Setup(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((RoleDto?)null);
    _admin = Role("admin");
    _editor = Role("editor");
    _roleQuerier.Setup(x => x.ReadAsync(_admin.Id, _cancellationToken)).ReturnsAsync(_admin);
    _roleQuerier.Setup(x => x.ReadAsync(_editor.Id, _cancellationToken)).ReturnsAsync(_editor);
    _roleQuerier.Setup(x => x.ReadAsync(_admin.UniqueName, _cancellationToken)).ReturnsAsync(_admin);
    _roleQuerier.Setup(x => x.ReadAsync(_editor.UniqueName, _cancellationToken)).ReturnsAsync(_editor);
  }

  [Fact(DisplayName = "It should return null when no role was found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_NullReturned()
  {
    ReadRoleQuery query = new(_faker.Random.Guid(), _faker.Internet.UserName());

    Assert.Null(await _handler.HandleAsync(query, _cancellationToken));
  }

  [Fact(DisplayName = "It should return the role found by identifier.")]
  public async Task Given_FoundById_When_HandleAsync_Then_RoleReturned()
  {
    ReadRoleQuery query = new(_admin.Id, null);

    RoleDto? role = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, role);
    _roleQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the role found by unique name.")]
  public async Task Given_FoundByUniqueName_When_HandleAsync_Then_RoleReturned()
  {
    ReadRoleQuery query = new(Id: null, _admin.UniqueName);

    RoleDto? role = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, role);
    _roleQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should ignore a blank unique name.")]
  public async Task Given_BlankUniqueName_When_HandleAsync_Then_IdUsed()
  {
    ReadRoleQuery query = new(_admin.Id, "   ");

    RoleDto? role = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, role);
    _roleQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the role when the identifier and the unique name select it.")]
  public async Task Given_SameRole_When_HandleAsync_Then_RoleReturned()
  {
    ReadRoleQuery query = new(_admin.Id, _admin.UniqueName);

    RoleDto? role = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, role);
    _roleQuerier.Verify(x => x.ReadAsync(_admin.Id, _cancellationToken), Times.Once);
    _roleQuerier.Verify(x => x.ReadAsync(_admin.UniqueName, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple roles were found.")]
  public async Task Given_MultipleFound_When_HandleAsync_Then_TooManyResultsException()
  {
    ReadRoleQuery query = new(_admin.Id, _editor.UniqueName);

    var exception = await Assert.ThrowsAsync<TooManyResultsException<RoleDto>>(
      () => _handler.HandleAsync(query, _cancellationToken));

    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
    Assert.Equal(typeof(RoleDto).GetNamespaceQualifiedName(), exception.Data["TypeName"]);
  }

  [Theory(DisplayName = "It should return null without querying when no criterion is usable.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("\t")]
  public async Task Given_NoCriterion_When_HandleAsync_Then_NullWithoutQuery(string? uniqueName)
  {
    Assert.Null(await _handler.HandleAsync(new ReadRoleQuery(null, uniqueName), _cancellationToken));

    _roleQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _roleQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the role found by identifier when the unique name does not match.")]
  public async Task Given_UniqueNameMiss_When_HandleAsync_Then_IdMatchReturned()
  {
    ReadRoleQuery query = new(_admin.Id, _faker.Internet.UserName());

    RoleDto? role = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_admin, role);
    _roleQuerier.Verify(x => x.ReadAsync(query.Id!.Value, _cancellationToken), Times.Once);
    _roleQuerier.Verify(x => x.ReadAsync(query.UniqueName!, _cancellationToken), Times.Once);
  }

  private RoleDto Role(string uniqueName) => new()
  {
    Id = _faker.Random.Guid(),
    UniqueName = uniqueName,
    DisplayName = _faker.Commerce.Department()
  };
}
