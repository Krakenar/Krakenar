using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Permissions;
using Krakenar.Web.Models.Errors;
using Logitar;

namespace Krakenar.Web.Extensions;

internal static class ErrorExtensions
{
  public static int? GetStatusCode(this Exception exception)
  {
    if (exception is ValidationException)
    {
      return StatusCodes.Status400BadRequest;
    }
    if (exception is UnauthorizedException)
    {
      return StatusCodes.Status401Unauthorized;
    }
    if (exception is PermissionDeniedException)
    {
      return StatusCodes.Status403Forbidden;
    }
    if (exception is NotFoundException)
    {
      return StatusCodes.Status404NotFound;
    }
    if (exception is ConflictException)
    {
      return StatusCodes.Status409Conflict;
    }
    if (exception is DomainException)
    {
      return StatusCodes.Status422UnprocessableEntity;
    }
    if (exception is BadHttpRequestException badHttpRequest)
    {
      return badHttpRequest.StatusCode;
    }
    return null;
  }

  public static ErrorDto ToError(this Exception exception)
  {
    if (exception is ValidationException validation)
    {
      return new ValidationError(validation.Errors);
    }

    ErrorDto error = new(exception.GetErrorCode(), exception.Message);
    foreach (DictionaryEntry data in exception.Data)
    {
      string? key = data.Key.ToString();
      if (key is not null)
      {
        error.Data[key] = data.Value;
      }
    }
    return error;
  }
}
