using Krakenar.Client;
using Krakenar.Client.Contents;
using Krakenar.Client.Localization;
using Krakenar.Client.Messages;
using Krakenar.Client.Realms;
using Krakenar.Client.Senders;
using Krakenar.Client.Templates;
using Krakenar.Client.Users;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Contracts.Templates;
using Krakenar.Contracts.Users;
using Krakenar.Host.Models.Account;

namespace Krakenar.Web;

[Collection(nameof(AlternateHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class ExceptionHandlerE2ETests : E2ETests
{
  private readonly AlternateHostFixture _alternateHost;

  public ExceptionHandlerE2ETests(AlternateHostFixture alternateHost) : base()
  {
    _alternateHost = alternateHost;
  }

  [Fact(DisplayName = "It should handle 400 Bad Request errors correctly.")]
  public async Task Given_ExceptionHandler_When_ValidationException_Then_400BadRequest()
  {
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, KrakenarSettings);

    CreateOrReplaceUserPayload payload = new("invalid!");
    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => users.CreateOrReplaceAsync(payload, id: null, RequestOptions));

    ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.BadRequest, "Bad Request",
      "https://tools.ietf.org/html/rfc9110#section-15.5.1", "Validation", "/api/users",
      "Validation failed.");

    ErrorDto error = problemDetails.Error!;
    Assert.Equal("Validation", error.Code);
    AssertValidationFailures(error, "UniqueName");
  }

  [Fact(DisplayName = "It should handle 401 Unauthorized errors correctly.")]
  public async Task Given_ExceptionHandler_When_UnauthorizedException_Then_401Unauthorized()
  {
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, KrakenarSettings);

    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => users.AuthenticateAsync(new AuthenticateUserPayload("admin", "wrong"), RequestOptions));

    ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.Unauthorized, "Unauthorized",
      "https://tools.ietf.org/html/rfc9110#section-15.5.2", "Incorrect User Password", "/api/users/authenticate",
      "The specified password did not match the user.");

    ErrorDto error = problemDetails.Error!;
    Assert.Equal("IncorrectUserPassword", error.Code);
    Assert.Equal(2, error.Data.Count);
    Assert.Null(GetDataString(error, "RealmId"));
    Assert.False(string.IsNullOrWhiteSpace(GetDataString(error, "UserId")));
  }

  [Fact(DisplayName = "It should handle 403 Forbidden errors correctly.")]
  public async Task Given_ExceptionHandler_When_PermissionDeniedException_Then_403Forbidden()
  {
    using HttpClient httpClient = new();
    PublishedContentClient contents = new(httpClient, WithoutAuthentication());

    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => contents.ReadAsync(Guid.NewGuid(), key: null, new RequestOptions { Subject = Guid.NewGuid().ToString() }));

    ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.Forbidden, "Forbidden",
      "https://tools.ietf.org/html/rfc9110#section-15.5.4", "Permission Denied", "/published",
      "The specified permission was denied.");

    ErrorDto error = problemDetails.Error!;
    Assert.Equal("PermissionDenied", error.Code);
    Assert.Equal("ImpersonateUser", GetDataString(error, "Action"));
    Assert.Null(GetDataString(error, "Subject"));
    Assert.Null(GetDataString(error, "Resource"));
    Assert.Null(GetDataString(error, "RealmId"));
    Assert.False(string.IsNullOrWhiteSpace(GetDataString(error, "Principal")));
  }

  [Fact(DisplayName = "It should handle 404 Not Found errors correctly.")]
  public async Task Given_ExceptionHandler_When_NotFoundException_Then_404NotFound()
  {
    using HttpClient httpClient = new();
    RealmClient realms = new(httpClient, KrakenarSettings);

    Guid id = Guid.Parse("00000000-0000-0000-0000-000000000001");
    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => realms.DeleteAsync(id, RequestOptions));

    ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.NotFound, "Not Found",
      "https://tools.ietf.org/html/rfc9110#section-15.5.5", "Entity Not Found", $"/api/realms/{id}",
      "The specified entity was not found.");

    ErrorDto error = problemDetails.Error!;
    Assert.Equal("EntityNotFound", error.Code);
    Assert.Equal(4, error.Data.Count);
    Assert.Null(GetDataString(error, "RealmId"));
    Assert.Equal("Realm", GetDataString(error, "EntityType"));
    Assert.Equal(id.ToString(), GetDataString(error, "AttemptedValue"));
    Assert.Equal("Id", GetDataString(error, "PropertyName"));
  }

  [Fact(DisplayName = "It should handle 409 Conflict errors correctly.")]
  public async Task Given_ExceptionHandler_When_ConflictException_Then_409Conflict()
  {
    using HttpClient httpClient = new();
    UserClient users = new(httpClient, KrakenarSettings);

    CreateOrReplaceUserPayload payload = new("admin");
    KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
      () => users.CreateOrReplaceAsync(payload, id: null, RequestOptions));

    ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.Conflict, "Conflict",
      "https://tools.ietf.org/html/rfc9110#section-15.5.10", "Unique Name Already Used", "/api/users",
      "The specified unique name is already used.");

    ErrorDto error = problemDetails.Error!;
    Assert.Equal("UniqueNameAlreadyUsed", error.Code);
    Assert.Equal(6, error.Data.Count);
    Assert.Null(GetDataString(error, "RealmId"));
    Assert.Equal("User", GetDataString(error, "EntityType"));
    Assert.False(string.IsNullOrWhiteSpace(GetDataString(error, "EntityId")));
    Assert.False(string.IsNullOrWhiteSpace(GetDataString(error, "ConflictId")));
    Assert.Equal(payload.UniqueName, GetDataString(error, "AttemptedValue"));
    Assert.Equal("UniqueName", GetDataString(error, "PropertyName"));
  }

  [Fact(DisplayName = "It should handle 422 Unprocessable Entity errors correctly.")]
  public async Task Given_ExceptionHandler_When_DomainException_Then_422UnprocessableEntity()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient senderClient = new();
    SenderClient senders = new(senderClient, settings);
    using HttpClient templateClient = new();
    TemplateClient templates = new(templateClient, settings);
    using HttpClient messageClient = new();
    MessageClient messages = new(messageClient, settings);

    Guid senderId = Guid.NewGuid();
    Guid templateId = Guid.NewGuid();
    try
    {
      CreateOrReplaceSenderResult senderResult = await senders.CreateOrReplaceAsync(new CreateOrReplaceSenderPayload
      {
        Phone = new PhonePayload("5148454636", "CA"),
        Twilio = new TwilioSettingsDto("ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx", "token")
      }, senderId, RequestOptions);
      Assert.NotNull(senderResult.Sender);

      CreateOrReplaceTemplateResult templateResult = await templates.CreateOrReplaceAsync(
        new CreateOrReplaceTemplatePayload($"HtmlSms{templateId:N}", new TemplateContentDto("text/html", "<p>Hello</p>")),
        templateId, RequestOptions);
      Assert.NotNull(templateResult.Template);

      SendMessagePayload payload = new(senderId.ToString(), templateId.ToString())
      {
        IsDemo = true
      };
      payload.Recipients.Add(new RecipientPayload(new PhonePayload("5148454636", "CA")));

      KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
        () => messages.SendAsync(payload, RequestOptions));

      ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.UnprocessableEntity, "Unprocessable Entity",
        "https://tools.ietf.org/html/rfc4918#section-11.2", "Incompatible Sender Kind", "/api/messages",
        "The specified sender kind is not compatible with the message content type.");

      ErrorDto error = problemDetails.Error!;
      Assert.Equal("IncompatibleSenderKind", error.Code);
      Assert.Equal(2, error.Data.Count);
      AssertPhoneSenderKind(error.Data["SenderKind"]);
      Assert.Equal("text/html", GetDataString(error, "ContentType"));
    }
    finally
    {
      await TryDeleteAsync(() => templates.DeleteAsync(templateId, RequestOptions));
      await TryDeleteAsync(() => senders.DeleteAsync(senderId, RequestOptions));
    }
  }

  [Fact(DisplayName = "It should handle unmapped exceptions according to ExposeErrorDetail.")]
  public async Task Given_ExceptionHandler_When_UnmappedException_Then_DependsOnExposeErrorDetail()
  {
    bool exposeErrorDetail = await DetectExposeErrorDetailAsync();

    using HttpClient realmClient = new();
    RealmClient realms = new(realmClient, KrakenarSettings);

    string uniqueSlug = $"ex-handler-{Guid.NewGuid():N}";
    CreateOrReplaceRealmResult created = await realms.CreateOrReplaceAsync(new CreateOrReplaceRealmPayload(uniqueSlug), id: null, RequestOptions);
    Assert.True(created.Created);
    await RemoveRealmDefaultLanguageAsync(created.Realm.Id);

    try
    {
      using HttpClient languageClient = new();
      LanguageClient languages = new(languageClient, KrakenarSettings with { Realm = uniqueSlug });

      KrakenarClientException exception = await Assert.ThrowsAsync<KrakenarClientException>(
        () => languages.ReadAsync(id: null, locale: null, isDefault: true, RequestOptions));

      ApiResult result = exception.Result;
      Assert.Equal(HttpStatusCode.InternalServerError, result.StatusCode);
      Assert.False(result.IsSuccessStatusCode);
      Assert.NotNull(result.Content);

      if (exposeErrorDetail)
      {
        ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.InternalServerError, "Internal Server Error",
          "https://tools.ietf.org/html/rfc9110#section-15.6.1", "Invalid Operation", "/api/languages/default");
        Assert.Contains("default language", problemDetails.Detail);
        Assert.Equal("InvalidOperation", problemDetails.Error!.Code);
        Assert.Empty(problemDetails.Error.Data);
      }
      else
      {
        ProblemDetails problemDetails = AssertHandled(exception, HttpStatusCode.InternalServerError, "Internal Server Error",
          "https://tools.ietf.org/html/rfc9110#section-15.6.1", "Internal Server Error", "/api/languages/default",
          "An unexpected error occurred.");
        Assert.Equal("InternalServerError", problemDetails.Error!.Code);
        Assert.Empty(problemDetails.Error.Data);
        Assert.DoesNotContain("default language", result.Content);
        Assert.DoesNotContain("InvalidOperation", result.Content);
      }
    }
    finally
    {
      _ = await realms.DeleteAsync(created.Realm.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "Unmapped exceptions should not expose details when ExposeErrorDetail is false.")]
  public async Task Given_UnmappedException_When_ExposeErrorDetailFalse_Then_GenericInternalServerError()
  {
    Assert.NotNull(KrakenarSettings.Basic);

    using HttpClient realmClient = new();
    RealmClient realms = new(realmClient, KrakenarSettings);

    string uniqueSlug = $"ex-handler-{Guid.NewGuid():N}";
    CreateOrReplaceRealmResult created = await realms.CreateOrReplaceAsync(new CreateOrReplaceRealmPayload(uniqueSlug), id: null, RequestOptions);
    Assert.True(created.Created);
    await RemoveRealmDefaultLanguageAsync(created.Realm.Id);

    try
    {
      using HttpClient httpClient = _alternateHost.Host.CreateClient(_alternateHost.Host.HttpsBaseAddress);
      Uri requestUri = new("/api/languages/default", UriKind.Relative);
      using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
      request.Headers.Authorization = new AuthenticationHeaderValue(Schemes.Basic, KrakenarSettings.Basic.Encode());
      Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, uniqueSlug));

      using HttpResponseMessage response = await httpClient.SendAsync(request);
      Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

      string content = await response.Content.ReadAsStringAsync();
      Assert.DoesNotContain("default language", content);
      Assert.DoesNotContain("InvalidOperation", content);

      ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
      Assert.NotNull(problemDetails);
      Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.6.1", problemDetails.Type);
      Assert.Equal("Internal Server Error", problemDetails.Title);
      Assert.Equal((int)HttpStatusCode.InternalServerError, problemDetails.Status);
      Assert.Equal("An unexpected error occurred.", problemDetails.Detail);
      Assert.EndsWith("/api/languages/default", problemDetails.Instance);
      Assert.NotNull(problemDetails.Error);
      Assert.Equal("InternalServerError", problemDetails.Error.Code);
      Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
      Assert.Empty(problemDetails.Error.Data);
    }
    finally
    {
      _ = await realms.DeleteAsync(created.Realm.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "Sign-in should expose UnauthorizedException details only when ExposeErrorDetail is true.")]
  public async Task Given_WrongPassword_When_SignIn_Then_DependsOnExposeErrorDetail()
  {
    Uri requestUri = new("/api/sign/in", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Content = JsonContent.Create(new SignInAccountPayload("admin", "wrong"), mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.2", problemDetails.Type);
    Assert.Equal((int)HttpStatusCode.Unauthorized, problemDetails.Status);
    Assert.EndsWith("/api/sign/in", problemDetails.Instance);
    Assert.NotNull(problemDetails.Error);

    if (problemDetails.Error.Code == "IncorrectUserPassword")
    {
      Assert.Equal("Incorrect User Password", problemDetails.Title);
      Assert.Equal("The specified password did not match the user.", problemDetails.Detail);
      Assert.Equal(problemDetails.Title, Humanize(problemDetails.Error.Code));
      Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
      Assert.Null(GetDataString(problemDetails.Error, "RealmId"));
      Assert.False(string.IsNullOrWhiteSpace(GetDataString(problemDetails.Error, "UserId")));
    }
    else
    {
      Assert.Equal("InvalidCredentials", problemDetails.Error.Code);
      Assert.Equal("Invalid Credentials", problemDetails.Title);
      Assert.Equal("The specified credentials are not valid.", problemDetails.Detail);
      Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    }
  }

  private static ProblemDetails AssertHandled(
    KrakenarClientException exception,
    HttpStatusCode statusCode,
    string reasonPhrase,
    string type,
    string title,
    string instancePath,
    string? detail = null)
  {
    ApiResult result = exception.Result;
    Assert.Equal(statusCode, result.StatusCode);
    Assert.False(result.IsSuccessStatusCode);
    Assert.Equal(reasonPhrase, result.ReasonPhrase);
    Assert.NotNull(result.Content);

    ProblemDetails? problemDetails = result.ProblemDetails;
    Assert.NotNull(problemDetails);
    Assert.Equal(type, problemDetails.Type);
    Assert.Equal(title, problemDetails.Title);
    Assert.Equal((int)statusCode, problemDetails.Status);
    Assert.Contains(instancePath, problemDetails.Instance);
    if (detail is not null)
    {
      Assert.Equal(detail, problemDetails.Detail);
    }

    ErrorDto? error = problemDetails.Error;
    Assert.NotNull(error);
    Assert.Equal(title, Humanize(error.Code));
    Assert.Equal(problemDetails.Detail, error.Message);
    return problemDetails;
  }

  private async Task<bool> DetectExposeErrorDetailAsync()
  {
    Uri requestUri = new("/api/sign/in", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Post, requestUri);
    request.Content = JsonContent.Create(new SignInAccountPayload("admin", "wrong"), mediaType: null, SerializerOptions);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    return problemDetails?.Error?.Code == "IncorrectUserPassword";
  }

  private KrakenarSettings WithoutAuthentication() => KrakenarSettings with
  {
    ApiKey = null,
    Basic = null,
    Bearer = null,
    Realm = null,
    Subject = null
  };

  private static string Humanize(string code)
  {
    if (string.IsNullOrEmpty(code))
    {
      return code;
    }

    StringBuilder builder = new();
    builder.Append(code[0]);
    for (int i = 1; i < code.Length; i++)
    {
      char current = code[i];
      if (char.IsUpper(current) && !char.IsUpper(code[i - 1]))
      {
        builder.Append(' ');
      }
      builder.Append(current);
    }
    return builder.ToString();
  }

  private static string? GetDataString(ErrorDto error, string key)
  {
    if (!error.Data.TryGetValue(key, out object? value) || value is null)
    {
      return null;
    }
    if (value is JsonElement element)
    {
      return element.ValueKind switch
      {
        JsonValueKind.Null => null,
        JsonValueKind.String => element.GetString(),
        _ => element.ToString()
      };
    }
    return value.ToString();
  }

  private static void AssertPhoneSenderKind(object? value)
  {
    Assert.NotNull(value);
    if (value is JsonElement element)
    {
      if (element.ValueKind == JsonValueKind.Number)
      {
        Assert.Equal((int)SenderKind.Phone, element.GetInt32());
        return;
      }
      Assert.Equal(nameof(SenderKind.Phone), element.GetString());
      return;
    }
    Assert.Equal(SenderKind.Phone.ToString(), value.ToString());
  }

  private static async Task TryDeleteAsync(Func<Task> delete)
  {
    try
    {
      await delete();
    }
    catch (KrakenarClientException)
    {
    }
  }
}
