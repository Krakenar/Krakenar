using Krakenar.Host.Controllers;
using Krakenar.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class ControllerAccessRequirementsTests
{
  [Fact(DisplayName = "Every controller should declare Authorize or AllowAnonymous.")]
  public void Given_Controllers_When_Inspected_Then_AccessRequirementsDeclared()
  {
    Type[] controllers = GetControllers();
    Assert.NotEmpty(controllers);

    List<string> undeclared = [];
    foreach (Type controller in controllers)
    {
      bool hasAuthorize = controller.IsDefined(typeof(AuthorizeAttribute), inherit: true);
      bool hasAllowAnonymous = controller.IsDefined(typeof(AllowAnonymousAttribute), inherit: true);
      if (!hasAuthorize && !hasAllowAnonymous)
      {
        undeclared.Add(controller.FullName ?? controller.Name);
      }
    }

    Assert.True(undeclared.Count == 0, $"Controllers must declare [Authorize] or [AllowAnonymous]: {string.Join(", ", undeclared)}.");
  }

  [Theory(DisplayName = "Public controllers should declare AllowAnonymous.")]
  [InlineData(typeof(AccountController))]
  [InlineData(typeof(AdminController))]
  [InlineData(typeof(IndexController))]
  [InlineData(typeof(PublishedContentController))]
  public void Given_PublicController_When_Inspected_Then_AllowAnonymous(Type controller)
  {
    Assert.True(controller.IsDefined(typeof(AllowAnonymousAttribute), inherit: true));
    Assert.False(controller.IsDefined(typeof(AuthorizeAttribute), inherit: true));
  }

  private static Type[] GetControllers()
  {
    Assembly[] assemblies =
    [
      typeof(AdminController).Assembly,
      typeof(AccountController).Assembly
    ];

    return assemblies
      .SelectMany(assembly => assembly.GetTypes())
      .Where(type => type.IsClass && !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type))
      .OrderBy(type => type.FullName)
      .ToArray();
  }
}
