using Krakenar.Core.Localization;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Core.Messages;

public interface ITemplateRenderer
{
  Task<TemplateContent> RenderAsync(
    Template template,
    Locale locale,
    User? user = null,
    ITranslator? translator = null,
    IReadOnlyDictionary<Identifier, VariableValue>? variables = null,
    CancellationToken cancellationToken = default);
}
