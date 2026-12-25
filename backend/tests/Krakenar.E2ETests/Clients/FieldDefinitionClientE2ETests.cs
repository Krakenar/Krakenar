using Krakenar.Client.Contents;
using Krakenar.Client.Fields;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class FieldDefinitionClientE2ETests : E2ETests
{
  public FieldDefinitionClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Field Definitions should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    KrakenarSettings.Realm = Realm.UniqueSlug;

    using HttpClient fieldTypeClient = new();
    FieldTypeClient fieldTypes = new(fieldTypeClient, KrakenarSettings);
    using HttpClient contentTypeClient = new();
    ContentTypeClient contentTypes = new(contentTypeClient, KrakenarSettings);
    using HttpClient fieldDefinitionClient = new();
    FieldDefinitionClient fieldDefinitions = new(fieldDefinitionClient, KrakenarSettings);

    Guid fieldTypeId = Guid.Parse("b7e4c1a0-5d28-4f93-8a16-9c0e2b7d4f51");
    FieldTypeDto? fieldType = await fieldTypes.ReadAsync(fieldTypeId, uniqueName: null, RequestOptions);
    if (fieldType is null)
    {
      CreateOrReplaceFieldTypePayload fieldTypePayload = new("Price")
      {
        Number = new NumberSettingsDto(minimumValue: 0.01d, maximumValue: 999999.99d, step: 0.01d)
      };
      CreateOrReplaceFieldTypeResult fieldTypeResult = await fieldTypes.CreateOrReplaceAsync(fieldTypePayload, fieldTypeId, RequestOptions);
      Assert.True(fieldTypeResult.Created);
      Assert.NotNull(fieldTypeResult.FieldType);
      fieldType = fieldTypeResult.FieldType;
    }

    Guid contentTypeId = Guid.Parse("d3a91f62-8c47-4e10-b5d8-2a6f0c9e7b14");
    ContentTypeDto? contentType = await contentTypes.ReadAsync(contentTypeId, uniqueName: null, RequestOptions);
    if (contentType is null)
    {
      CreateOrReplaceContentTypePayload contentTypePayload = new("Product");
      CreateOrReplaceContentTypeResult contentTypeResult = await contentTypes.CreateOrReplaceAsync(contentTypePayload, contentTypeId, RequestOptions);
      Assert.True(contentTypeResult.Created);
      Assert.NotNull(contentTypeResult.ContentType);
      contentType = contentTypeResult.ContentType;
    }

    foreach (FieldDefinitionDto leftover in contentType.Fields)
    {
      contentType = await fieldDefinitions.DeleteAsync(contentTypeId, leftover.Id, RequestOptions);
    }
    Assert.Empty(contentType.Fields);

    CreateOrReplaceFieldDefinitionPayload createOrReplace = new(fieldType.UniqueName, "ProductPrice");
    Guid fieldId = Guid.NewGuid();
    contentType = await fieldDefinitions.CreateOrReplaceAsync(contentTypeId, createOrReplace, fieldId, RequestOptions);
    Assert.NotNull(contentType);
    Assert.Equal(contentTypeId, contentType.Id);
    FieldDefinitionDto field = Assert.Single(contentType.Fields);
    Assert.Equal(fieldId, field.Id);
    Assert.Equal(0, field.Order);
    Assert.Equal(fieldType, field.FieldType);
    Assert.False(field.IsInvariant);
    Assert.False(field.IsRequired);
    Assert.False(field.IsIndexed);
    Assert.False(field.IsUnique);
    Assert.Equal(createOrReplace.UniqueName, field.UniqueName);
    Assert.Null(field.DisplayName);
    Assert.Null(field.Description);
    Assert.Null(field.Placeholder);

    UpdateFieldDefinitionPayload update = new()
    {
      IsInvariant = true,
      IsRequired = true,
      IsIndexed = true,
      DisplayName = new Optional<string>(" Price "),
      Description = new Optional<string>("  The current product price.  ")
    };
    contentType = await fieldDefinitions.UpdateAsync(contentTypeId, fieldId, update, RequestOptions);
    Assert.NotNull(contentType);
    Assert.Equal(contentTypeId, contentType.Id);
    field = Assert.Single(contentType.Fields);
    Assert.Equal(fieldId, field.Id);
    Assert.Equal(0, field.Order);
    Assert.Equal(fieldType, field.FieldType);
    Assert.Equal(update.IsInvariant, field.IsInvariant);
    Assert.Equal(update.IsRequired, field.IsRequired);
    Assert.Equal(update.IsIndexed, field.IsIndexed);
    Assert.False(field.IsUnique);
    Assert.Equal(createOrReplace.UniqueName, field.UniqueName);
    Assert.Equal(update.DisplayName.Value?.Trim(), field.DisplayName);
    Assert.Equal(update.Description.Value?.Trim(), field.Description);
    Assert.Null(field.Placeholder);

    CreateOrReplaceFieldDefinitionPayload otherPayload = new(fieldType.UniqueName, "ProductSku");
    contentType = await fieldDefinitions.CreateOrReplaceAsync(contentTypeId, otherPayload, fieldId: null, RequestOptions);
    Assert.Equal(2, contentType.Fields.Count);
    FieldDefinitionDto other = Assert.Single(contentType.Fields, x => x.UniqueName == otherPayload.UniqueName);
    Assert.Equal(1, other.Order);

    contentType = await fieldDefinitions.SwapAsync(contentTypeId, new SwapFieldDefinitionsPayload(field.UniqueName, other.UniqueName), RequestOptions);
    field = Assert.Single(contentType.Fields, x => x.Id == fieldId);
    other = Assert.Single(contentType.Fields, x => x.Id == other.Id);
    Assert.Equal(1, field.Order);
    Assert.Equal(0, other.Order);

    contentType = await fieldDefinitions.DeleteAsync(contentTypeId, other.Id, RequestOptions);
    Assert.NotNull(contentType);
    Assert.Equal(contentTypeId, contentType.Id);
    field = Assert.Single(contentType.Fields);
    Assert.Equal(fieldId, field.Id);

    contentType = await fieldDefinitions.DeleteAsync(contentTypeId, fieldId, RequestOptions);
    Assert.NotNull(contentType);
    Assert.Equal(contentTypeId, contentType.Id);
    Assert.Empty(contentType.Fields);
  }
}
