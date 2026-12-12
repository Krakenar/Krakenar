namespace Krakenar.Core.Templates;

public sealed class TemplateSummary
{
  public TemplateId Id { get; }
  public UniqueName UniqueName { get; }
  public DisplayName? DisplayName { get; }

  public TemplateSummary(TemplateId id, UniqueName uniqueName, DisplayName? displayName)
  {
    Id = id;
    UniqueName = uniqueName;
    DisplayName = displayName;
  }

  public static TemplateSummary Create(Template template) => new(template.Id, template.UniqueName, template.DisplayName);

  public override bool Equals(object? obj) => obj is TemplateSummary template && template.Id.Equals(Id);
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{DisplayName?.Value ?? UniqueName.Value} | {base.ToString()} (Id={Id})";
}
