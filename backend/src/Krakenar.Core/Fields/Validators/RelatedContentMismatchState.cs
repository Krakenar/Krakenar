using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed record RelatedContentMismatchState(Guid? Id, string? Name, IRelatedContentSettings Settings, Guid RelatedContentTypeId, Guid RelatedContentId)
  : FieldSettingsState<IRelatedContentSettings>(Id, Name, Settings)
{
  public static RelatedContentMismatchState Create(FieldSettingsState<IRelatedContentSettings> state, Guid relatedContentTypeId, Guid relatedContentId)
    => new(state.Id, state.Name, state.Settings, relatedContentTypeId, relatedContentId);
}
