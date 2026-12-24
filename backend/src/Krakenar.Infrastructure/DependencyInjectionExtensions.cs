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

namespace Krakenar.Infrastructure;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarInfrastructure(this IServiceCollection services)
  {
    return services
      .AddHostedService<PurgeTokenBlacklistBackgroundService>()
      .AddHostedService<PublishOutboxEventsBackgroundService>()
      .AddHostedService<SendMessagesBackgroundService>()
      .AddHttpClient()
      .AddSingleton(serviceProvider => Argon2idSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => EncryptionSettings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton(serviceProvider => Pbkdf2Settings.Initialize(serviceProvider.GetService<IConfiguration>()))
      .AddSingleton<IEncryptionManager, EncryptionManager>()
      .AddSingleton<IEventSerializer, EventSerializer>()
      .AddSingleton<IMessageManager, MessageManager>()
      .AddSingleton<IPasswordManager, PasswordManager>()
      .AddSingleton<IPasswordStrategy, Argon2idStrategy>()
      .AddSingleton<IPasswordStrategy, Pbkdf2Strategy>()
      .AddKeyedSingleton<IMessageClient, MailgunClient>(SenderProvider.Mailgun)
      .AddKeyedSingleton<IMessageClient, SendGridClient>(SenderProvider.SendGrid)
      .AddKeyedSingleton<IMessageClient, SmtpProviderClient>(SenderProvider.SmtpProvider)
      .AddKeyedSingleton<IMessageClient, TwilioClient>(SenderProvider.Twilio)
      .AddScoped<IEventBus, EventBus>()
      .AddScoped<IMessageProcessor, MessageProcessor>()
      .AddScoped<IMessageWorker, MessageWorker>()
      .AddScoped<ITokenManager, TokenManager>();
  }
}
