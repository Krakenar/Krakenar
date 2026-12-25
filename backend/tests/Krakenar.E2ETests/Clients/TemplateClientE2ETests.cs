using Krakenar.Client.Templates;
using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class TemplateClientE2ETests : E2ETests
{
  public TemplateClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Templates should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    KrakenarSettings.Realm = Realm.UniqueSlug;
    TemplateClient templates = new(httpClient, KrakenarSettings);

    Guid id = Guid.Parse("a9b3d6a5-773c-4694-90e3-75c46ef46ddd");
    TemplateDto? template = await templates.ReadAsync(id, uniqueName: null, RequestOptions);

    CreateOrReplaceTemplatePayload createOrReplaceTemplate = new("PasswordRecovery", new TemplateContentDto("text/plain", "Hello World!"))
    {
      Subject = "PasswordRecovery_Subject"
    };
    CreateOrReplaceTemplateResult templateResult = await templates.CreateOrReplaceAsync(createOrReplaceTemplate, id, RequestOptions);
    Assert.Equal(templateResult.Created, template is null);
    template = templateResult.Template;
    Assert.NotNull(template);
    Assert.Equal(id, template.Id);
    Assert.Equal(createOrReplaceTemplate.UniqueName, template.UniqueName);
    Assert.Equal(createOrReplaceTemplate.Subject, template.Subject);
    Assert.Equal(createOrReplaceTemplate.Content.Type, template.Content.Type);
    Assert.Equal(createOrReplaceTemplate.Content.Text, template.Content.Text);

    UpdateTemplatePayload updateTemplate = new()
    {
      DisplayName = new Optional<string>(" Password Recovery "),
      Description = new Optional<string>("  This is the password recovery template.  ")
    };
    template = await templates.UpdateAsync(id, updateTemplate, RequestOptions);
    Assert.NotNull(template);
    Assert.Equal(createOrReplaceTemplate.UniqueName, template.UniqueName);
    Assert.Equal(updateTemplate.DisplayName.Value?.Trim(), template.DisplayName);
    Assert.Equal(updateTemplate.Description.Value?.Trim(), template.Description);

    template = await templates.ReadAsync(id: null, template.UniqueName, RequestOptions);
    Assert.NotNull(template);
    Assert.Equal(id, template.Id);

    SearchTemplatesPayload searchTemplates = new()
    {
      Ids = [template.Id],
      Search = new TextSearch(["Recovery"]),
      Limit = 1
    };
    SearchResults<TemplateDto> results = await templates.SearchAsync(searchTemplates, RequestOptions);
    Assert.Equal(1, results.Total);
    template = Assert.Single(results.Items);
    Assert.Equal(id, template.Id);

    TemplateDto? leftover = await templates.ReadAsync(id: null, "AccountActivation", RequestOptions);
    if (leftover is not null)
    {
      _ = await templates.DeleteAsync(leftover.Id, RequestOptions);
    }

    createOrReplaceTemplate.UniqueName = "AccountActivation";
    createOrReplaceTemplate.Subject = "AccountActivation_Subject";
    templateResult = await templates.CreateOrReplaceAsync(createOrReplaceTemplate, id: null, RequestOptions);
    Assert.True(templateResult.Created);
    template = templateResult.Template;
    Assert.NotNull(template);

    template = await templates.DeleteAsync(template.Id, RequestOptions);
    Assert.NotNull(template);
    Assert.Equal(createOrReplaceTemplate.UniqueName, template.UniqueName);
  }
}
