using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Settings;

namespace Krakenar.Core.Validation;

public static class ValidationExtensions
{
  public static IRuleBuilderOptions<T, IEnumerable<CustomAttributeDto>> CustomAttributes<T>(this IRuleBuilder<T, IEnumerable<CustomAttributeDto>> ruleBuilder)
  {
    return ruleBuilder.SetValidator(new CustomAttributesValidator<T>());
  }

  public static IRuleBuilderOptions<T, string> Description<T>(this IRuleBuilder<T, string> ruleBuilder)
  {
    return ruleBuilder.NotEmpty();
  }

  public static IRuleBuilderOptions<T, string> DisplayName<T>(this IRuleBuilder<T, string> ruleBuilder)
  {
    return ruleBuilder.NotEmpty().MaximumLength(byte.MaxValue);
  }

  public static IRuleBuilderOptions<T, string> Identifier<T>(this IRuleBuilder<T, string> ruleBuilder)
  {
    return ruleBuilder.NotEmpty().MaximumLength(byte.MaxValue).SetValidator(new IdentifierValidator<T>());
  }

  public static IRuleBuilderOptions<T, string> Slug<T>(this IRuleBuilder<T, string> ruleBuilder)
  {
    return ruleBuilder.NotEmpty().MaximumLength(byte.MaxValue).SetValidator(new SlugValidator<T>());
  }

  public static IRuleBuilderOptions<T, string> UniqueName<T>(this IRuleBuilder<T, string> ruleBuilder, IUniqueNameSettings settings)
  {
    return ruleBuilder.NotEmpty().MaximumLength(byte.MaxValue).SetValidator(new AllowedCharactersValidator<T>(settings.AllowedCharacters));
  }
}
