using Krakenar.Client.ApiKeys;
using Krakenar.Client.Configuration;
using Krakenar.Client.Contents;
using Krakenar.Client.Dashboard;
using Krakenar.Client.Fields;
using Krakenar.Client.Localization;
using Krakenar.Client.Messages;
using Krakenar.Client.Passwords;
using Krakenar.Client.Realms;
using Krakenar.Client.Roles;
using Krakenar.Client.Senders;
using Krakenar.Client.Sessions;
using Krakenar.Client.Templates;
using Krakenar.Client.Tokens;
using Krakenar.Client.Users;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Configuration;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Dashboard;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Passwords;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Templates;
using Krakenar.Contracts.Tokens;
using Krakenar.Contracts.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Client;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarClient(this IServiceCollection services, IConfiguration configuration)
  {
    return services.AddKrakenarClient(KrakenarSettings.Initialize(configuration));
  }
  public static IServiceCollection AddKrakenarClient(this IServiceCollection services, KrakenarSettings settings)
  {
    return services
      .AddHttpClient()
      .AddSingleton(settings)
      .AddSingleton<IApiKeyService, ApiKeyClient>()
      .AddSingleton<IConfigurationService, ConfigurationClient>()
      .AddSingleton<IContentService, ContentClient>()
      .AddSingleton<IContentTypeService, ContentTypeClient>()
      .AddSingleton<IPublishedContentService, PublishedContentClient>()
      .AddSingleton<IDashboardService, DashboardClient>()
      .AddSingleton<IFieldDefinitionService, FieldDefinitionClient>()
      .AddSingleton<IFieldTypeService, FieldTypeClient>()
      .AddSingleton<ILanguageService, LanguageClient>()
      .AddSingleton<IMessageService, MessageClient>()
      .AddSingleton<IOneTimePasswordService, OneTimePasswordClient>()
      .AddSingleton<IRealmService, RealmClient>()
      .AddSingleton<IRoleService, RoleClient>()
      .AddSingleton<ISenderService, SenderClient>()
      .AddSingleton<ISessionService, SessionClient>()
      .AddSingleton<ITemplateService, TemplateClient>()
      .AddSingleton<ITokenService, TokenClient>()
      .AddSingleton<IUserService, UserClient>();
  }
}
