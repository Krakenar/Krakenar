using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Users;
using Krakenar.Web.Middlewares;
using Microsoft.AspNetCore.Http;
using Moq;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class ResolveSubjectTests
{
  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IUserService> _userService = new();

  [Fact(DisplayName = "ResolveSubject: it should accept a unique name at the maximum length.")]
  public async Task Given_UniqueNameAtMaximumLength_When_Invoke_Then_SubjectLookedUp()
  {
    string value = new('a', UniqueName.MaximumLength);
    _userService.Setup(x => x.ReadAsync(null, value, null, It.IsAny<IRequestOptions?>())).ReturnsAsync((UserDto?)null);

    DefaultHttpContext context = CreateAuthenticatedContext(value);
    ResolveSubject middleware = new(_ => Task.CompletedTask);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => middleware.InvokeAsync(context, _applicationContext.Object, _userService.Object));
    Assert.Equal(value, exception.Data["AttemptedValue"]);
    _userService.Verify(x => x.ReadAsync(null, value, null, It.IsAny<IRequestOptions?>()), Times.Once);
  }

  [Fact(DisplayName = "ResolveSubject: it should reject a unique name one character over the maximum length.")]
  public async Task Given_UniqueNameOverMaximumLength_When_Invoke_Then_ValidationException()
  {
    string value = new('a', UniqueName.MaximumLength + 1);
    await AssertInvalidSubjectAsync(value);
  }

  [Fact(DisplayName = "ResolveSubject: it should accept a custom identifier at the maximum key and value lengths.")]
  public async Task Given_CustomIdentifierAtMaximumLength_When_Invoke_Then_SubjectLookedUp()
  {
    string key = new('a', Identifier.MaximumLength);
    string identifierValue = new('b', CustomIdentifierValue.MaximumLength);
    string value = $"{key}:{identifierValue}";
    _userService.Setup(x => x.ReadAsync(null, value, It.Is<CustomIdentifierDto>(dto => dto.Key == key && dto.Value == identifierValue), It.IsAny<IRequestOptions?>()))
      .ReturnsAsync((UserDto?)null);

    DefaultHttpContext context = CreateAuthenticatedContext(value);
    ResolveSubject middleware = new(_ => Task.CompletedTask);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => middleware.InvokeAsync(context, _applicationContext.Object, _userService.Object));
    Assert.Equal(value, exception.Data["AttemptedValue"]);
  }

  [Theory(DisplayName = "ResolveSubject: it should reject a custom identifier whose key or value exceeds the maximum length.")]
  [InlineData(true)]
  [InlineData(false)]
  public async Task Given_CustomIdentifierOverMaximumLength_When_Invoke_Then_ValidationException(bool keyTooLong)
  {
    string key = new('a', keyTooLong ? Identifier.MaximumLength + 1 : Identifier.MaximumLength);
    string identifierValue = new('b', keyTooLong ? CustomIdentifierValue.MaximumLength : CustomIdentifierValue.MaximumLength + 1);
    await AssertInvalidSubjectAsync($"{key}:{identifierValue}");
  }

  private async Task AssertInvalidSubjectAsync(string value)
  {
    DefaultHttpContext context = CreateAuthenticatedContext(value);
    ResolveSubject middleware = new(_ => Task.CompletedTask);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => middleware.InvokeAsync(context, _applicationContext.Object, _userService.Object));

    ValidationFailure failure = Assert.Single(exception.Errors);
    Assert.Equal(Headers.Subject, failure.PropertyName);
    Assert.Equal("InvalidSubjectHeader", failure.ErrorCode);
    Assert.Equal("The subject header value is not valid.", failure.ErrorMessage);
    _userService.Verify(x => x.ReadAsync(It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<CustomIdentifierDto?>(), It.IsAny<IRequestOptions?>()), Times.Never);
  }

  [Fact(DisplayName = "ResolveSubject: it should forward HttpContext.RequestAborted to the user service.")]
  public async Task Given_RequestAborted_When_Invoke_Then_CancellationTokenForwarded()
  {
    const string value = "admin";
    using CancellationTokenSource cts = new();
    _userService.Setup(x => x.ReadAsync(null, value, null, It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)))
      .ReturnsAsync((UserDto?)null);

    DefaultHttpContext context = CreateAuthenticatedContext(value);
    context.RequestAborted = cts.Token;
    ResolveSubject middleware = new(_ => Task.CompletedTask);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => middleware.InvokeAsync(context, _applicationContext.Object, _userService.Object));
    _userService.Verify(
      x => x.ReadAsync(null, value, null, It.Is<IRequestOptions>(options => options.CancellationToken == cts.Token)),
      Times.Once);
  }

  private static DefaultHttpContext CreateAuthenticatedContext(string subject)
  {
    DefaultHttpContext context = new();
    context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())], authenticationType: "Test"));
    context.Request.Headers[Headers.Subject] = subject;
    return context;
  }
}
