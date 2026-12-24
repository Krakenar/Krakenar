using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Localization.Commands;
using Krakenar.Core.Localization.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Localization;

public class LanguageService : ILanguageService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<ILanguageService, LanguageService>();
    services.AddTransient<ILanguageManager, LanguageManager>();
    services.AddTransient<ICommandHandler<CreateOrReplaceLanguageCommand, CreateOrReplaceLanguageResult>, CreateOrReplaceLanguageCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteLanguageCommand, LanguageDto>, DeleteLanguageCommandHandler>();
    services.AddTransient<ICommandHandler<SetDefaultLanguageCommand, LanguageDto>, SetDefaultLanguageCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateLanguageTranslationsCommand, LanguageDto>, UpdateLanguageTranslationsCommandHandler>();
    services.AddTransient<IQueryHandler<ReadLanguageQuery, LanguageDto?>, ReadLanguageQueryHandler>();
    services.AddTransient<IQueryHandler<SearchLanguagesQuery, SearchResults<LanguageDto>>, SearchLanguagesQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public LanguageService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceLanguageResult> CreateOrReplaceAsync(CreateOrReplaceLanguagePayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceLanguageCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<LanguageDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteLanguageCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<LanguageDto?> ReadAsync(Guid? id, string? locale, bool isDefault, IRequestOptions? options)
  {
    ReadLanguageQuery query = new(id, locale, isDefault);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<LanguageDto>> SearchAsync(SearchLanguagesPayload payload, IRequestOptions? options)
  {
    SearchLanguagesQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<LanguageDto> SetDefaultAsync(Guid id, IRequestOptions? options)
  {
    SetDefaultLanguageCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<LanguageDto> UpdateTranslationsAsync(Guid id, UpdateLanguageTranslationsPayload payload, IRequestOptions? options)
  {
    UpdateLanguageTranslationsCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
