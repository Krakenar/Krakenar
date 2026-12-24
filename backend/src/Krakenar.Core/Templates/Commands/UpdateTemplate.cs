using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Templates.Validators;

namespace Krakenar.Core.Templates.Commands;

public sealed record UpdateTemplateCommand(Guid Id, UpdateTemplatePayload Payload) : ICommand<TemplateDto>;

internal sealed class UpdateTemplateCommandHandler : ICommandHandler<UpdateTemplateCommand, TemplateDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ITemplateManager _templateManager;
  private readonly ITemplateQuerier _templateQuerier;
  private readonly ITemplateRepository _templateRepository;

  public UpdateTemplateCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ITemplateManager templateManager,
    ITemplateQuerier templateQuerier,
    ITemplateRepository templateRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _templateManager = templateManager;
    _templateQuerier = templateQuerier;
    _templateRepository = templateRepository;
  }

  public async Task<TemplateDto> HandleAsync(UpdateTemplateCommand command, CancellationToken cancellationToken)
  {
    UpdateTemplatePayload payload = command.Payload;
    new UpdateTemplateValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    TemplateId templateId = new(_applicationContext.RealmId, command.Id);
    Template template = await _templateRepository.LoadAsync(templateId, cancellationToken)
      ?? throw new EntityNotFoundException(templateId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, template, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
      template.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.Party);
    }

    template.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      payload.Subject is null ? null : new Optional<TemplateSubject>(TemplateSubject.TryCreate(payload.Subject.Value)),
      payload.Content is null ? null : TemplateContent.Create(payload.Content),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _templateManager.SaveAsync(template, cancellationToken);

    return await _templateQuerier.ReadAsync(template, cancellationToken);
  }
}
