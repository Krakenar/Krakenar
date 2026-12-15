using FluentValidation;
using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Passwords;
using Krakenar.Core.Tokens;
using Krakenar.Infrastructure.Encryption;
using Krakenar.Infrastructure.Messages;
using Krakenar.Infrastructure.Passwords;
using Krakenar.Infrastructure.Passwords.Argon2id;
using Krakenar.Infrastructure.Passwords.Pbkdf2;
using Krakenar.Infrastructure.Tokens;
using Logitar;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Krakenar.Infrastructure;

public static class DependencyInjectionExtensions
{
  public static IServiceCollection AddKrakenarInfrastructure(this IServiceCollection services)
  {
    services.AddOptions<EncryptionSettings>()
      .BindConfiguration(EncryptionSettings.SectionKey)
      .PostConfigure(settings => settings.Key = EnvironmentHelper.GetString("ENCRYPTION_KEY", settings.Key))
      .ValidateWith(new EncryptionSettings.Validator())
      .ValidateOnStart();

    services.AddOptions<Argon2idSettings>()
      .BindConfiguration(Argon2idSettings.SectionKey)
      .ValidateWith(new Argon2idSettings.Validator())
      .ValidateOnStart();
    services.AddSingleton<IPasswordStrategy, Argon2idStrategy>();

    services.AddOptions<Pbkdf2Settings>()
      .BindConfiguration(Pbkdf2Settings.SectionKey)
      .ValidateWith(new Pbkdf2Settings.Validator())
      .ValidateOnStart();
    services.AddSingleton<IPasswordStrategy, Pbkdf2Strategy>();

    return services
      .AddSingleton<IEncryptionManager, EncryptionManager>()
      .AddSingleton<IEventSerializer, EventSerializer>()
      .AddSingleton<IMessageManager, MessageManager>()
      .AddSingleton<IPasswordManager, PasswordManager>()
      .AddScoped<ITokenManager, TokenManager>();
  }

  public static OptionsBuilder<T> ValidateWith<T>(this OptionsBuilder<T> builder, IValidator<T> validator) where T : class
  {
    builder.Services.AddSingleton<IValidateOptions<T>>(new FluentValidationOptionsValidator<T>(validator));
    return builder;
  }
}
