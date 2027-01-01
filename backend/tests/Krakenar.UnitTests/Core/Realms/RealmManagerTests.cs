using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Moq;

namespace Krakenar.Core.Realms;

[Trait(Traits.Category, Categories.Unit)]
public class RealmManagerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly Mock<IRealmRepository> _realmRepository = new();
  private readonly RealmManager _manager;

  public RealmManagerTests()
  {
    _cancellationToken = default;
    _manager = new RealmManager(_realmQuerier.Object, _realmRepository.Object);
  }

  [Fact(DisplayName = "SaveAsync: it should not query when the unique slug has not changed.")]
  public async Task Given_UniqueSlugNotChanged_When_SaveAsync_Then_NotQueried()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(_faker.Internet.DomainWord()).Build();
    realm.ClearChanges();
    realm.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(_faker.Company.CompanyName())),
      description: null,
      url: null,
      uniqueNameSettings: null,
      passwordSettings: null,
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null);

    await _manager.SaveAsync(realm, _cancellationToken);

    _realmQuerier.Verify(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.SaveAsync(realm, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should accept a unique slug that is not used.")]
  public async Task Given_NotFound_When_SaveAsync_Then_Accepted()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(Slug()).Build();
    _realmQuerier.Setup(x => x.FindIdAsync(realm.UniqueSlug.Value, _cancellationToken)).ReturnsAsync((RealmId?)null);

    await _manager.SaveAsync(realm, _cancellationToken);

    _realmQuerier.Verify(x => x.FindIdAsync(realm.UniqueSlug.Value, _cancellationToken), Times.Once);
    _realmRepository.Verify(x => x.SaveAsync(realm, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should accept a unique slug that already belongs to the realm.")]
  public async Task Given_SameId_When_SaveAsync_Then_Accepted()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(Slug()).Build();
    _realmQuerier.Setup(x => x.FindIdAsync(realm.UniqueSlug.Value, _cancellationToken)).ReturnsAsync(realm.Id);

    await _manager.SaveAsync(realm, _cancellationToken);

    _realmQuerier.Verify(x => x.FindIdAsync(realm.UniqueSlug.Value, _cancellationToken), Times.Once);
    _realmRepository.Verify(x => x.SaveAsync(realm, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw UniqueSlugAlreadyUsedException when another realm uses the slug.")]
  public async Task Given_Conflict_When_SaveAsync_Then_UniqueSlugAlreadyUsedException()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug(Slug()).Build();
    RealmId conflictId = RealmId.NewId();
    _realmQuerier.Setup(x => x.FindIdAsync(realm.UniqueSlug.Value, _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _manager.SaveAsync(realm, _cancellationToken));

    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(conflictId.ToGuid(), exception.Data["ConflictId"]);
    Assert.Equal(realm.UniqueSlug.Value, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Realm.UniqueSlug), exception.Data["PropertyName"]);
    _realmRepository.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should check the unique slug from the latest change.")]
  public async Task Given_UniqueSlugChanged_When_SaveAsync_Then_LatestSlugChecked()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("old-slug").Build();
    realm.SetUniqueSlug(new Slug(" New-Slug "));
    RealmId conflictId = RealmId.NewId();
    _realmQuerier.Setup(x => x.FindIdAsync("new-slug", _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _manager.SaveAsync(realm, _cancellationToken));

    Assert.Equal("new-slug", exception.Data["AttemptedValue"]);
    _realmQuerier.Verify(x => x.FindIdAsync("new-slug", _cancellationToken), Times.Once);
  }

  private string Slug() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
