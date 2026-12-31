using Krakenar.Core;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;
using RazorEngine;
using RazorEngine.Templating;

namespace Krakenar.Infrastructure.Messages;

public class MessageManager : IMessageManager // TODO(fpion): MessageCompiler
{
  public virtual Task<TemplateContent> CompileAsync(
    Template template,
    Locale locale,
    User? user,
    ITranslator? translator,
    IReadOnlyDictionary<Identifier, VariableValue>? variables,
    CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();

    TemplateContent content = template.Content;
    TemplateModel model = new(locale, user, translator, variables);

    string name = string.Join('@', template.Id, template.Version);
    string text = Engine.Razor.RunCompile(content.Text, name, typeof(TemplateModel), model);

    return Task.FromResult(content.Create(text));
  }
}
