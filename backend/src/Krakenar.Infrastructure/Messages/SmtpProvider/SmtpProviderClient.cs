using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using MailKit;
using MimeKit;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace Krakenar.Infrastructure.Messages.SmtpProvider;

internal sealed class SmtpProviderClient : IMessageClient
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly SmtpSettings _settings;

  public SmtpProviderClient(IEncryptionManager encryptionManager, SmtpSettings settings)
  {
    _encryptionManager = encryptionManager;
    _settings = settings;
  }

  public async Task<IReadOnlyDictionary<string, string>> SendAsync(Message message, Sender sender, CancellationToken cancellationToken)
  {
    SmtpProviderSettings settings = (SmtpProviderSettings)sender.Settings;

    using Activity? activity = KrakenarActivity.Start("SMTP", ActivityKind.Client);
    activity?.SetTag("messaging.system.name", "smtp");
    activity?.SetTag("messaging.operation.name", "send");
    activity?.SetTag("server.address", settings.Host);
    activity?.SetTag("server.port", (int)settings.Port);

    TimeSpan timeoutDelay = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
    using CancellationTokenSource timeoutCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeoutCancellation.CancelAfter(timeoutDelay);

    try
    {
      using SmtpClient client = new()
      {
        Timeout = (int)timeoutDelay.TotalMilliseconds
      };
      await ExecuteAsync("connect", () => client.ConnectAsync(settings.Host, settings.Port, SmtpProviderHelper.GetSecureSocketOptions(settings.Security), timeoutCancellation.Token));
      await ExecuteAsync("authenticate", () => client.AuthenticateAsync(settings.Username, _encryptionManager.Decrypt(settings.Password), timeoutCancellation.Token));

      MimeMessage mimeMessage = SmtpProviderHelper.ToMimeMessage(message, sender, _encryptionManager.Decrypt(message.Body.Text));
      SendResult result = await ExecuteAsync("send", () => client.SendAsync(mimeMessage, timeoutCancellation.Token));

      try
      {
        await ExecuteAsync("disconnect", () => client.DisconnectAsync(quit: true, timeoutCancellation.Token));
      }
      catch (Exception)
      {
      }

      return new Dictionary<string, string>
      {
        ["Response"] = result.ResponseText,
        ["AcceptedRecipients"] = result.AcceptedRecipients.Count.ToString("D", CultureInfo.InvariantCulture),
        ["RejectedRecipients"] = result.RejectedRecipients.Count.ToString("D", CultureInfo.InvariantCulture)
      }.AsReadOnly();
    }
    catch (OperationCanceledException exception) when (timeoutCancellation.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
    {
      TimeoutException timeout = new($"The SMTP operation timed out after {timeoutDelay}.", exception);
      KrakenarActivity.Fail(activity, timeout);
      throw timeout;
    }
    catch (Exception exception)
    {
      KrakenarActivity.Fail(activity, exception);
      throw;
    }
  }

  private static async Task ExecuteAsync(string operation, Func<Task> action)
  {
    await ExecuteAsync(operation, async () =>
    {
      await action();
      return true;
    });
  }

  private static async Task<T> ExecuteAsync<T>(string operation, Func<Task<T>> action)
  {
    using Activity? activity = KrakenarActivity.Start($"SMTP {operation}");
    activity?.SetTag("krakenar.smtp.operation", operation);

    long started = Stopwatch.GetTimestamp();
    try
    {
      T result = await action();
      SmtpMetrics.Record(operation, Stopwatch.GetElapsedTime(started), succeeded: true);
      return result;
    }
    catch (Exception exception)
    {
      SmtpMetrics.Record(operation, Stopwatch.GetElapsedTime(started), succeeded: false);
      KrakenarActivity.Fail(activity, exception);
      throw;
    }
  }
}
