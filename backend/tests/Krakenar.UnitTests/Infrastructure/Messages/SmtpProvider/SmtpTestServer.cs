using System.Net.Sockets;

namespace Krakenar.Infrastructure.Messages.SmtpProvider;

internal sealed class SmtpTestServer : IAsyncDisposable
{
  private readonly TcpListener _listener;
  private readonly CancellationTokenSource _cts = new();
  private readonly Task _acceptLoop;
  private readonly TaskCompletionSource _messageReceived = new(TaskCreationOptions.RunContinuationsAsynchronously);

  public string Host { get; } = "127.0.0.1";
  public ushort Port { get; }
  public string? Username { get; private set; }
  public string? Password { get; private set; }
  public string? MailFrom { get; private set; }
  public List<string> Recipients { get; } = [];
  public string? Data { get; private set; }
  public bool Authenticated { get; private set; }
  public string ExpectedUsername { get; set; } = "mailer";
  public string ExpectedPassword { get; set; } = "smtp-pass";
  public string? RejectRecipient { get; set; }

  private SmtpTestServer(TcpListener listener, ushort port)
  {
    _listener = listener;
    Port = port;
    _acceptLoop = AcceptLoopAsync();
  }

  public static SmtpTestServer Start()
  {
    TcpListener listener = new(IPAddress.Loopback, 0);
    listener.Start();
    ushort port = (ushort)((IPEndPoint)listener.LocalEndpoint).Port;
    return new SmtpTestServer(listener, port);
  }

  public Task WaitForMessageAsync(CancellationToken cancellationToken = default)
    => _messageReceived.Task.WaitAsync(cancellationToken);

  public async ValueTask DisposeAsync()
  {
    await _cts.CancelAsync();
    _listener.Stop();
    try
    {
      await _acceptLoop;
    }
    catch (OperationCanceledException)
    {
    }
    catch (ObjectDisposedException)
    {
    }
    _cts.Dispose();
  }

  private async Task AcceptLoopAsync()
  {
    while (!_cts.IsCancellationRequested)
    {
      TcpClient client;
      try
      {
        client = await _listener.AcceptTcpClientAsync(_cts.Token);
      }
      catch (OperationCanceledException)
      {
        break;
      }
      catch (ObjectDisposedException)
      {
        break;
      }
      catch (SocketException)
      {
        break;
      }

      _ = HandleClientAsync(client);
    }
  }

  private async Task HandleClientAsync(TcpClient client)
  {
    using (client)
    {
      await using NetworkStream stream = client.GetStream();
      using StreamReader reader = new(stream, Encoding.ASCII, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
      await using StreamWriter writer = new(stream, Encoding.ASCII, bufferSize: 1024, leaveOpen: true) { NewLine = "\r\n", AutoFlush = true };

      await writer.WriteLineAsync("220 localhost ESMTP");

      string? pendingAuth = null;
      bool waitingLoginUsername = false;
      bool waitingLoginPassword = false;

      while (!_cts.IsCancellationRequested)
      {
        string? line = await reader.ReadLineAsync(_cts.Token);
        if (line is null)
        {
          break;
        }

        if (pendingAuth is not null)
        {
          DecodePlain(line);
          pendingAuth = null;
          Authenticated = CredentialsMatch();
          await writer.WriteLineAsync(Authenticated ? "235 2.7.0 Authentication successful" : "535 5.7.8 Authentication failed");
          continue;
        }

        if (waitingLoginUsername)
        {
          Username = DecodeBase64(line);
          waitingLoginUsername = false;
          waitingLoginPassword = true;
          await writer.WriteLineAsync("334 UGFzc3dvcmQ6");
          continue;
        }

        if (waitingLoginPassword)
        {
          Password = DecodeBase64(line);
          waitingLoginPassword = false;
          Authenticated = CredentialsMatch();
          await writer.WriteLineAsync(Authenticated ? "235 2.7.0 Authentication successful" : "535 5.7.8 Authentication failed");
          continue;
        }

        if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) || line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
        {
          await writer.WriteLineAsync("250-localhost greets you");
          await writer.WriteLineAsync("250-AUTH PLAIN LOGIN");
          await writer.WriteLineAsync("250 OK");
          continue;
        }

        if (line.StartsWith("AUTH PLAIN", StringComparison.OrdinalIgnoreCase))
        {
          string[] parts = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
          if (parts.Length == 3)
          {
            DecodePlain(parts[2]);
            Authenticated = CredentialsMatch();
            await writer.WriteLineAsync(Authenticated ? "235 2.7.0 Authentication successful" : "535 5.7.8 Authentication failed");
          }
          else
          {
            pendingAuth = "PLAIN";
            await writer.WriteLineAsync("334 ");
          }
          continue;
        }

        if (line.Equals("AUTH LOGIN", StringComparison.OrdinalIgnoreCase))
        {
          waitingLoginUsername = true;
          await writer.WriteLineAsync("334 VXNlcm5hbWU6");
          continue;
        }

        if (line.StartsWith("MAIL FROM:", StringComparison.OrdinalIgnoreCase))
        {
          MailFrom = ExtractAddress(line["MAIL FROM:".Length..]);
          await writer.WriteLineAsync("250 OK");
          continue;
        }

        if (line.StartsWith("RCPT TO:", StringComparison.OrdinalIgnoreCase))
        {
          string recipient = ExtractAddress(line["RCPT TO:".Length..]);
          if (RejectRecipient is not null && recipient.Equals(RejectRecipient, StringComparison.OrdinalIgnoreCase))
          {
            await writer.WriteLineAsync("550 5.1.1 Recipient rejected");
          }
          else
          {
            Recipients.Add(recipient);
            await writer.WriteLineAsync("250 OK");
          }
          continue;
        }

        if (line.Equals("DATA", StringComparison.OrdinalIgnoreCase))
        {
          await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
          StringBuilder data = new();
          while (true)
          {
            string? dataLine = await reader.ReadLineAsync(_cts.Token);
            if (dataLine is null || dataLine == ".")
            {
              break;
            }
            if (dataLine.StartsWith('.'))
            {
              dataLine = dataLine[1..];
            }
            data.Append(dataLine).Append("\r\n");
          }
          Data = data.ToString();
          await writer.WriteLineAsync("250 2.0.0 OK");
          _messageReceived.TrySetResult();
          continue;
        }

        if (line.Equals("QUIT", StringComparison.OrdinalIgnoreCase))
        {
          await writer.WriteLineAsync("221 2.0.0 Bye");
          break;
        }

        if (line.Equals("RSET", StringComparison.OrdinalIgnoreCase) || line.Equals("NOOP", StringComparison.OrdinalIgnoreCase))
        {
          await writer.WriteLineAsync("250 OK");
          continue;
        }

        await writer.WriteLineAsync("250 OK");
      }
    }
  }

  private bool CredentialsMatch()
    => string.Equals(Username, ExpectedUsername, StringComparison.Ordinal)
      && string.Equals(Password, ExpectedPassword, StringComparison.Ordinal);

  private void DecodePlain(string payload)
  {
    string decoded = DecodeBase64(payload);
    string[] parts = decoded.Split('\0');
    if (parts.Length >= 3)
    {
      Username = parts[1];
      Password = parts[2];
    }
  }

  private static string DecodeBase64(string value)
  {
    try
    {
      return Encoding.UTF8.GetString(Convert.FromBase64String(value));
    }
    catch (FormatException)
    {
      return string.Empty;
    }
  }

  private static string ExtractAddress(string value)
  {
    string trimmed = value.Trim();
    int start = trimmed.IndexOf('<');
    int end = trimmed.IndexOf('>');
    if (start >= 0 && end > start)
    {
      return trimmed[(start + 1)..end];
    }
    return trimmed;
  }
}
