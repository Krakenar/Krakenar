using Krakenar.Core;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Contents;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Dashboard;
using Krakenar.Core.Fields;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Senders;
using Krakenar.Core.Sessions;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore.Actors;
using Krakenar.EntityFrameworkCore.Events;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Queriers;
using Krakenar.EntityFrameworkCore.Repositories;
using Krakenar.EntityFrameworkCore.Tokens;
using Krakenar.Infrastructure.Actors;
using Krakenar.Infrastructure.Events;
using Krakenar.Infrastructure.Tokens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.EntityFrameworkCore;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarEntityFrameworkCore(this IServiceCollection services)
  {
    return services
      .AddProjectors()
      .AddQueriers()
      .AddRepositories()
      .AddSingleton(serviceProvider => OutboxSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddScoped<IActorService, ActorService>()
      .AddScoped<ICommandHandler<MigrateDatabaseCommand, Unit>, MigrateDatabaseCommandHandler>()
      .AddScoped<IEventStore, EventStore>()
      .AddScoped<IOutboxProcessor, OutboxProcessor>()
      .AddScoped<IOutboxWorker, OutboxWorker>()
      .AddScoped<ITokenBlacklist, TokenBlacklist>()
      .AddScoped<ITransactionManager, TransactionManager>();
  }

  private static IServiceCollection AddProjectors(this IServiceCollection services)
  {
    return services
      .AddScoped<IProjector<ApiKeyId>, ApiKeyEntityProjector>()
      .AddScoped<IProjector<ContentId>, ContentEntityProjector>()
      .AddScoped<IProjector<ContentTypeId>, ContentTypeEntityProjector>()
      .AddScoped<IProjector<FieldTypeId>, FieldTypeEntityProjector>()
      .AddScoped<IProjector<LanguageId>, LanguageEntityProjector>()
      .AddScoped<IProjector<MessageId>, MessageEntityProjector>()
      .AddScoped<IProjector<OneTimePasswordId>, OneTimePasswordEntityProjector>()
      .AddScoped<IProjector<RealmId>, RealmEntityProjector>()
      .AddScoped<IProjector<RoleId>, RoleEntityProjector>()
      .AddScoped<IProjector<SenderId>, SenderEntityProjector>()
      .AddScoped<IProjector<SessionId>, SessionEntityProjector>()
      .AddScoped<IProjector<TemplateId>, TemplateEntityProjector>()
      .AddScoped<IProjector<UserId>, UserEntityProjector>();
  }

  private static IServiceCollection AddQueriers(this IServiceCollection services)
  {
    return services
      .AddScoped<IApiKeyQuerier, ApiKeyQuerier>()
      .AddScoped<IContentQuerier, ContentQuerier>()
      .AddScoped<IContentTypeQuerier, ContentTypeQuerier>()
      .AddScoped<IDashboardQuerier, DashboardQuerier>()
      .AddScoped<IFieldTypeQuerier, FieldTypeQuerier>()
      .AddScoped<ILanguageQuerier, LanguageQuerier>()
      .AddScoped<IMessageQuerier, MessageQuerier>()
      .AddScoped<IOneTimePasswordQuerier, OneTimePasswordQuerier>()
      .AddScoped<IPublishedContentQuerier, PublishedContentQuerier>()
      .AddScoped<IRealmQuerier, RealmQuerier>()
      .AddScoped<IRoleQuerier, RoleQuerier>()
      .AddScoped<ISenderQuerier, SenderQuerier>()
      .AddScoped<ISessionQuerier, SessionQuerier>()
      .AddScoped<ITemplateQuerier, TemplateQuerier>()
      .AddScoped<IUserQuerier, UserQuerier>();
  }

  private static IServiceCollection AddRepositories(this IServiceCollection services)
  {
    return services
      .AddScoped<IApiKeyRepository, ApiKeyRepository>()
      .AddScoped<IContentRepository, ContentRepository>()
      .AddScoped<IContentTypeRepository, ContentTypeRepository>()
      .AddScoped<IFieldTypeRepository, FieldTypeRepository>()
      .AddScoped<ILanguageRepository, LanguageRepository>()
      .AddScoped<IMessageRepository, MessageRepository>()
      .AddScoped<IOneTimePasswordRepository, OneTimePasswordRepository>()
      .AddScoped<IRealmRepository, RealmRepository>()
      .AddScoped<IRoleRepository, RoleRepository>()
      .AddScoped<ISenderRepository, SenderRepository>()
      .AddScoped<ISessionRepository, SessionRepository>()
      .AddScoped<ITemplateRepository, TemplateRepository>()
      .AddScoped<IUserRepository, UserRepository>();
  }
}
