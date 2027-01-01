using Krakenar.Host.Controllers;
using Krakenar.Web.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using System.Reflection;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RateLimitingEndpointTests
{
  [Theory(DisplayName = "Authentication endpoints should use the Authentication rate-limiting policy.")]
  [InlineData(typeof(AccountController), nameof(AccountController.GetTokenAsync))]
  [InlineData(typeof(AccountController), nameof(AccountController.SignInAsync))]
  [InlineData(typeof(ApiKeyController), nameof(ApiKeyController.AuthenticateAsync))]
  [InlineData(typeof(SessionController), nameof(SessionController.SignInAsync))]
  [InlineData(typeof(UserController), nameof(UserController.AuthenticateAsync))]
  [InlineData(typeof(OneTimePasswordController), nameof(OneTimePasswordController.ValidateAsync))]
  public void Given_AuthenticationEndpoint_When_Inspected_Then_AuthenticationPolicy(Type controller, string methodName)
  {
    AssertPolicy(controller, methodName, RateLimitingPolicies.Authentication);
  }

  [Theory(DisplayName = "Messaging endpoints should use the Messaging rate-limiting policy.")]
  [InlineData(typeof(MessageController), nameof(MessageController.SendAsync))]
  [InlineData(typeof(OneTimePasswordController), nameof(OneTimePasswordController.CreateAsync))]
  public void Given_MessagingEndpoint_When_Inspected_Then_MessagingPolicy(Type controller, string methodName)
  {
    AssertPolicy(controller, methodName, RateLimitingPolicies.Messaging);
  }

  [Theory(DisplayName = "Password endpoints should use the Password rate-limiting policy.")]
  [InlineData(typeof(UserController), nameof(UserController.ChangePasswordAsync))]
  [InlineData(typeof(UserController), nameof(UserController.ResetPasswordAsync))]
  public void Given_PasswordEndpoint_When_Inspected_Then_PasswordPolicy(Type controller, string methodName)
  {
    AssertPolicy(controller, methodName, RateLimitingPolicies.Password);
  }

  [Theory(DisplayName = "Frequent token and session endpoints should keep the Global policy only.")]
  [InlineData(typeof(TokenController), nameof(TokenController.ValidateAsync))]
  [InlineData(typeof(SessionController), nameof(SessionController.RenewAsync))]
  public void Given_FrequentEndpoint_When_Inspected_Then_NoSpecificPolicy(Type controller, string methodName)
  {
    MethodInfo method = GetMethod(controller, methodName);
    Assert.Null(method.GetCustomAttribute<EnableRateLimitingAttribute>());
  }

  private static void AssertPolicy(Type controller, string methodName, string policyName)
  {
    EnableRateLimitingAttribute? attribute = GetMethod(controller, methodName).GetCustomAttribute<EnableRateLimitingAttribute>();
    Assert.NotNull(attribute);
    Assert.Equal(policyName, attribute.PolicyName);
  }

  private static MethodInfo GetMethod(Type controller, string methodName)
  {
    MethodInfo? method = controller.GetMethod(methodName);
    Assert.NotNull(method);
    return method;
  }
}
