namespace Krakenar;

internal sealed class AlternateHostOptions
{
  public string Title { get; init; } = "Krakenar API";
  public string Version { get; init; } = "3.0.0";
  public string BasePath { get; init; } = "admin";
  public bool EnableBasicAuthentication { get; init; } = true;
  public bool EnableSwagger { get; init; } = true;
  public bool ExposeErrorDetail { get; init; }
  public bool CorsAllowAnyOrigin { get; init; }
  public string? CorsAllowedOrigin { get; init; } = AlternateHost.AllowedOrigin;
  public bool CorsAllowAnyMethod { get; init; } = true;
  public string[] CorsAllowedMethods { get; init; } = [];
  public bool CorsAllowAnyHeader { get; init; } = true;
  public string[] CorsAllowedHeaders { get; init; } = [];
  public bool CorsAllowCredentials { get; init; }
  public bool HstsEnabled { get; init; } = true;
  public bool RefreshTokenHttpOnly { get; init; } = true;
  public bool RefreshTokenSecure { get; init; } = true;
  public string[] ForwardedKnownProxies { get; init; } = [];
}

internal sealed class AlternateHost : IAsyncDisposable
{
  public const string AllowedOrigin = "https://example.com";

  private readonly Process _process;
  private readonly StringBuilder _output;
  private readonly string _contentRoot;

  public Uri HttpBaseAddress { get; }
  public Uri HttpsBaseAddress { get; }
  public AlternateHostOptions Options { get; }

  private AlternateHost(Process process, StringBuilder output, Uri httpBaseAddress, Uri httpsBaseAddress, AlternateHostOptions options, string contentRoot)
  {
    _process = process;
    _output = output;
    _contentRoot = contentRoot;
    HttpBaseAddress = httpBaseAddress;
    HttpsBaseAddress = httpsBaseAddress;
    Options = options;
  }

  public static Task<AlternateHost> StartAsync(CancellationToken cancellationToken = default)
    => StartAsync(new AlternateHostOptions { CorsAllowCredentials = true }, cancellationToken);

  public static async Task<AlternateHost> StartAsync(AlternateHostOptions options, CancellationToken cancellationToken = default)
  {
    string directory = AppContext.BaseDirectory;
    string assemblyPath = Path.Combine(directory, "Krakenar.Host.dll");
    if (!File.Exists(assemblyPath))
    {
      throw new InvalidOperationException($"The alternate host assembly was not found at '{assemblyPath}'.");
    }

    int httpPort = GetFreePort();
    int httpsPort = GetFreePort();
    Uri httpBaseAddress = new($"http://127.0.0.1:{httpPort}");
    Uri httpsBaseAddress = new($"https://127.0.0.1:{httpsPort}");
    string contentRoot = CreateIsolatedContentRoot(directory);

    ProcessStartInfo startInfo = new()
    {
      FileName = "dotnet",
      WorkingDirectory = directory,
      UseShellExecute = false,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      CreateNoWindow = true
    };
    startInfo.ArgumentList.Add(assemblyPath);
    startInfo.ArgumentList.Add($"--contentRoot={contentRoot}");
    string webRoot = Path.Combine(directory, "wwwroot");
    if (Directory.Exists(webRoot))
    {
      startInfo.ArgumentList.Add($"--webroot={webRoot}");
    }
    startInfo.ArgumentList.Add($"--Admin:Title={options.Title}");
    startInfo.ArgumentList.Add($"--Admin:Version={options.Version}");
    startInfo.ArgumentList.Add($"--Admin:BasePath={options.BasePath}");
    startInfo.ArgumentList.Add($"--Admin:EnableBasicAuthentication={options.EnableBasicAuthentication}");
    startInfo.ArgumentList.Add($"--Admin:EnableSwagger={options.EnableSwagger}");
    startInfo.ArgumentList.Add($"--Admin:ExposeErrorDetail={options.ExposeErrorDetail}");
    startInfo.ArgumentList.Add($"--Cors:AllowAnyOrigin={options.CorsAllowAnyOrigin}");
    startInfo.ArgumentList.Add($"--Cors:AllowAnyMethod={options.CorsAllowAnyMethod}");
    startInfo.ArgumentList.Add($"--Cors:AllowAnyHeader={options.CorsAllowAnyHeader}");
    startInfo.ArgumentList.Add($"--Cors:AllowCredentials={options.CorsAllowCredentials}");
    if (!options.CorsAllowAnyOrigin && !string.IsNullOrWhiteSpace(options.CorsAllowedOrigin))
    {
      startInfo.ArgumentList.Add($"--Cors:AllowedOrigins:0={options.CorsAllowedOrigin}");
    }
    if (!options.CorsAllowAnyMethod)
    {
      for (int i = 0; i < options.CorsAllowedMethods.Length; i++)
      {
        startInfo.ArgumentList.Add($"--Cors:AllowedMethods:{i}={options.CorsAllowedMethods[i]}");
      }
    }
    if (!options.CorsAllowAnyHeader)
    {
      for (int i = 0; i < options.CorsAllowedHeaders.Length; i++)
      {
        startInfo.ArgumentList.Add($"--Cors:AllowedHeaders:{i}={options.CorsAllowedHeaders[i]}");
      }
    }
    startInfo.ArgumentList.Add("--ForwardedHeaders:ForwardLimit=1");
    startInfo.ArgumentList.Add($"--Hsts:IsEnabled={options.HstsEnabled}");
    startInfo.ArgumentList.Add("--Hsts:MaxAge=30.00:00:00");
    startInfo.ArgumentList.Add($"--Cookies:RefreshToken:HttpOnly={options.RefreshTokenHttpOnly}");
    startInfo.ArgumentList.Add($"--Cookies:RefreshToken:Secure={options.RefreshTokenSecure}");
    for (int i = 0; i < options.ForwardedKnownProxies.Length; i++)
    {
      startInfo.ArgumentList.Add($"--ForwardedHeaders:KnownProxies:{i}={options.ForwardedKnownProxies[i]}");
    }
    startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
    startInfo.Environment["ASPNETCORE_URLS"] = $"{httpBaseAddress};{httpsBaseAddress}";
    startInfo.Environment["ASPNETCORE_HTTPS_PORTS"] = httpsPort.ToString(CultureInfo.InvariantCulture);

    Process process;
    try
    {
      process = Process.Start(startInfo) ?? throw new InvalidOperationException("The alternate host process could not be started.");
    }
    catch
    {
      DeleteDirectory(contentRoot);
      throw;
    }
    StringBuilder output = new();
    process.OutputDataReceived += (_, e) => Append(output, e.Data);
    process.ErrorDataReceived += (_, e) => Append(output, e.Data);
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();

    AlternateHost host = new(process, output, httpBaseAddress, httpsBaseAddress, options, contentRoot);
    try
    {
      await host.WaitUntilReadyAsync(cancellationToken);
      return host;
    }
    catch
    {
      await host.DisposeAsync();
      throw;
    }
  }

  public static HttpClient CreateClient(Uri baseAddress, bool allowAutoRedirect = true)
  {
    HttpClientHandler handler = new()
    {
      AllowAutoRedirect = allowAutoRedirect,
      ServerCertificateCustomValidationCallback = static (_, _, _, _) => true
    };
    return new HttpClient(handler)
    {
      BaseAddress = baseAddress
    };
  }

  public async ValueTask DisposeAsync()
  {
    try
    {
      if (!_process.HasExited)
      {
        _process.Kill(entireProcessTree: true);
        await _process.WaitForExitAsync();
      }
    }
    catch (InvalidOperationException)
    {
    }
    finally
    {
      _process.Dispose();
      DeleteDirectory(_contentRoot);
    }
  }

  private static string CreateIsolatedContentRoot(string directory)
  {
    string contentRoot = Path.Combine(Path.GetTempPath(), $"krakenar-e2e-{Guid.NewGuid():N}");
    Directory.CreateDirectory(contentRoot);

    string appsettings = Path.Combine(directory, "appsettings.json");
    if (File.Exists(appsettings))
    {
      File.Copy(appsettings, Path.Combine(contentRoot, "appsettings.json"));
    }

    string development = Path.Combine(directory, "appsettings.Development.json");
    if (File.Exists(development))
    {
      JsonNode developmentSettings = JsonNode.Parse(File.ReadAllText(development)) ?? new JsonObject();
      developmentSettings.AsObject().Remove("Cors");
      File.WriteAllText(Path.Combine(contentRoot, "appsettings.Development.json"), developmentSettings.ToJsonString());
    }

    return contentRoot;
  }

  private static void DeleteDirectory(string path)
  {
    try
    {
      if (Directory.Exists(path))
      {
        Directory.Delete(path, recursive: true);
      }
    }
    catch (IOException)
    {
    }
    catch (UnauthorizedAccessException)
    {
    }
  }

  private async Task WaitUntilReadyAsync(CancellationToken cancellationToken)
  {
    using HttpClient httpClient = CreateClient(HttpsBaseAddress);
    DateTime timeout = DateTime.UtcNow.AddSeconds(60);
    while (DateTime.UtcNow < timeout)
    {
      cancellationToken.ThrowIfCancellationRequested();
      if (_process.HasExited)
      {
        throw new InvalidOperationException($"The alternate host exited before becoming ready.{Environment.NewLine}{_output}");
      }

      try
      {
        using HttpResponseMessage response = await httpClient.GetAsync("/health", cancellationToken);
        if (response.IsSuccessStatusCode)
        {
          return;
        }
      }
      catch (HttpRequestException)
      {
      }
      catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
      {
      }

      await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
    }

    throw new TimeoutException($"The alternate host did not become ready.{Environment.NewLine}{_output}");
  }

  private static int GetFreePort()
  {
    TcpListener listener = new(IPAddress.Loopback, port: 0);
    listener.Start();
    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
    listener.Stop();
    return port;
  }

  private static void Append(StringBuilder output, string? line)
  {
    if (line is not null)
    {
      lock (output)
      {
        output.AppendLine(line);
      }
    }
  }
}
