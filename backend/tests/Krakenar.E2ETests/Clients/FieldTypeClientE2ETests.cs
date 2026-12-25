using Krakenar.Client.Fields;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class FieldTypeClientE2ETests : E2ETests
{
  public FieldTypeClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Field Types should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    KrakenarSettings.Realm = Realm.UniqueSlug;
    FieldTypeClient fieldTypes = new(httpClient, KrakenarSettings);

    Guid id = Guid.Parse("c829611f-8abb-499f-92c4-37e5c37a83eb");
    FieldTypeDto? fieldType = await fieldTypes.ReadAsync(id, uniqueName: null, RequestOptions);

    CreateOrReplaceFieldTypePayload createOrReplaceFieldType = new("Title")
    {
      String = new StringSettingsDto(minimumLength: 3, maximumLength: 100, pattern: null)
    };
    CreateOrReplaceFieldTypeResult fieldTypeResult = await fieldTypes.CreateOrReplaceAsync(createOrReplaceFieldType, id, RequestOptions);
    Assert.Equal(fieldTypeResult.Created, fieldType is null);
    fieldType = fieldTypeResult.FieldType;
    Assert.NotNull(fieldType);
    Assert.Equal(id, fieldType.Id);
    Assert.Equal(DataType.String, fieldType.DataType);
    Assert.Equal(createOrReplaceFieldType.UniqueName, fieldType.UniqueName);
    Assert.Equal(createOrReplaceFieldType.String, fieldType.String);

    UpdateFieldTypePayload updateFieldType = new()
    {
      DisplayName = new Optional<string>(" Title "),
      Description = new Optional<string>("  This is the field type for titles.  ")
    };
    fieldType = await fieldTypes.UpdateAsync(id, updateFieldType, RequestOptions);
    Assert.NotNull(fieldType);
    Assert.Equal(createOrReplaceFieldType.UniqueName, fieldType.UniqueName);
    Assert.Equal(updateFieldType.DisplayName.Value?.Trim(), fieldType.DisplayName);
    Assert.Equal(updateFieldType.Description.Value?.Trim(), fieldType.Description);
    Assert.Equal(createOrReplaceFieldType.String, fieldType.String);

    fieldType = await fieldTypes.ReadAsync(id: null, fieldType.UniqueName, RequestOptions);
    Assert.NotNull(fieldType);
    Assert.Equal(id, fieldType.Id);

    SearchFieldTypesPayload searchFieldTypes = new()
    {
      DataType = DataType.String,
      Ids = [fieldType.Id],
      Search = new TextSearch(["Tit"]),
      Limit = 1
    };
    SearchResults<FieldTypeDto> results = await fieldTypes.SearchAsync(searchFieldTypes, RequestOptions);
    Assert.Equal(1, results.Total);
    fieldType = Assert.Single(results.Items);
    Assert.Equal(id, fieldType.Id);

    FieldTypeDto? leftover = await fieldTypes.ReadAsync(id: null, uniqueName: "Brand", RequestOptions);
    if (leftover is not null)
    {
      _ = await fieldTypes.DeleteAsync(leftover.Id, RequestOptions);
    }

    createOrReplaceFieldType.UniqueName = "Brand";
    fieldTypeResult = await fieldTypes.CreateOrReplaceAsync(createOrReplaceFieldType, id: null, RequestOptions);
    Assert.True(fieldTypeResult.Created);
    fieldType = fieldTypeResult.FieldType;
    Assert.NotNull(fieldType);
    Assert.Equal(createOrReplaceFieldType.UniqueName, fieldType.UniqueName);

    fieldType = await fieldTypes.DeleteAsync(fieldType.Id, RequestOptions);
    Assert.NotNull(fieldType);
    Assert.Equal(createOrReplaceFieldType.UniqueName, fieldType.UniqueName);
    Assert.Null(await fieldTypes.ReadAsync(fieldType.Id, uniqueName: null, RequestOptions));
  }
}
