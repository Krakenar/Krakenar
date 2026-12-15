using Krakenar.Core;
using Krakenar.Core.Templates;
using Krakenar.Core.Templates.Events;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Projectors;

internal sealed class TemplateEntityProjector : IProjector<TemplateId>
{
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public TemplateEntityProjector(IApplicationContext applicationContext, KrakenarContext database)
  {
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task ProjectAsync(TemplateId templateId, IEnumerable<DomainEvent> changes, CancellationToken cancellationToken)
  {
    TemplateEntity? template = await _database.Templates.SingleOrDefaultAsync(x => x.StreamId == templateId.Value, cancellationToken);
    foreach (DomainEvent change in changes.OrderBy(change => change.Version))
    {
      long expectedVersion = change.Version - 1;

      if (change is TemplateCreated created)
      {
        if (template is not null)
        {
          throw new InvalidStreamVersionException(template, expectedVersion);
        }

        template = new TemplateEntity(templateId, _applicationContext.RealmRowId, created);
        _database.Templates.Add(template);
      }
      else if (template is null)
      {
        throw new InvalidStreamVersionException(templateId.Value, expectedVersion);
      }
      else if (template.Version != expectedVersion)
      {
        throw new InvalidStreamVersionException(template, expectedVersion);
      }
      else
      {
        switch (change)
        {
          case TemplateDeleted:
            _database.Templates.Remove(template);
            break;
          case TemplateUniqueNameChanged uniqueNameChanged:
            template.Apply(uniqueNameChanged);
            break;
          case TemplateUpdated updated:
            template.Apply(updated);
            break;
          default:
            throw new EventNotSupportedException<TemplateEntity>(change);
        }
      }
    }
  }
}
