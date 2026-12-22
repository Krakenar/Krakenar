using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed record RelatedContentNotFoundState(Guid? Id, string? Name, IRelatedContentSettings Settings, Guid RelatedContentId)
  : FieldSettingsState<IRelatedContentSettings>(Id, Name, Settings)
{
  public static RelatedContentNotFoundState Create(FieldSettingsState<IRelatedContentSettings> state, Guid relatedContentId)
    => new(state.Id, state.Name, state.Settings, relatedContentId);
}
