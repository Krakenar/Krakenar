using Krakenar.Core.Realms;
using Krakenar.Core.Roles;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class RealmMismatchExceptionTests
{
  [Fact(DisplayName = "ThrowIfMismatch: it should throw when the realms differ.")]
  public void Given_DifferentRealms_When_ThrowIfMismatch_Then_Throws()
  {
    RealmId expectedRealm = RealmId.NewId();
    RealmId actualRealm = RealmId.NewId();
    RoleId expected = RoleId.NewId(expectedRealm);
    RoleId actual = RoleId.NewId(actualRealm);

    RealmMismatchException exception = Assert.Throws<RealmMismatchException>(
      () => RealmMismatchException.ThrowIfMismatch(expected, actual));

    Assert.Equal(expectedRealm.ToGuid(), exception.Data["Expected"]);
    Assert.Equal(actualRealm.ToGuid(), exception.Data["Actual"]);
    Assert.Equal("actual", exception.Data["ParamName"]);
  }

  [Fact(DisplayName = "ThrowIfMismatch: it should not throw when the realms match.")]
  public void Given_SameRealms_When_ThrowIfMismatch_Then_DoesNotThrow()
  {
    RealmId realmId = RealmId.NewId();
    RealmMismatchException.ThrowIfMismatch(RoleId.NewId(realmId), RoleId.NewId(realmId));
    RealmMismatchException.ThrowIfMismatch(RoleId.NewId(null), RoleId.NewId(null));
  }
}
