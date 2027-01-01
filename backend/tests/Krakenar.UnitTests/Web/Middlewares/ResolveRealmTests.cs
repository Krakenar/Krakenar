using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Realms;
using Krakenar.Web.Middlewares;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class ResolveRealmTests
{
  private readonly Mock<IRealmQuerier> _realmQuerier = new();

  [Fact(DisplayName = "ResolveRealm: it should accept a header at the slug maximum length.")]
  public async Task Given_HeaderAtMaximumLength_When_Invoke_Then_RealmResolved()
  {
    string value = new('a', Slug.MaximumLength);
    _realmQuerier.Setup(x => x.ResolveAsync(value, It.IsAny<CancellationToken>())).ReturnsAsync((ResolvedRealm?)null);

    DefaultHttpContext context = CreateContext(value);
    ResolveRealm middleware = new(_ => Task.CompletedTask);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => middleware.InvokeAsync(context, _realmQuerier.Object));
    Assert.Equal(value, exception.Data["AttemptedValue"]);
    _realmQuerier.Verify(x => x.ResolveAsync(value, It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact(DisplayName = "ResolveRealm: it should reject a header one character over the slug maximum length.")]
  public async Task Given_HeaderOverMaximumLength_When_Invoke_Then_ValidationException()
  {
    string value = new('a', Slug.MaximumLength + 1);
    DefaultHttpContext context = CreateContext(value);
    ResolveRealm middleware = new(_ => Task.CompletedTask);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => middleware.InvokeAsync(context, _realmQuerier.Object));

    ValidationFailure failure = Assert.Single(exception.Errors);
    Assert.Equal(Headers.Realm, failure.PropertyName);
    Assert.Equal("InvalidRealmHeader", failure.ErrorCode);
    Assert.Equal("The realm header value is not valid.", failure.ErrorMessage);
    _realmQuerier.Verify(x => x.ResolveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ResolveRealm: it should forward HttpContext.RequestAborted to the realm querier.")]
  public async Task Given_RequestAborted_When_Invoke_Then_CancellationTokenForwarded()
  {
    const string value = "admin";
    using CancellationTokenSource cts = new();
    _realmQuerier.Setup(x => x.ResolveAsync(value, cts.Token)).ReturnsAsync((ResolvedRealm?)null);

    DefaultHttpContext context = CreateContext(value);
    context.RequestAborted = cts.Token;
    ResolveRealm middleware = new(_ => Task.CompletedTask);

    await Assert.ThrowsAsync<EntityNotFoundException>(() => middleware.InvokeAsync(context, _realmQuerier.Object));
    _realmQuerier.Verify(x => x.ResolveAsync(value, cts.Token), Times.Once);
    _realmQuerier.Verify(x => x.ResolveAsync(value, CancellationToken.None), Times.Never);
  }

  private static DefaultHttpContext CreateContext(string realm)
  {
    DefaultHttpContext context = new();
    context.Request.Headers[Headers.Realm] = realm;
    return context;
  }
}
