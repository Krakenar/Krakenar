using Krakenar.Client.Localization;
using Krakenar.Client.Realms;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class LanguageClientE2ETests : E2ETests
{
  public LanguageClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Languages should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    using HttpClient realmHttpClient = new();
    RealmClient realms = new(realmHttpClient, KrakenarSettings);
    string uniqueSlug = $"e2e-languages-{Guid.NewGuid():N}";
    CreateOrReplaceRealmResult createdRealm = await realms.CreateOrReplaceAsync(new CreateOrReplaceRealmPayload(uniqueSlug), id: null, RequestOptions);
    Assert.True(createdRealm.Created);

    try
    {
      using HttpClient httpClient = new();
      LanguageClient languages = new(httpClient, KrakenarSettings with { Realm = createdRealm.Realm.UniqueSlug });

      LanguageDto? @default = await languages.ReadAsync(id: null, locale: null, isDefault: true, RequestOptions);
      Assert.NotNull(@default);
      Assert.True(@default.IsDefault);
      Assert.Equal("en", @default.Locale.Code);
      Assert.Equal(createdRealm.Realm.Id, @default.Realm?.Id);

      Guid id = Guid.Parse("78bddfb8-de17-4a8a-8bc8-f01ee5216cc5");
      LanguageDto? language = await languages.ReadAsync(id, locale: null, isDefault: false, RequestOptions);

      CreateOrReplaceLanguagePayload createOrReplaceLanguage = new("fr");
      CreateOrReplaceLanguageResult languageResult = await languages.CreateOrReplaceAsync(createOrReplaceLanguage, id, RequestOptions);
      Assert.Equal(languageResult.Created, language is null);
      language = languageResult.Language;
      Assert.NotNull(language);
      Assert.Equal(id, language.Id);
      Assert.False(language.IsDefault);
      Assert.Equal(createOrReplaceLanguage.Locale, language.Locale.Code);

      createOrReplaceLanguage = new("fr-CA");
      languageResult = await languages.CreateOrReplaceAsync(createOrReplaceLanguage, id, RequestOptions);
      Assert.False(languageResult.Created);
      language = languageResult.Language;
      Assert.NotNull(language);
      Assert.Equal(createOrReplaceLanguage.Locale, language.Locale.Code);

      language = await ClearTranslationsAsync(languages, language);
      UpdateLanguageTranslationsPayload updateTranslations = new()
      {
        Translations =
        {
          ["Blue"] = "Bleu",
          ["Green"] = "Vert",
          ["Red"] = "Rouge"
        }
      };
      language = await languages.UpdateTranslationsAsync(id, updateTranslations, RequestOptions);
      Assert.NotNull(language);
      Assert.Equal(updateTranslations.Translations.Count, language.Translations.Count);
      foreach (KeyValuePair<string, string?> translation in updateTranslations.Translations)
      {
        Assert.Equal(translation.Value, language.Translations[translation.Key]);
      }

      updateTranslations = new()
      {
        Translations =
        {
          ["Green"] = null,
          ["Yellow"] = "Jaune"
        }
      };
      language = await languages.UpdateTranslationsAsync(id, updateTranslations, RequestOptions);
      Assert.False(language.Translations.ContainsKey("Green"));
      Assert.Equal("Bleu", language.Translations["Blue"]);
      Assert.Equal("Rouge", language.Translations["Red"]);
      Assert.Equal("Jaune", language.Translations["Yellow"]);

      language = await languages.SetDefaultAsync(id, RequestOptions);
      Assert.NotNull(language);
      Assert.True(language.IsDefault);

      _ = await languages.SetDefaultAsync(@default.Id, RequestOptions);
      language = await languages.ReadAsync(id: null, language.Locale.Code, isDefault: false, RequestOptions);
      Assert.NotNull(language);
      Assert.Equal(id, language.Id);
      Assert.False(language.IsDefault);
      Assert.Equal("Bleu", language.Translations["Blue"]);
      Assert.Equal("Rouge", language.Translations["Red"]);
      Assert.Equal("Jaune", language.Translations["Yellow"]);

      SearchLanguagesPayload searchLanguages = new()
      {
        Ids = [@default.Id, language.Id],
        Search = new TextSearch(["en", "fr"], SearchMode.Any),
        Sort = [new SortOption<LanguageSort>(LanguageSort.Code)],
        Offset = 1,
        Limit = 1
      };
      SearchResults<LanguageDto> results = await languages.SearchAsync(searchLanguages, RequestOptions);
      Assert.Equal(2, results.Total);
      language = Assert.Single(results.Items);
      Assert.Equal(id, language.Id);

      Guid spanishId = Guid.Parse("6c820639-f75a-4bbd-abee-c5ece0e1f05e");
      createOrReplaceLanguage = new("es");
      languageResult = await languages.CreateOrReplaceAsync(createOrReplaceLanguage, spanishId, RequestOptions);
      LanguageDto? spanish = languageResult.Language;
      Assert.NotNull(spanish);
      Assert.Equal(spanishId, spanish.Id);

      spanish = await ClearTranslationsAsync(languages, spanish);
      UpdateLanguageTranslationsPayload spanishTranslations = new()
      {
        Translations =
        {
          ["Blue"] = "Azul",
          ["Red"] = "Rojo"
        }
      };
      spanish = await languages.UpdateTranslationsAsync(spanish.Id, spanishTranslations, RequestOptions);
      Assert.Equal("Azul", spanish.Translations["Blue"]);
      Assert.Equal("Rojo", spanish.Translations["Red"]);

      spanish = await ClearTranslationsAsync(languages, spanish);
      Assert.Empty(spanish.Translations);

      LanguageDto? german = await languages.ReadAsync(id: null, "de", isDefault: false, RequestOptions);
      if (german is null)
      {
        createOrReplaceLanguage = new("de");
        languageResult = await languages.CreateOrReplaceAsync(createOrReplaceLanguage, id: null, RequestOptions);
        german = languageResult.Language;
        Assert.NotNull(german);
      }

      german = await ClearTranslationsAsync(languages, german);
      UpdateLanguageTranslationsPayload germanTranslations = new()
      {
        Translations =
        {
          ["Blue"] = "Blau"
        }
      };
      german = await languages.UpdateTranslationsAsync(german.Id, germanTranslations, RequestOptions);
      Assert.Equal("Blau", german.Translations["Blue"]);

      searchLanguages = new()
      {
        Ids = [language.Id],
        Search = new TextSearch(["ançais"]),
        Limit = 1
      };
      results = await languages.SearchAsync(searchLanguages, RequestOptions);
      Assert.Equal(1, results.Total);
      Assert.Equal(id, Assert.Single(results.Items).Id);

      LanguageDto? leftover = await languages.ReadAsync(id: null, "en-US", isDefault: false, RequestOptions);
      if (leftover is not null)
      {
        _ = await languages.DeleteAsync(leftover.Id, RequestOptions);
      }

      createOrReplaceLanguage = new("en-US");
      languageResult = await languages.CreateOrReplaceAsync(createOrReplaceLanguage, id: null, RequestOptions);
      Assert.True(languageResult.Created);
      Assert.NotNull(languageResult.Language);

      language = await languages.DeleteAsync(languageResult.Language.Id, RequestOptions);
      Assert.NotNull(language);
      Assert.Equal(languageResult.Language.Id, language.Id);

      german = await languages.DeleteAsync(german.Id, RequestOptions);
      Assert.NotNull(german);
      Assert.Null(await languages.ReadAsync(german.Id, locale: null, isDefault: false, RequestOptions));
    }
    finally
    {
      _ = await realms.DeleteAsync(createdRealm.Realm.Id, RequestOptions);
    }
  }

  private async Task<LanguageDto> ClearTranslationsAsync(LanguageClient languages, LanguageDto language)
  {
    if (language.Translations.Count < 1)
    {
      return language;
    }

    UpdateLanguageTranslationsPayload payload = new();
    foreach (string key in language.Translations.Keys)
    {
      payload.Translations[key] = null;
    }
    return await languages.UpdateTranslationsAsync(language.Id, payload, RequestOptions);
  }
}
