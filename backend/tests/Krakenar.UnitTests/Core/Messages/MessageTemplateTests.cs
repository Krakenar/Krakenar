using Krakenar.Contracts;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageTemplateTests
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "Create: it should snapshot the template Id, unique name and display name.")]
  public void Given_Template_When_Create_Then_Snapshot()
  {
    Template template = new(
      TemplateId.NewId(null),
      new UniqueName(_uniqueNameSettings, "Welcome"),
      TemplateContent.PlainText("Hi"));
    template.Update(new Optional<DisplayName>(new DisplayName("Welcome email")), description: null, subject: null, content: null);

    MessageTemplate summary = MessageTemplate.Create(template);

    Assert.Equal(template.Id, summary.Id);
    Assert.Equal(template.UniqueName, summary.UniqueName);
    Assert.Equal(template.DisplayName, summary.DisplayName);
  }

  [Fact(DisplayName = "Create: it should allow a null display name.")]
  public void Given_TemplateWithoutDisplayName_When_Create_Then_DisplayNameNull()
  {
    Template template = new(
      TemplateId.NewId(null),
      new UniqueName(_uniqueNameSettings, "Plain"),
      TemplateContent.PlainText("Hi"));

    MessageTemplate summary = MessageTemplate.Create(template);

    Assert.Null(summary.DisplayName);
    Assert.Equal("Plain", summary.UniqueName.Value);
  }

  [Fact(DisplayName = "Equals: it should compare by template Id only.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    TemplateId id = TemplateId.NewId(null);
    MessageTemplate left = new(id, new UniqueName(_uniqueNameSettings, "A"), new DisplayName("Alpha"));
    MessageTemplate right = new(id, new UniqueName(_uniqueNameSettings, "B"), displayName: null);

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should return false for different Ids or non-MessageTemplate.")]
  public void Given_DifferentIdOrType_When_Equals_Then_False()
  {
    MessageTemplate template = new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "A"), displayName: null);

    Assert.False(template.Equals(new MessageTemplate(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "A"), null)));
    Assert.False(template.Equals(new object()));
    Assert.False(template.Equals(null));
  }

  [Fact(DisplayName = "ToString: it should prefer display name over unique name.")]
  public void Given_DisplayName_When_ToString_Then_UsesDisplayName()
  {
    TemplateId id = TemplateId.NewId(null);
    MessageTemplate template = new(id, new UniqueName(_uniqueNameSettings, "welcome"), new DisplayName("Welcome"));

    string value = template.ToString();

    Assert.StartsWith("Welcome | ", value);
    Assert.Contains(id.ToString(), value);
  }

  [Fact(DisplayName = "ToString: it should fall back to unique name when display name is null.")]
  public void Given_NoDisplayName_When_ToString_Then_UsesUniqueName()
  {
    MessageTemplate template = new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "welcome"), displayName: null);

    Assert.StartsWith("welcome | ", template.ToString());
  }
}
