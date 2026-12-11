using Krakenar.Builders;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class UniqueNameAlreadyUsedExceptionTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "ctor(Role, RoleId): it should populate Data for a Role conflict.")]
  public void Given_RoleConflict_When_ctor_Then_DataPopulated()
  {
    RealmId realmId = RealmId.NewId();
    Role role = new(RoleId.NewId(realmId), new UniqueName(_uniqueNameSettings, "admin"));
    RoleId conflictId = RoleId.NewId(realmId);

    UniqueNameAlreadyUsedException exception = new(role, conflictId);

    Assert.Equal("The specified unique name is already used.", exception.Message);
    Assert.Equal(realmId, exception.Data["RealmId"]);
    Assert.Equal(Role.EntityType, exception.Data["EntityType"]);
    Assert.Equal(role.EntityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("admin", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Role.UniqueName), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "ctor(Template, TemplateId): it should populate Data for a Template conflict.")]
  public void Given_TemplateConflict_When_ctor_Then_DataPopulated()
  {
    RealmId realmId = RealmId.NewId();
    Template template = new(TemplateId.NewId(realmId), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    TemplateId conflictId = TemplateId.NewId(realmId);

    UniqueNameAlreadyUsedException exception = new(template, conflictId);

    Assert.Equal(realmId, exception.Data["RealmId"]);
    Assert.Equal(Template.EntityType, exception.Data["EntityType"]);
    Assert.Equal(template.EntityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("Welcome", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Template.UniqueName), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "ctor(User, UserId): it should populate Data for a User conflict.")]
  public void Given_UserConflict_When_ctor_Then_DataPopulated()
  {
    User user = new UserBuilder().WithUniqueName("ada").Build();
    UserId conflictId = UserId.NewId(realmId: null);

    UniqueNameAlreadyUsedException exception = new(user, conflictId);

    Assert.Null(exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(user.EntityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("ada", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(User.UniqueName), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "ctor: it should throw RealmMismatchException when entity and conflictId belong to different realms.")]
  public void Given_RealmMismatch_When_ctor_Then_RealmMismatchException()
  {
    Template template = new(TemplateId.NewId(RealmId.NewId()), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    TemplateId otherRealmConflictId = TemplateId.NewId(RealmId.NewId());

    Assert.Throws<RealmMismatchException>(() => new UniqueNameAlreadyUsedException(template, otherRealmConflictId));
  }
}
