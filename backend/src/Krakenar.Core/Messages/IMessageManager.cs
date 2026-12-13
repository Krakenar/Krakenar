using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Core.Messages;

public interface IMessageManager
{
  Task<TemplateContent> CompileAsync(
    Template template,
    User? user = null,
    ITranslator? translator = null,
    IReadOnlyDictionary<Identifier, VariableValue>? variables = null,
    CancellationToken cancellationToken = default);
}
