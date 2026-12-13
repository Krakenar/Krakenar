using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Core.Messages;

public interface IMessageManager
{
  Task<TemplateContent> CompileAsync(
    MessageId messageId, // TODO(fpion): is this necessary?
    Template template, // TODO(fpion): is this necessary?
    User? user = null,
    ITranslator? translator = null,
    IReadOnlyDictionary<Identifier, VariableValue>? variables = null,
    CancellationToken cancellationToken = default);
}
