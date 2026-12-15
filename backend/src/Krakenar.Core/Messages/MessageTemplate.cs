using Krakenar.Core.Templates;

namespace Krakenar.Core.Messages;

public sealed class MessageTemplate
{
  public TemplateId Id { get; }
  public UniqueName UniqueName { get; }
  public DisplayName? DisplayName { get; }

  public MessageTemplate(TemplateId id, UniqueName uniqueName, DisplayName? displayName)
  {
    Id = id;
    UniqueName = uniqueName;
    DisplayName = displayName;
  }

  public static MessageTemplate Create(Template template) => new(template.Id, template.UniqueName, template.DisplayName);

  public override bool Equals(object? obj) => obj is MessageTemplate template && template.Id.Equals(Id);
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{DisplayName?.Value ?? UniqueName.Value} | {base.ToString()} (Id={Id})";
}
