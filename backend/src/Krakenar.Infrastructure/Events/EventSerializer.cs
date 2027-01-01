using Krakenar.Core;
using Krakenar.Infrastructure.Converters;

namespace Krakenar.Infrastructure.Events;

public interface IEventSerializer
{
  DomainEvent Deserialize(string typeName, string json);
  DomainEvent Deserialize(Type type, string json);
  string Serialize(DomainEvent @event);
}

public class EventSerializer : IEventSerializer
{
  protected virtual JsonSerializerOptions SerializerOptions { get; }

  public EventSerializer()
  {
    SerializerOptions = new JsonSerializerOptions();
    RegisterConverters();
  }

  public EventSerializer(JsonSerializerOptions serializerOptions)
  {
    SerializerOptions = serializerOptions;
    RegisterConverters();
  }

  public DomainEvent Deserialize(string typeName, string json)
  {
    Type type = Type.GetType(typeName) ?? throw new ArgumentException($"The event type '{typeName}' was not found.", nameof(typeName));
    return Deserialize(type, json);
  }
  public DomainEvent Deserialize(Type type, string json)
  {
    return JsonSerializer.Deserialize(json, type, SerializerOptions) as DomainEvent
      ?? throw new ArgumentException($"Deserialization of event type '{type}' failed.", nameof(json));
  }

  public string Serialize(DomainEvent @event) => JsonSerializer.Serialize(@event, @event.GetType(), SerializerOptions);

  protected virtual void AddConverter<T>(JsonConverter<T> converter)
  {
    SerializerOptions.Converters.Add(converter);
  }
  protected virtual void RegisterConverters()
  {
    SerializerOptions.Converters.Add(new JsonStringEnumConverter());

    AddConverter(new ActorIdConverter());
    AddConverter(new ApiKeyIdConverter());
    AddConverter(new BirthdateConverter());
    AddConverter(new DateTimeConverter());
    AddConverter(new ContentIdConverter());
    AddConverter(new ContentTypeIdConverter());
    AddConverter(new CustomAttributeValueConverter());
    AddConverter(new CustomIdentifierValueConverter());
    AddConverter(new DescriptionConverter());
    AddConverter(new DisplayNameConverter());
    AddConverter(new FieldTypeIdConverter());
    AddConverter(new GenderConverter());
    AddConverter(new IdentifierConverter());
    AddConverter(new LanguageIdConverter());
    AddConverter(new LocaleConverter());
    AddConverter(new MessageIdConverter());
    AddConverter(new OneTimePasswordIdConverter());
    AddConverter(new PersonNameConverter());
    AddConverter(new PlaceholderConverter());
    AddConverter(new RealmIdConverter());
    AddConverter(new RoleIdConverter());
    AddConverter(new SenderIdConverter());
    AddConverter(new SessionIdConverter());
    AddConverter(new SigningKeyConverter());
    AddConverter(new SlugConverter());
    AddConverter(new StreamIdConverter());
    AddConverter(new TemplateIdConverter());
    AddConverter(new TemplateSubjectConverter());
    AddConverter(new TimeZoneConverter());
    AddConverter(new TranslationValueConverter());
    AddConverter(new UniqueNameConverter());
    AddConverter(new UrlConverter());
    AddConverter(new UserIdConverter());
    AddConverter(new VariableValueConverter());
  }
}
