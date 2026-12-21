using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Validators;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Contents.Commands;

public sealed record SaveContentLocaleCommand(Guid Id, SaveContentLocalePayload Payload, string? Language) : ICommand<ContentDto>;

internal sealed class SaveContentLocaleCommandHandler : ICommandHandler<SaveContentLocaleCommand, ContentDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IContentManager _contentManager;
  private readonly IContentQuerier _contentQuerier;
  private readonly IContentRepository _contentRepository;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly ILanguageManager _languageManager;
  private readonly IPermissionService _permissionService;

  public SaveContentLocaleCommandHandler(
    IApplicationContext applicationContext,
    IContentManager contentManager,
    IContentQuerier contentQuerier,
    IContentRepository contentRepository,
    IContentTypeRepository contentTypeRepository,
    ILanguageManager languageManager,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _contentManager = contentManager;
    _contentQuerier = contentQuerier;
    _contentRepository = contentRepository;
    _contentTypeRepository = contentTypeRepository;
    _languageManager = languageManager;
    _permissionService = permissionService;
  }

  public async Task<ContentDto> HandleAsync(SaveContentLocaleCommand command, CancellationToken cancellationToken)
  {
    SaveContentLocalePayload payload = command.Payload;
    new SaveContentLocaleValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    ContentId contentId = new(_applicationContext.RealmId, command.Id);
    Content content = await _contentRepository.LoadAsync(contentId, cancellationToken)
      ?? throw new EntityNotFoundException(contentId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, content, cancellationToken);

    ContentType contentType = await _contentTypeRepository.LoadAsync(content.ContentTypeId, cancellationToken)
      ?? throw new InvalidOperationException($"The content type 'Id={content.ContentTypeId}' was not loaded.");
    if (contentType.IsInvariant && !string.IsNullOrWhiteSpace(command.Language))
    {
      throw new IncompatibleContentLocaleException(contentType, command.Language, nameof(command.Language));
    }

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
    DisplayName? displayName = DisplayName.TryCreate(payload.DisplayName);
    Description? description = Description.TryCreate(payload.Description);

    int capacity = payload.FieldValues.Count;
    Dictionary<Guid, FieldValue> fieldValues = new(capacity);
    List<ValidationFailure> failures = new(capacity);
    foreach (KeyValuePair<string, string> fieldValue in payload.FieldValues)
    {
      FieldDefinition? field = contentType.ResolveField(fieldValue.Key);
      FieldValue value = new(fieldValue.Value);
      if (field is null)
      {
        failures.Add(new UndefinedFieldFailure(contentType, fieldValue.Key, value));
      }
      else
      {
        fieldValues[field.Id] = value;
      }
    }
    if (failures.Count > 0)
    {
      throw new ValidationException(failures);
    }

    ContentLocale locale = new(uniqueName, displayName, description, fieldValues.AsReadOnly());

    if (string.IsNullOrWhiteSpace(command.Language))
    {
      content.SetInvariant(locale, _applicationContext.Timestamp, _applicationContext.Party);
    }
    else
    {
      Language language = await _languageManager.FindAsync(command.Language, nameof(command.Language), cancellationToken);
      content.SetLocale(language, locale, _applicationContext.Timestamp, _applicationContext.Party);
    }

    await _contentManager.SaveAsync(content, contentType, cancellationToken);

    return await _contentQuerier.ReadAsync(content, cancellationToken);
  }
}
