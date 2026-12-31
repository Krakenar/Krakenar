using System.Net.Sockets;

namespace Krakenar;

internal sealed class SilentTcpServer : IAsyncDisposable
{
  private readonly TcpListener _listener;
  private readonly CancellationTokenSource _cts = new();
  private readonly Task _acceptLoop;

  public ushort Port { get; }

  private SilentTcpServer(TcpListener listener, ushort port)
  {
    _listener = listener;
    Port = port;
    _acceptLoop = AcceptLoopAsync();
  }

  public static SilentTcpServer Start()
  {
    TcpListener listener = new(IPAddress.Loopback, 0);
    listener.Start();
    ushort port = (ushort)((IPEndPoint)listener.LocalEndpoint).Port;
    return new SilentTcpServer(listener, port);
  }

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
    List<TcpClient> clients = [];
    try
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

        clients.Add(client);
      }

      try
      {
        await Task.Delay(Timeout.InfiniteTimeSpan, _cts.Token);
      }
      catch (OperationCanceledException)
      {
      }
    }
    finally
    {
      foreach (TcpClient client in clients)
      {
        client.Dispose();
      }
    }
  }
}
