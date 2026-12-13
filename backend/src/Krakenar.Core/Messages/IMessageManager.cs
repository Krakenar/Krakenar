using Krakenar.Core.Localization;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Core.Messages;

public interface IMessageManager
{
  Task<TemplateContent> CompileAsync(
    Template template,
    Locale locale,
    User? user = null,
    ITranslator? translator = null,
    IReadOnlyDictionary<Identifier, VariableValue>? variables = null,
    CancellationToken cancellationToken = default);
}
