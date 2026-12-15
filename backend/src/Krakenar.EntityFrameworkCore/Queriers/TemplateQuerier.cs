using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Templates;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class TemplateQuerier : ITemplateQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public TemplateQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<TemplateId?> FindIdAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Templates.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new TemplateId(streamId);
  }

  public async Task<TemplateDto> ReadAsync(Template template, CancellationToken cancellationToken)
  {
    return await ReadAsync(template.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The template entity 'StreamId={template.Id}' was not found.");
  }
  public async Task<TemplateDto?> ReadAsync(TemplateId id, CancellationToken cancellationToken)
  {
    TemplateEntity? template = await _database.Templates.AsNoTracking()
      .Include(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return template is null ? null : await MapAsync(template, cancellationToken);
  }
  public async Task<TemplateDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    TemplateEntity? template = await _database.Templates.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return template is null ? null : await MapAsync(template, cancellationToken);
  }
  public async Task<TemplateDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    TemplateEntity? template = await _database.Templates.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName), cancellationToken);
    return template is null ? null : await MapAsync(template, cancellationToken);
  }

  public async Task<SearchResults<TemplateDto>> SearchAsync(SearchTemplatesPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): search
  }

  private async Task<TemplateDto> MapAsync(TemplateEntity template, CancellationToken cancellationToken)
  {
    return (await MapAsync([template], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<TemplateDto>> MapAsync(IEnumerable<TemplateEntity> templates, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = templates.SelectMany(template => template.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return templates.Select(mapper.ToTemplate).ToList().AsReadOnly();
  }
}
