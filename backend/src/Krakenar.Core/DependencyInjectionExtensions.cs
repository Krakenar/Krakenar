using Krakenar.Core.ApiKeys;
using Krakenar.Core.Configuration;
using Krakenar.Core.Contents;
using Krakenar.Core.Dashboard;
using Krakenar.Core.Fields;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Passwords;
using Krakenar.Core.Permissions;
using Krakenar.Core.Platform.Commands;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Senders;
using Krakenar.Core.Sessions;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Logitar.CQRS;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core;

public static class DependencyInjectionExtensions // TODO(fpion): reimplement Logitar.CQRS
{
  public static IServiceCollection AddKrakenarCore(this IServiceCollection services)
  {
    ApiKeyService.Register(services);
    ConfigurationService.Register(services);
    ContentService.Register(services);
    ContentTypeService.Register(services);
    DashboardService.Register(services);
    FieldDefinitionService.Register(services);
    FieldTypeService.Register(services);
    LanguageService.Register(services);
    MessageService.Register(services);
    OneTimePasswordService.Register(services);
    PermissionService.Register(services);
    PublishedContentService.Register(services);
    RealmService.Register(services);
    RoleService.Register(services);
    SenderService.Register(services);
    SessionService.Register(services);
    TemplateService.Register(services);
    TokenService.Register(services);
    UserService.Register(services);
    return services
      .AddSingleton(serviceProvider => PasswordSettings.Initialize(serviceProvider.GetRequiredService<IConfiguration>()))
      .AddSingleton(serviceProvider => RetrySettings.Initialize(serviceProvider.GetRequiredService<IConfiguration>()))
      .AddSingleton(serviceProvider => UniqueNameSettings.Initialize(serviceProvider.GetRequiredService<IConfiguration>()))
      .AddTransient<ICommandBus, CommandBus>()
      .AddTransient<IQueryBus, QueryBus>()
      .AddTransient<ICommandHandler<InitializePlatformCommand, Unit>, InitializePlatformCommandHandler>();
  }
}
