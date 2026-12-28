using Krakenar.Host.Controllers;
using Krakenar.Web.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RouteParameterValidationTests
{
  [Theory(DisplayName = "Every public string action parameter should be validated by QueryParameterValidator.")]
  [InlineData(typeof(ApiKeyController), "AssignRoleAsync", "role", "ValidateIdOrUniqueName")]
  [InlineData(typeof(ApiKeyController), "UnassignRoleAsync", "role", "ValidateIdOrUniqueName")]
  [InlineData(typeof(ContentController), "DeleteAsync", "language", "ValidateIdOrLocale")]
  [InlineData(typeof(ContentController), "PublishAsync", "language", "ValidateIdOrLocale")]
  [InlineData(typeof(ContentController), "SaveLocaleAsync", "language", "ValidateIdOrLocale")]
  [InlineData(typeof(ContentController), "UnpublishAsync", "language", "ValidateIdOrLocale")]
  [InlineData(typeof(ContentTypeController), "ReadAsync", "uniqueName", "ValidateIdentifier")]
  [InlineData(typeof(FieldTypeController), "ReadAsync", "uniqueName", "ValidateUniqueName")]
  [InlineData(typeof(LanguageController), "ReadAsync", "locale", "ValidateLocale")]
  [InlineData(typeof(PublishedContentController), "ReadAsync", "contentType", "ValidateIdentifier")]
  [InlineData(typeof(PublishedContentController), "ReadAsync", "uniqueName", "ValidateUniqueName")]
  [InlineData(typeof(PublishedContentController), "ReadAsync", "language", "ValidateIdOrLocale")]
  [InlineData(typeof(RealmController), "ReadAsync", "uniqueSlug", "ValidateSlug")]
  [InlineData(typeof(RoleController), "ReadAsync", "uniqueName", "ValidateUniqueName")]
  [InlineData(typeof(TemplateController), "ReadAsync", "uniqueName", "ValidateUniqueName")]
  [InlineData(typeof(UserController), "AssignRoleAsync", "role", "ValidateIdOrUniqueName")]
  [InlineData(typeof(UserController), "ReadAsync", "uniqueName", "ValidateUniqueNameOrEmailAddress")]
  [InlineData(typeof(UserController), "ReadAsync", "key", "ValidateIdentifier")]
  [InlineData(typeof(UserController), "ReadAsync", "value", "ValidateCustomIdentifierValue")]
  [InlineData(typeof(UserController), "RemoveIdentifierAsync", "key", "ValidateIdentifier")]
  [InlineData(typeof(UserController), "SaveIdentifierAsync", "key", "ValidateIdentifier")]
  [InlineData(typeof(UserController), "UnassignAsync", "role", "ValidateIdOrUniqueName")]
  public void Given_StringParameter_When_Inspected_Then_ExpectedValidatorDeclared(Type controller, string methodName, string parameterName, string validator)
  {
    MethodInfo method = controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
      .Single(candidate => candidate.Name == methodName && candidate.GetParameters().Any(parameter => parameter.Name == parameterName));
    Assert.Contains(parameterName, method.GetParameters().Select(parameter => parameter.Name));
    Assert.Contains(validator, GetControllerSource(controller));
    Assert.Contains($"QueryParameterValidator.{validator}({parameterName})", GetControllerSource(controller));
  }

  [Fact(DisplayName = "Every public string action parameter should be listed for query validation.")]
  public void Given_ControllerStringParameters_When_Inspected_Then_ValidationDeclared()
  {
    HashSet<string> declared =
    [
      "ApiKeyController.AssignRoleAsync(role)",
      "ApiKeyController.UnassignRoleAsync(role)",
      "ContentController.DeleteAsync(language)",
      "ContentController.PublishAsync(language)",
      "ContentController.SaveLocaleAsync(language)",
      "ContentController.UnpublishAsync(language)",
      "ContentTypeController.ReadAsync(uniqueName)",
      "FieldTypeController.ReadAsync(uniqueName)",
      "LanguageController.ReadAsync(locale)",
      "PublishedContentController.ReadAsync(contentType)",
      "PublishedContentController.ReadAsync(uniqueName)",
      "PublishedContentController.ReadAsync(language)",
      "RealmController.ReadAsync(uniqueSlug)",
      "RoleController.ReadAsync(uniqueName)",
      "TemplateController.ReadAsync(uniqueName)",
      "UserController.AssignRoleAsync(role)",
      "UserController.ReadAsync(uniqueName)",
      "UserController.ReadAsync(key)",
      "UserController.ReadAsync(value)",
      "UserController.RemoveIdentifierAsync(key)",
      "UserController.SaveIdentifierAsync(key)",
      "UserController.UnassignAsync(role)"
    ];

    Assembly[] assemblies =
    [
      typeof(AdminController).Assembly,
      typeof(AccountController).Assembly
    ];

    List<string> missing = [];
    foreach (Type controller in assemblies.SelectMany(assembly => assembly.GetTypes())
      .Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)))
    {
      foreach (MethodInfo method in controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
      {
        if (method.GetCustomAttribute<NonActionAttribute>() is not null)
        {
          continue;
        }

        foreach (ParameterInfo parameter in method.GetParameters())
        {
          Type parameterType = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
          if (parameterType != typeof(string))
          {
            continue;
          }

          string key = $"{controller.Name}.{method.Name}({parameter.Name})";
          if (!declared.Contains(key))
          {
            missing.Add(key);
          }
        }
      }
    }

    Assert.True(missing.Count == 0, $"String route or query parameters must be validated: {string.Join(", ", missing)}.");
  }

  private static string GetControllerSource(Type controller)
  {
    string fileName = $"{controller.Name}.cs";
    string? path = Directory.GetFiles(GetWebSourceDirectory(), fileName, SearchOption.AllDirectories).SingleOrDefault();
    Assert.NotNull(path);
    return File.ReadAllText(path);
  }

  private static string GetWebSourceDirectory()
  {
    DirectoryInfo? directory = new(AppContext.BaseDirectory);
    while (directory is not null)
    {
      string candidate = Path.Combine(directory.FullName, "backend", "src", "Krakenar.Web");
      if (Directory.Exists(candidate))
      {
        return candidate;
      }
      directory = directory.Parent;
    }

    throw new InvalidOperationException("The Krakenar.Web source directory was not found.");
  }
}
