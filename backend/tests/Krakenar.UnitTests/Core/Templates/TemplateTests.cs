using Krakenar.Contracts;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates.Events;

namespace Krakenar.Core.Templates;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "Constructor: it should create a template and raise TemplateCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_TemplateCreated()
  {
    TemplateId id = TemplateId.NewId(realmId: null);
    UniqueName uniqueName = new(_uniqueNameSettings, "PasswordRecovery");
    TemplateContent content = TemplateContent.PlainText("Reset your password.");
    DateTime createdOn = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    Template template = new(id, uniqueName, content, createdOn);

    Assert.Equal(id, template.Id);
    Assert.Equal(uniqueName, template.UniqueName);
    Assert.Equal(content, template.Content);
    Assert.Null(template.DisplayName);
    Assert.Null(template.Description);
    Assert.Null(template.Subject);
    Assert.False(template.IsDeleted);
    Assert.Equal(1, template.Version);
    Assert.Equal(createdOn, template.CreatedOn);
    Assert.Equal(createdOn, template.UpdatedOn);

    TemplateCreated @event = Assert.IsType<TemplateCreated>(Assert.Single(template.Changes));
    Assert.Equal(uniqueName, @event.UniqueName);
    Assert.Equal(content, @event.Content);

    EntityKey key = template.GetEntityKey();
    Assert.Equal(Template.EntityType, key.Type);
    Assert.Equal(id.EntityId, key.Id);
    Assert.Equal(id.RealmId, key.RealmId);
  }

  [Fact(DisplayName = "Delete: it should delete the template once and ignore subsequent calls.")]
  public void Given_Template_When_Delete_Then_DeletedOnce()
  {
    Template template = new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    template.ClearChanges();
    DateTime deletedOn = new(2026, 12, 10, 13, 0, 0, DateTimeKind.Utc);

    template.Delete(deletedOn);
    Assert.True(template.IsDeleted);
    Assert.Equal(2, template.Version);
    Assert.Equal(deletedOn, template.UpdatedOn);
    Assert.IsType<TemplateDeleted>(Assert.Single(template.Changes));

    template.ClearChanges();
    template.Delete();
    Assert.True(template.IsDeleted);
    Assert.Equal(2, template.Version);
    Assert.Empty(template.Changes);
  }

  [Fact(DisplayName = "SetUniqueName: it should update UniqueName when changed and ignore when equal.")]
  public void Given_UniqueName_When_SetUniqueName_Then_UpdatedOnlyWhenDifferent()
  {
    UniqueName initial = new(_uniqueNameSettings, "Welcome");
    Template template = new(TemplateId.NewId(null), initial, TemplateContent.PlainText("Hi"));
    template.ClearChanges();

    template.SetUniqueName(new UniqueName(_uniqueNameSettings, "Welcome"));
    Assert.Equal(1, template.Version);
    Assert.Empty(template.Changes);

    UniqueName next = new(_uniqueNameSettings, "WelcomeEmail");
    DateTime changedOn = new(2026, 12, 10, 14, 0, 0, DateTimeKind.Utc);
    template.SetUniqueName(next, changedOn);

    Assert.Equal(next, template.UniqueName);
    Assert.Equal(2, template.Version);
    Assert.Equal(changedOn, template.UpdatedOn);
    TemplateUniqueNameChanged @event = Assert.IsType<TemplateUniqueNameChanged>(Assert.Single(template.Changes));
    Assert.Equal(next, @event.UniqueName);
  }

  [Fact(DisplayName = "Update: it should update modified fields, clear optional fields, and ignore no-op updates.")]
  public void Given_Updates_When_Update_Then_StateAndEventsReflectChanges()
  {
    Template template = new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hello"));
    template.ClearChanges();

    DisplayName displayName = new("Welcome Email");
    Description description = new("Sent to new users.");
    TemplateSubject subject = new("Welcome!");
    TemplateContent htmlContent = TemplateContent.Html("<p>Hello</p>");
    DateTime updatedOn = new(2026, 12, 10, 15, 0, 0, DateTimeKind.Utc);

    template.Update(
      new Optional<DisplayName>(displayName),
      new Optional<Description>(description),
      new Optional<TemplateSubject>(subject),
      htmlContent,
      updatedOn);

    Assert.Equal(displayName, template.DisplayName);
    Assert.Equal(description, template.Description);
    Assert.Equal(subject, template.Subject);
    Assert.Equal(htmlContent, template.Content);
    Assert.Equal(2, template.Version);
    Assert.Equal(updatedOn, template.UpdatedOn);
    Assert.IsType<TemplateUpdated>(Assert.Single(template.Changes));

    // No-op update with identical values
    template.ClearChanges();
    template.Update(
      new Optional<DisplayName>(displayName),
      new Optional<Description>(description),
      new Optional<TemplateSubject>(subject),
      htmlContent);
    Assert.Equal(2, template.Version);
    Assert.Empty(template.Changes);

    // Clear optional fields
    template.Update(
      new Optional<DisplayName>(null),
      new Optional<Description>(null),
      new Optional<TemplateSubject>(null),
      content: null);
    Assert.Null(template.DisplayName);
    Assert.Null(template.Description);
    Assert.Null(template.Subject);
    Assert.Equal(htmlContent, template.Content);
    Assert.Equal(3, template.Version);
    Assert.IsType<TemplateUpdated>(Assert.Single(template.Changes));
  }

  [Fact(DisplayName = "ToString: it should use DisplayName when set, otherwise UniqueName.")]
  public void Given_Template_When_ToString_Then_UsesDisplayNameOrUniqueName()
  {
    Template template = new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    Assert.StartsWith("Welcome | ", template.ToString());

    template.Update(new Optional<DisplayName>(new DisplayName("Welcome Email")), description: null, subject: null, content: null);
    Assert.StartsWith("Welcome Email | ", template.ToString());
  }
}
