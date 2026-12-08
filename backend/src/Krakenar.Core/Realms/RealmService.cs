using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Realms.Commands;
using Krakenar.Core.Realms.Queries;
using Logitar.CQRS;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Realms;

public class RealmService : IRealmService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IRealmService, RealmService>();
    services.AddTransient<ICommandHandler<CreateOrReplaceRealmCommand, CreateOrReplaceRealmResult>, CreateOrReplaceRealmCommandHandler>();
    services.AddTransient<IQueryHandler<ReadRealmQuery, RealmDto?>, ReadRealmQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public RealmService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceRealmResult> CreateOrReplaceAsync(CreateOrReplaceRealmPayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceRealmCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<RealmDto?> ReadAsync(Guid? id, string? uniqueSlug, IRequestOptions? options)
  {
    ReadRealmQuery query = new(id, uniqueSlug);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }
}
