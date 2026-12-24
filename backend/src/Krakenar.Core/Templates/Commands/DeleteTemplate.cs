using Krakenar.Contracts.Templates;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Templates.Commands;

public sealed record DeleteTemplateCommand(Guid Id) : ICommand<TemplateDto>;

internal sealed class DeleteTemplateCommandHandler : ICommandHandler<DeleteTemplateCommand, TemplateDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ITemplateQuerier _templateQuerier;
  private readonly ITemplateRepository _templateRepository;

  public DeleteTemplateCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ITemplateQuerier templateQuerier,
    ITemplateRepository templateRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _templateQuerier = templateQuerier;
    _templateRepository = templateRepository;
  }

  public async Task<TemplateDto> HandleAsync(DeleteTemplateCommand command, CancellationToken cancellationToken)
  {
    TemplateId templateId = new(_applicationContext.RealmId, command.Id);
    Template template = await _templateRepository.LoadAsync(templateId, cancellationToken)
      ?? throw new EntityNotFoundException(templateId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, template, cancellationToken);

    TemplateDto dto = await _templateQuerier.ReadAsync(template, cancellationToken);

    template.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _templateRepository.SaveAsync(template, cancellationToken);

    return dto;
  }
}
