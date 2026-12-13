using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Settings;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateModelTests
{
  private readonly Locale _locale = new("fr-CA");
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  [Fact(DisplayName = "ctor: it should expose locale and user and default to an empty translator.")]
  public void Given_LocaleAndUser_When_Constructed_Then_PropertiesSet()
  {
    User user = new(UserId.NewId(null), new UniqueName(_uniqueNameSettings, "ada"));

    TemplateModel model = new(_locale, user);

    Assert.Same(_locale, model.Locale);
    Assert.Same(user, model.User);
    Assert.Equal("Greeting", model.Translate("Greeting"));
  }

  [Fact(DisplayName = "Variable: it should resolve values, trim keys, and fall back to the key.")]
  public void Given_Variables_When_Variable_Then_ResolvedOrKey()
  {
    Dictionary<Identifier, VariableValue> variables = new()
    {
      [new Identifier("first_name")] = new VariableValue("Ada")
    };

    TemplateModel model = new(_locale, variables: variables);

    Assert.Equal("Ada", model.Variable("first_name"));
    Assert.Equal("Ada", model.Variable("  first_name  "));
    Assert.Equal("missing", model.Variable("missing"));
  }

  [Fact(DisplayName = "Translate: it should delegate to the provided translator.")]
  public void Given_Translator_When_Translate_Then_Delegated()
  {
    Mock<ITranslator> translator = new();
    translator.Setup(x => x.Translate("Greeting")).Returns("Bonjour");

    TemplateModel model = new(_locale, translator: translator.Object);

    Assert.Equal("Bonjour", model.Translate("Greeting"));
    translator.Verify(x => x.Translate("Greeting"), Times.Once);
  }
}
