using FluentValidation;
using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Permissions;
using Krakenar.Core.Users;
using Krakenar.Web.Extensions;
using Krakenar.Web.Models.Errors;
using Microsoft.AspNetCore.Http;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class ErrorExtensionsTests
{
  [Theory(DisplayName = "GetStatusCode: it should map known exceptions to the correct HTTP status codes.")]
  [InlineData(typeof(ValidationException), StatusCodes.Status400BadRequest)]
  [InlineData(typeof(UnauthorizedException), StatusCodes.Status401Unauthorized)]
  [InlineData(typeof(PermissionDeniedException), StatusCodes.Status403Forbidden)]
  [InlineData(typeof(NotFoundException), StatusCodes.Status404NotFound)]
  [InlineData(typeof(ConflictException), StatusCodes.Status409Conflict)]
  [InlineData(typeof(DomainException), StatusCodes.Status422UnprocessableEntity)]
  public void Given_MappedException_When_GetStatusCode_Then_ExpectedStatus(Type exceptionType, int expected)
  {
    Exception exception = CreateMappedException(exceptionType);

    int? statusCode = exception.GetStatusCode();

    Assert.Equal(expected, statusCode);
  }

  [Fact(DisplayName = "GetStatusCode: it should leave database update errors unmapped.")]
  public void Given_DatabaseUpdateError_When_GetStatusCode_Then_Unmapped()
  {
    FakeDbUpdateException uniqueViolation = new(new FakePostgresException("23505"));
    FakeDbUpdateException foreignKeyViolation = new(new FakePostgresException("23503"));
    DbUpdateConcurrencyException concurrency = new();

    Assert.Null(uniqueViolation.GetStatusCode());
    Assert.Null(foreignKeyViolation.GetStatusCode());
    Assert.Null(concurrency.GetStatusCode());
  }

  [Fact(DisplayName = "GetStatusCode: it should use the status code from BadHttpRequestException.")]
  public void Given_BadHttpRequestException_When_GetStatusCode_Then_ExceptionStatus()
  {
    BadHttpRequestException exception = new("Request body too large.", StatusCodes.Status413PayloadTooLarge);

    int? statusCode = exception.GetStatusCode();

    Assert.Equal(StatusCodes.Status413PayloadTooLarge, statusCode);
  }

  [Fact(DisplayName = "GetStatusCode: it should leave unexpected exceptions unmapped.")]
  public void Given_UnexpectedException_When_GetStatusCode_Then_Unmapped()
  {
    InvalidOperationException exception = new("The realm has no default language.");
    TooManyResultsException tooManyResults = TooManyResultsException.ExpectedSingle<object>(2);

    Assert.Null(exception.GetStatusCode());
    Assert.Null(tooManyResults.GetStatusCode());
  }

  [Fact(DisplayName = "ToError: it should map a validation exception to a validation error.")]
  public void Given_ValidationException_When_ToError_Then_ValidationError()
  {
    ValidationFailure failure = new("UniqueName", "The unique name is not valid.");
    ValidationException exception = new([failure]);

    ErrorDto error = exception.ToError();

    ValidationError validation = Assert.IsType<ValidationError>(error);
    Assert.Equal("Validation", validation.Code);
    Assert.Equal("Validation failed.", validation.Message);
    IEnumerable<ValidationFailure> failures = Assert.IsAssignableFrom<IEnumerable<ValidationFailure>>(validation.Data["Failures"]);
    Assert.Same(failure, Assert.Single(failures));
  }

  [Fact(DisplayName = "ToError: it should not include an attempted password in unauthorized errors.")]
  public void Given_IncorrectUserPassword_When_ToError_Then_PasswordNotCopied()
  {
    IncorrectUserPasswordException exception = new(new UserBuilder().Build());

    ErrorDto error = exception.ToError();

    Assert.Equal("IncorrectUserPassword", error.Code);
    Assert.False(error.Data.ContainsKey("Password"));
    Assert.DoesNotContain("Password", JsonSerializer.Serialize(error.Data.Keys));
  }

  [Fact(DisplayName = "ToError: it should copy the exception message and data.")]
  public void Given_NotFoundException_When_ToError_Then_MessageAndDataCopied()
  {
    EntityNotFoundException exception = new(realmId: null, "Realm", "missing", "Id");

    ErrorDto error = exception.ToError();

    Assert.Equal("EntityNotFound", error.Code);
    Assert.Equal(exception.Message, error.Message);
    Assert.Equal("Realm", error.Data["EntityType"]);
    Assert.Equal("missing", error.Data["AttemptedValue"]);
    Assert.Equal("Id", error.Data["PropertyName"]);
  }

  private static Exception CreateMappedException(Type exceptionType)
  {
    if (exceptionType == typeof(ValidationException))
    {
      return new ValidationException([new ValidationFailure("UniqueName", "The unique name is not valid.")]);
    }
    if (exceptionType == typeof(UnauthorizedException))
    {
      return new TestUnauthorizedException();
    }
    if (exceptionType == typeof(PermissionDeniedException))
    {
      return new PermissionDeniedException(party: null, "ImpersonateUser", entity: null, realmId: null);
    }
    if (exceptionType == typeof(NotFoundException))
    {
      return new EntityNotFoundException(realmId: null, "Realm", "missing", "Id");
    }
    if (exceptionType == typeof(ConflictException))
    {
      return new UniqueNameAlreadyUsedExceptionStub();
    }
    if (exceptionType == typeof(DomainException))
    {
      return new TestDomainException();
    }
    throw new ArgumentOutOfRangeException(nameof(exceptionType), exceptionType, "The exception type is not mapped.");
  }

  private sealed class TestUnauthorizedException : UnauthorizedException
  {
  }

  private sealed class TestDomainException : DomainException
  {
    public TestDomainException() : base("The operation is not valid.")
    {
    }
  }

  private sealed class UniqueNameAlreadyUsedExceptionStub : ConflictException
  {
    public UniqueNameAlreadyUsedExceptionStub() : base("The specified unique name is already used.")
    {
    }
  }

  private sealed class DbUpdateConcurrencyException : Exception;

  private sealed class FakeDbUpdateException : Exception
  {
    public FakeDbUpdateException(Exception innerException) : base("An error occurred while saving the entity changes.", innerException)
    {
    }
  }

  private sealed class FakePostgresException : Exception
  {
    public FakePostgresException(string sqlState) : base("The database command failed.")
    {
      SqlState = sqlState;
    }

    public string SqlState { get; }
  }
}
