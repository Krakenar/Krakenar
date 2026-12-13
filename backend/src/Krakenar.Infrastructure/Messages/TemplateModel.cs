using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Users;

namespace Krakenar.Infrastructure.Messages;

public sealed class TemplateModel
{
  private readonly ITranslator _translator;
  private readonly Dictionary<string, string> _variables = [];

  public Locale Locale { get; }
  public User? User { get; }

  public TemplateModel(Locale locale, User? user = null, ITranslator? translator = null, IReadOnlyDictionary<Identifier, VariableValue>? variables = null)
  {
    Locale = locale;
    User = user;

    _translator = translator ?? new Translator();

    if (variables is not null)
    {
      foreach (KeyValuePair<Identifier, VariableValue> variable in variables)
      {
        _variables[variable.Key.Value] = variable.Value.Value;
      }
    }
  }

  public string Translate(string key) => _translator.Translate(key);
  public string Variable(string key) => _variables.GetValueOrDefault(key.Trim()) ?? key;
}
