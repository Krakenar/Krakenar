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
    IQueryable<TemplateEntity> query = _database.Templates.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => template
        => EF.Functions.Like(template.UniqueName, pattern, @"\")
        || EF.Functions.Like(template.DisplayName, pattern, @"\")
        || EF.Functions.Like(template.Subject, pattern, @"\"));

    if (!string.IsNullOrWhiteSpace(payload.ContentType))
    {
      string contentType = TemplateContent.Format(payload.ContentType);
      query = query.Where(x => x.ContentType == contentType);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<TemplateDto>(total);
    }

    IOrderedQueryable<TemplateEntity>? ordered = null;
    foreach (SortOption<TemplateSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case TemplateSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case TemplateSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.UniqueName) : query.OrderBy(x => x.DisplayName ?? x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.DisplayName ?? x.UniqueName));
          break;
        case TemplateSort.Subject:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.Subject) : query.OrderBy(x => x.Subject))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.Subject) : ordered.ThenBy(x => x.Subject));
          break;
        case TemplateSort.UniqueName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueName) : query.OrderBy(x => x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueName) : ordered.ThenBy(x => x.UniqueName));
          break;
        case TemplateSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.UniqueName) : ordered.ThenBy(x => x.TemplateId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    TemplateEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<TemplateDto> templates = await MapAsync(entities, cancellationToken);

    return new SearchResults<TemplateDto>(templates, total);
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
