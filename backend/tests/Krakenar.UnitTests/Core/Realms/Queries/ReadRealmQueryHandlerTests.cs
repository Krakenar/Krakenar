using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Logitar;
using Moq;

namespace Krakenar.Core.Realms.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadRealmQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly ReadRealmQueryHandler _handler;

  private readonly RealmDto _acme;
  private readonly RealmDto _contoso;

  public ReadRealmQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ReadRealmQueryHandler(_realmQuerier.Object);
    _realmQuerier.Setup(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((RealmDto?)null);
    _realmQuerier.Setup(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((RealmDto?)null);
    _acme = Realm("acme");
    _contoso = Realm("contoso");
    _realmQuerier.Setup(x => x.ReadAsync(_acme.Id, _cancellationToken)).ReturnsAsync(_acme);
    _realmQuerier.Setup(x => x.ReadAsync(_contoso.Id, _cancellationToken)).ReturnsAsync(_contoso);
    _realmQuerier.Setup(x => x.ReadAsync(_acme.UniqueSlug, _cancellationToken)).ReturnsAsync(_acme);
    _realmQuerier.Setup(x => x.ReadAsync(_contoso.UniqueSlug, _cancellationToken)).ReturnsAsync(_contoso);
  }

  [Fact(DisplayName = "It should return null when no realm was found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_NullReturned()
  {
    ReadRealmQuery query = new(_faker.Random.Guid(), _faker.Internet.DomainWord());

    Assert.Null(await _handler.HandleAsync(query, _cancellationToken));
  }

  [Fact(DisplayName = "It should return the realm found by identifier.")]
  public async Task Given_FoundById_When_HandleAsync_Then_RealmReturned()
  {
    ReadRealmQuery query = new(_acme.Id, null);

    RealmDto? realm = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_acme, realm);
    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the realm found by unique slug.")]
  public async Task Given_FoundByUniqueSlug_When_HandleAsync_Then_RealmReturned()
  {
    ReadRealmQuery query = new(Id: null, _acme.UniqueSlug);

    RealmDto? realm = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_acme, realm);
    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should ignore a blank unique slug.")]
  public async Task Given_BlankUniqueSlug_When_HandleAsync_Then_IdUsed()
  {
    ReadRealmQuery query = new(_acme.Id, "   ");

    RealmDto? realm = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_acme, realm);
    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the realm when the identifier and the unique slug select it.")]
  public async Task Given_SameRealm_When_HandleAsync_Then_RealmReturned()
  {
    ReadRealmQuery query = new(_acme.Id, _acme.UniqueSlug);

    RealmDto? realm = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_acme, realm);
    _realmQuerier.Verify(x => x.ReadAsync(_acme.Id, _cancellationToken), Times.Once);
    _realmQuerier.Verify(x => x.ReadAsync(_acme.UniqueSlug, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple realms were found.")]
  public async Task Given_MultipleFound_When_HandleAsync_Then_TooManyResultsException()
  {
    ReadRealmQuery query = new(_acme.Id, _contoso.UniqueSlug);

    var exception = await Assert.ThrowsAsync<TooManyResultsException<RealmDto>>(
      () => _handler.HandleAsync(query, _cancellationToken));

    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
    Assert.Equal(typeof(RealmDto).GetNamespaceQualifiedName(), exception.Data["TypeName"]);
  }

  [Theory(DisplayName = "It should return null without querying when no criterion is usable.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("\t")]
  public async Task Given_NoCriterion_When_HandleAsync_Then_NullWithoutQuery(string? uniqueSlug)
  {
    Assert.Null(await _handler.HandleAsync(new ReadRealmQuery(null, uniqueSlug), _cancellationToken));

    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the realm found by identifier when the unique slug does not match.")]
  public async Task Given_UniqueSlugMiss_When_HandleAsync_Then_IdMatchReturned()
  {
    ReadRealmQuery query = new(_acme.Id, _faker.Internet.DomainWord());

    RealmDto? realm = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_acme, realm);
    _realmQuerier.Verify(x => x.ReadAsync(query.Id!.Value, _cancellationToken), Times.Once);
    _realmQuerier.Verify(x => x.ReadAsync(query.UniqueSlug!, _cancellationToken), Times.Once);
  }

  private RealmDto Realm(string uniqueSlug) => new()
  {
    Id = _faker.Random.Guid(),
    UniqueSlug = uniqueSlug,
    DisplayName = _faker.Company.CompanyName()
  };
}
