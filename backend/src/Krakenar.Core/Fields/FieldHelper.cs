using FluentValidation;
using FluentValidation.Results;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields;

public static class FieldHelper
{
  public static IReadOnlyDictionary<Guid, FieldValue> ToDictionary(IEnumerable<KeyValuePair<string, string>> fieldValues, ContentType contentType)
  {
    int capacity = fieldValues.Count();
    Dictionary<Guid, FieldValue> resolvedFieldValues = new(capacity);
    List<ValidationFailure> failures = new(capacity);

    foreach (KeyValuePair<string, string> fieldValue in fieldValues)
    {
      FieldDefinition? field = contentType.ResolveField(fieldValue.Key);
      FieldValue value = new(fieldValue.Value);
      if (field is null)
      {
        failures.Add(new UndefinedFieldFailure(contentType, fieldValue.Key, value));
      }
      else
      {
        resolvedFieldValues[field.Id] = value;
      }
    }

    if (failures.Count > 0)
    {
      throw new ValidationException(failures);
    }

    return resolvedFieldValues;
  }
}
