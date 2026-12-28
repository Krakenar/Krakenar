namespace Krakenar.Web;

public static class QueryParameterValidator
{
  public static void ValidateCustomIdentifierValue(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }

  public static void ValidateIdOrUniqueName(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }

  public static void ValidateIdentifier(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }

  public static void ValidateLanguage(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }

  public static void ValidateLocale(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }

  public static void ValidateSlug(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }

  public static void ValidateUniqueName(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }

  public static void ValidateUniqueNameOrEmailAddress(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    // TODO(fpion): implement
  }
}
