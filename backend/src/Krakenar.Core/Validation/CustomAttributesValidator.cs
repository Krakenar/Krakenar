using FluentValidation;
using FluentValidation.Validators;
using Krakenar.Contracts;

namespace Krakenar.Core.Validation;

public sealed class CustomAttributesValidator<T> : IPropertyValidator<T, IEnumerable<CustomAttributeDto>>
{
  public string Name { get; } = "CustomAttributesValidator";

  public string GetDefaultMessageTemplate(string errorCode)
  {
    return "'{PropertyName}' may only contain unique custom attribute keys.";
  }

  public bool IsValid(ValidationContext<T> context, IEnumerable<CustomAttributeDto> customAttributes)
  {
    HashSet<string> keys = new(capacity: customAttributes.Count());
    foreach (CustomAttributeDto customAttribute in customAttributes)
    {
      if (!keys.Add(customAttribute.Key))
      {
        return false;
      }
    }
    return true;
  }
}
