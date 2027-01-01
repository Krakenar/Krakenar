using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Passwords;
using Krakenar.Core.Tokens;
using Krakenar.Infrastructure.Encryption;
using Krakenar.Infrastructure.Events;
using Krakenar.Infrastructure.Messages;
using Krakenar.Infrastructure.Messages.Mailgun;
using Krakenar.Infrastructure.Messages.SendGrid;
using Krakenar.Infrastructure.Messages.SmtpProvider;
using Krakenar.Infrastructure.Messages.Twilio;
using Krakenar.Infrastructure.Passwords;
using Krakenar.Infrastructure.Passwords.Argon2id;
using Krakenar.Infrastructure.Passwords.Pbkdf2;
using Krakenar.Infrastructure.Tokens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace Krakenar.Infrastructure;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarInfrastructure(this IServiceCollection services)
  {
    return services
      .AddJobs()
      .AddSingleton(serviceProvider => Argon2idSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => DatabaseSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => EncryptionSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => HttpSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => Pbkdf2Settings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => SmtpSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton<IEncryptionManager, EncryptionManager>()
      .AddSingleton<IEventSerializer, EventSerializer>()
      .AddSingleton<IPasswordManager, PasswordManager>()
      .AddSingleton<ITemplateRenderer, TemplateRenderer>()
      .AddKeyedSingleton<IPasswordStrategy, Argon2idStrategy>(Argon2idPassword.Key)
      .AddKeyedSingleton<IPasswordStrategy, Pbkdf2Strategy>(Pbkdf2Password.Key)
      .AddKeyedSingleton<IMessageClient, SmtpProviderClient>(SenderProvider.SmtpProvider)
      .AddHttpMessageClient<MailgunClient>(SenderProvider.Mailgun)
      .AddHttpMessageClient<SendGridClient>(SenderProvider.SendGrid)
      .AddHttpMessageClient<TwilioClient>(SenderProvider.Twilio)
      .AddScoped<IEventBus, EventBus>()
      .AddScoped<IMessageProcessor, MessageProcessor>()
      .AddScoped<IMessageWorker, MessageWorker>()
      .AddScoped<ITokenManager, TokenManager>()
      .ConfigureHttpClientDefaults(builder => builder.ConfigureHttpClient(ConfigureHttpClientTimeout));
  }

  private static IServiceCollection AddHttpMessageClient<TClient>(this IServiceCollection services, SenderProvider provider)
    where TClient : class, IMessageClient
  {
    services.AddHttpClient<TClient>(ConfigureHttpClientTimeout);
    return services.AddKeyedTransient<IMessageClient>(provider, (serviceProvider, _) => serviceProvider.GetRequiredService<TClient>());
  }

  private static void ConfigureHttpClientTimeout(IServiceProvider serviceProvider, HttpClient client)
  {
    HttpSettings settings = serviceProvider.GetRequiredService<HttpSettings>();
    client.Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds);
  }

  private static IServiceCollection AddJobs(this IServiceCollection services)
  {
    services.AddQuartz(quartz =>
    {
      quartz.ScheduleJob<PublishOutboxEventsJob>(trigger => trigger
        .WithIdentity(nameof(PublishOutboxEventsJob))
        .StartNow()
        .WithSimpleSchedule(schedule => schedule.WithInterval(TimeSpan.FromSeconds(1)).RepeatForever()));
      quartz.ScheduleJob<SendMessagesJob>(trigger => trigger
        .WithIdentity(nameof(SendMessagesJob))
        .StartNow()
        .WithSimpleSchedule(schedule => schedule.WithInterval(TimeSpan.FromSeconds(5)).RepeatForever()));
      quartz.ScheduleJob<PurgeTokenBlacklistJob>(trigger => trigger
        .WithIdentity(nameof(PurgeTokenBlacklistJob))
        .StartNow()
        .WithSimpleSchedule(schedule => schedule.WithInterval(TimeSpan.FromHours(1)).RepeatForever()));
    });
    return services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
  }
}
