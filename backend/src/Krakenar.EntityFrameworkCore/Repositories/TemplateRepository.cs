using Krakenar.Core;
using Krakenar.Core.Templates;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.Infrastructure.Events;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Repositories;

internal sealed class TemplateRepository : Repository, ITemplateRepository
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;
  private readonly IEnumerable<IProjector<TemplateId>> _projectors;

  public TemplateRepository(
    IApplicationContext applicationContext,
    KrakenarContext database,
    IEventStore eventStore,
    IEnumerable<IProjector<TemplateId>> projectors) : base(eventStore)
  {
    _applicationContext = applicationContext;
    _database = database;
    _projectors = projectors;
  }

  public async Task<Template?> LoadAsync(TemplateId id, CancellationToken cancellationToken)
  {
    return await LoadAsync<Template>(id.StreamId, cancellationToken);
  }
  public async Task<Template?> LoadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Templates
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : await LoadAsync(new TemplateId(streamId), cancellationToken);
  }
  public async Task<IReadOnlyCollection<Template>> LoadAsync(IEnumerable<TemplateId> ids, CancellationToken cancellationToken)
  {
    return await LoadAsync<Template>(ids.Select(id => id.StreamId), cancellationToken);
  }

  public async Task SaveAsync(Template template, CancellationToken cancellationToken)
  {
    await SaveAsync([template], cancellationToken);
  }
  public async Task SaveAsync(IEnumerable<Template> templates, CancellationToken cancellationToken)
  {
    foreach (Template template in templates)
    {
      if (template.HasChanges)
      {
        EventStore.Append(template.StreamId, template.Changes);

        foreach (IProjector<TemplateId> projector in _projectors)
        {
          await projector.ProjectAsync(template.Id, template.Changes, cancellationToken);
        }
      }
    }

    await _database.SaveChangesAsync(cancellationToken);

    foreach (Template template in templates)
    {
      template.ClearChanges();
    }
  }
}
