using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Realms.Commands;
using Krakenar.Core.Realms.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Realms;

public class RealmService : IRealmService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IRealmService, RealmService>();
    services.AddTransient<IRealmManager, RealmManager>();
    services.AddTransient<ICommandHandler<CreateOrReplaceRealmCommand, CreateOrReplaceRealmResult>, CreateOrReplaceRealmCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteRealmCommand, RealmDto>, DeleteRealmCommandHandler>();
    services.AddTransient<ICommandHandler<RotateRealmSigningKeyCommand, RealmDto>, RotateRealmSigningKeyCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateRealmCommand, RealmDto>, UpdateRealmCommandHandler>();
    services.AddTransient<IQueryHandler<ReadRealmQuery, RealmDto?>, ReadRealmQueryHandler>();
    services.AddTransient<IQueryHandler<SearchRealmsQuery, SearchResults<RealmDto>>, SearchRealmsQueryHandler>();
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

  public virtual async Task<RealmDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteRealmCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<RealmDto?> ReadAsync(Guid? id, string? uniqueSlug, IRequestOptions? options)
  {
    ReadRealmQuery query = new(id, uniqueSlug);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<RealmDto> RotateSigningKeyAsync(Guid id, IRequestOptions? options)
  {
    RotateRealmSigningKeyCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<RealmDto>> SearchAsync(SearchRealmsPayload payload, IRequestOptions? options)
  {
    SearchRealmsQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<RealmDto> UpdateAsync(Guid id, UpdateRealmPayload payload, IRequestOptions? options)
  {
    UpdateRealmCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
