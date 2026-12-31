using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Krakenar.EntityFrameworkCore.PostgreSQL.Migrations;

/// <inheritdoc />
public partial class Krakenar_3_0_0 : Migration
{
  /// <inheritdoc />
  protected override void Up(MigrationBuilder migrationBuilder)
  {
    migrationBuilder.EnsureSchema(
      name: "Identity");

    migrationBuilder.EnsureSchema(
      name: "Content");

    migrationBuilder.EnsureSchema(
      name: "Krakenar");

    migrationBuilder.EnsureSchema(
      name: "Localization");

    migrationBuilder.EnsureSchema(
      name: "Messaging");

    migrationBuilder.CreateTable(
      name: "Events",
      schema: "Krakenar",
      columns: table => new
      {
        EventId = table.Column<long>(type: "bigint", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        OccurredOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        Principal = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Data = table.Column<string>(type: "text", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Events", x => x.EventId);
    });

    migrationBuilder.CreateTable(
      name: "Realms",
      schema: "Krakenar",
      columns: table => new
      {
        RealmId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        UniqueSlug = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
        SigningKey = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        SigningKeyChangedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        SigningKeyChangedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        AllowedUniqueNameCharacters = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        RequiredPasswordLength = table.Column<int>(type: "integer", nullable: false),
        RequiredPasswordUniqueChars = table.Column<int>(type: "integer", nullable: false),
        PasswordsRequireNonAlphanumeric = table.Column<bool>(type: "boolean", nullable: false),
        PasswordsRequireLowercase = table.Column<bool>(type: "boolean", nullable: false),
        PasswordsRequireUppercase = table.Column<bool>(type: "boolean", nullable: false),
        PasswordsRequireDigit = table.Column<bool>(type: "boolean", nullable: false),
        PasswordHashingStrategy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        RequireUniqueEmail = table.Column<bool>(type: "boolean", nullable: false),
        RequireConfirmedAccount = table.Column<bool>(type: "boolean", nullable: false),
        CustomAttributes = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Realms", x => x.RealmId);
    });

    migrationBuilder.CreateTable(
      name: "TokenBlacklist",
      schema: "Identity",
      columns: table => new
      {
        BlacklistedTokenId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        TokenId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        ExpiresOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_TokenBlacklist", x => x.BlacklistedTokenId);
    });

    migrationBuilder.CreateTable(
      name: "Outbox",
      schema: "Krakenar",
      columns: table => new
      {
        EventId = table.Column<long>(type: "bigint", nullable: false),
        PublishedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        Attempts = table.Column<int>(type: "integer", nullable: false),
        NextAttemptOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        ExpiresOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        Error = table.Column<string>(type: "text", nullable: true),
        TraceParent = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
        TraceState = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Outbox", x => x.EventId);
        table.ForeignKey(
          name: "FK_Outbox_Events_EventId",
          column: x => x.EventId,
          principalSchema: "Krakenar",
          principalTable: "Events",
          principalColumn: "EventId",
          onDelete: ReferentialAction.Cascade);
    });

    migrationBuilder.CreateTable(
      name: "Actors",
      schema: "Identity",
      columns: table => new
      {
        ActorId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        Key = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        Type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        EmailAddress = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        PictureUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Actors", x => x.ActorId);
        table.ForeignKey(
          name: "FK_Actors_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "ApiKeys",
      schema: "Identity",
      columns: table => new
      {
        ApiKeyId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        SecretHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Description = table.Column<string>(type: "text", nullable: true),
        ExpiresOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        AuthenticatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        CustomAttributes = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_ApiKeys", x => x.ApiKeyId);
        table.ForeignKey(
          name: "FK_ApiKeys_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "ContentTypes",
      schema: "Content",
      columns: table => new
      {
        ContentTypeId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        IsInvariant = table.Column<bool>(type: "boolean", nullable: false),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        UniqueNameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        FieldCount = table.Column<int>(type: "integer", nullable: false),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_ContentTypes", x => x.ContentTypeId);
        table.ForeignKey(
          name: "FK_ContentTypes_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "FieldTypes",
      schema: "Content",
      columns: table => new
      {
        FieldTypeId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        UniqueNameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        DataType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Settings = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_FieldTypes", x => x.FieldTypeId);
        table.ForeignKey(
          name: "FK_FieldTypes_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Languages",
      schema: "Localization",
      columns: table => new
      {
        LanguageId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        IsDefault = table.Column<bool>(type: "boolean", nullable: false),
        Code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
        CodeNormalized = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        EnglishName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        NativeName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Translations = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Languages", x => x.LanguageId);
        table.ForeignKey(
          name: "FK_Languages_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Roles",
      schema: "Identity",
      columns: table => new
      {
        RoleId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        UniqueNameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        CustomAttributes = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Roles", x => x.RoleId);
        table.ForeignKey(
          name: "FK_Roles_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Senders",
      schema: "Messaging",
      columns: table => new
      {
        SenderId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        Kind = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        IsDefault = table.Column<bool>(type: "boolean", nullable: false),
        EmailAddress = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        EmailAddressNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        PhoneCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
        PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
        PhoneExtension = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
        PhoneE164Formatted = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        Provider = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Settings = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Senders", x => x.SenderId);
        table.ForeignKey(
          name: "FK_Senders_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Templates",
      schema: "Messaging",
      columns: table => new
      {
        TemplateId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        UniqueNameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        Subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        ContentType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
        ContentText = table.Column<string>(type: "text", nullable: false),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Templates", x => x.TemplateId);
        table.ForeignKey(
          name: "FK_Templates_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Users",
      schema: "Identity",
      columns: table => new
      {
        UserId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        UniqueNameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        HasPassword = table.Column<bool>(type: "boolean", nullable: false),
        PasswordHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        PasswordChangedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        PasswordChangedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        IsDisabled = table.Column<bool>(type: "boolean", nullable: false),
        DisabledBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        DisabledOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        AddressStreet = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        AddressLocality = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        AddressPostalCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
        AddressRegion = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        AddressCountry = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
        AddressFormatted = table.Column<string>(type: "character varying(803)", maxLength: 803, nullable: true),
        IsAddressVerified = table.Column<bool>(type: "boolean", nullable: false),
        AddressVerifiedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        AddressVerifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        EmailAddress = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        EmailAddressNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        IsEmailVerified = table.Column<bool>(type: "boolean", nullable: false),
        EmailVerifiedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        EmailVerifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        PhoneCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
        PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
        PhoneExtension = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
        PhoneE164Formatted = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
        IsPhoneVerified = table.Column<bool>(type: "boolean", nullable: false),
        PhoneVerifiedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        PhoneVerifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        IsConfirmed = table.Column<bool>(type: "boolean", nullable: false),
        FirstName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        MiddleName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        LastName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        FullName = table.Column<string>(type: "character varying(767)", maxLength: 767, nullable: true),
        Nickname = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Birthdate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        Gender = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Locale = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
        TimeZone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
        Picture = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
        Profile = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
        Website = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
        AuthenticatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        CustomAttributes = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Users", x => x.UserId);
        table.ForeignKey(
          name: "FK_Users_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Contents",
      schema: "Content",
      columns: table => new
      {
        ContentId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        ContentTypeId = table.Column<int>(type: "integer", nullable: false),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Contents", x => x.ContentId);
        table.ForeignKey(
          name: "FK_Contents_ContentTypes_ContentTypeId",
          column: x => x.ContentTypeId,
          principalSchema: "Content",
          principalTable: "ContentTypes",
          principalColumn: "ContentTypeId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_Contents_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "FieldDefinitions",
      schema: "Content",
      columns: table => new
      {
        FieldDefinitionId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        ContentTypeId = table.Column<int>(type: "integer", nullable: false),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        Order = table.Column<int>(type: "integer", nullable: false),
        FieldTypeId = table.Column<int>(type: "integer", nullable: false),
        IsInvariant = table.Column<bool>(type: "boolean", nullable: false),
        IsRequired = table.Column<bool>(type: "boolean", nullable: false),
        IsIndexed = table.Column<bool>(type: "boolean", nullable: false),
        IsUnique = table.Column<bool>(type: "boolean", nullable: false),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        Placeholder = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_FieldDefinitions", x => x.FieldDefinitionId);
        table.ForeignKey(
          name: "FK_FieldDefinitions_ContentTypes_ContentTypeId",
          column: x => x.ContentTypeId,
          principalSchema: "Content",
          principalTable: "ContentTypes",
          principalColumn: "ContentTypeId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_FieldDefinitions_FieldTypes_FieldTypeId",
          column: x => x.FieldTypeId,
          principalSchema: "Content",
          principalTable: "FieldTypes",
          principalColumn: "FieldTypeId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "ApiKeyRoles",
      schema: "Identity",
      columns: table => new
      {
        ApiKeyId = table.Column<int>(type: "integer", nullable: false),
        RoleId = table.Column<int>(type: "integer", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_ApiKeyRoles", x => new { x.ApiKeyId, x.RoleId });
        table.ForeignKey(
          name: "FK_ApiKeyRoles_ApiKeys_ApiKeyId",
          column: x => x.ApiKeyId,
          principalSchema: "Identity",
          principalTable: "ApiKeys",
          principalColumn: "ApiKeyId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_ApiKeyRoles_Roles_RoleId",
          column: x => x.RoleId,
          principalSchema: "Identity",
          principalTable: "Roles",
          principalColumn: "RoleId",
          onDelete: ReferentialAction.Cascade);
    });

    migrationBuilder.CreateTable(
      name: "Messages",
      schema: "Messaging",
      columns: table => new
      {
        MessageId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        SenderId = table.Column<int>(type: "integer", nullable: true),
        SenderIsDefault = table.Column<bool>(type: "boolean", nullable: false),
        SenderEmailAddress = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        SenderPhoneCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
        SenderPhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
        SenderPhoneExtension = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
        SenderPhoneE164Formatted = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
        SenderDisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        SenderProvider = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        RecipientCount = table.Column<int>(type: "integer", nullable: false),
        TemplateId = table.Column<int>(type: "integer", nullable: true),
        TemplateUniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        TemplateDisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        IgnoreUserLocale = table.Column<bool>(type: "boolean", nullable: false),
        RequestedLocale = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
        ResolvedLocale = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
        Variables = table.Column<string>(type: "text", nullable: true),
        Subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        BodyType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
        BodyText = table.Column<string>(type: "text", nullable: false),
        IsDemo = table.Column<bool>(type: "boolean", nullable: false),
        IsDryRun = table.Column<bool>(type: "boolean", nullable: false),
        ScheduledOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        Status = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        ResultData = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Messages", x => x.MessageId);
        table.ForeignKey(
          name: "FK_Messages_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_Messages_Senders_SenderId",
          column: x => x.SenderId,
          principalSchema: "Messaging",
          principalTable: "Senders",
          principalColumn: "SenderId",
          onDelete: ReferentialAction.SetNull);
        table.ForeignKey(
          name: "FK_Messages_Templates_TemplateId",
          column: x => x.TemplateId,
          principalSchema: "Messaging",
          principalTable: "Templates",
          principalColumn: "TemplateId",
          onDelete: ReferentialAction.SetNull);
    });

    migrationBuilder.CreateTable(
      name: "OneTimePasswords",
      schema: "Identity",
      columns: table => new
      {
        OneTimePasswordId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        UserId = table.Column<int>(type: "integer", nullable: true),
        PasswordHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        ExpiresOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        MaximumAttempts = table.Column<int>(type: "integer", nullable: true),
        AttemptCount = table.Column<int>(type: "integer", nullable: false),
        HasValidationSucceeded = table.Column<bool>(type: "boolean", nullable: false),
        ValidationSucceededOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        CustomAttributes = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_OneTimePasswords", x => x.OneTimePasswordId);
        table.ForeignKey(
          name: "FK_OneTimePasswords_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_OneTimePasswords_Users_UserId",
          column: x => x.UserId,
          principalSchema: "Identity",
          principalTable: "Users",
          principalColumn: "UserId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Sessions",
      schema: "Identity",
      columns: table => new
      {
        SessionId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        UserId = table.Column<int>(type: "integer", nullable: false),
        IsPersistent = table.Column<bool>(type: "boolean", nullable: false),
        SecretHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        IsActive = table.Column<bool>(type: "boolean", nullable: false),
        SignedOutBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        SignedOutOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        CustomAttributes = table.Column<string>(type: "text", nullable: true),
        StreamId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Sessions", x => x.SessionId);
        table.ForeignKey(
          name: "FK_Sessions_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_Sessions_Users_UserId",
          column: x => x.UserId,
          principalSchema: "Identity",
          principalTable: "Users",
          principalColumn: "UserId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "UserIdentifiers",
      schema: "Identity",
      columns: table => new
      {
        UserIdentifierId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        UserId = table.Column<int>(type: "integer", nullable: false),
        Key = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Value = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_UserIdentifiers", x => x.UserIdentifierId);
        table.ForeignKey(
          name: "FK_UserIdentifiers_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_UserIdentifiers_Users_UserId",
          column: x => x.UserId,
          principalSchema: "Identity",
          principalTable: "Users",
          principalColumn: "UserId",
          onDelete: ReferentialAction.Cascade);
    });

    migrationBuilder.CreateTable(
      name: "UserRoles",
      schema: "Identity",
      columns: table => new
      {
        UserId = table.Column<int>(type: "integer", nullable: false),
        RoleId = table.Column<int>(type: "integer", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
        table.ForeignKey(
          name: "FK_UserRoles_Roles_RoleId",
          column: x => x.RoleId,
          principalSchema: "Identity",
          principalTable: "Roles",
          principalColumn: "RoleId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_UserRoles_Users_UserId",
          column: x => x.UserId,
          principalSchema: "Identity",
          principalTable: "Users",
          principalColumn: "UserId",
          onDelete: ReferentialAction.Cascade);
    });

    migrationBuilder.CreateTable(
      name: "ContentLocales",
      schema: "Content",
      columns: table => new
      {
        ContentLocaleId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        ContentTypeId = table.Column<int>(type: "integer", nullable: false),
        ContentId = table.Column<int>(type: "integer", nullable: false),
        LanguageId = table.Column<int>(type: "integer", nullable: true),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        UniqueNameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        FieldValues = table.Column<string>(type: "text", nullable: true),
        Version = table.Column<long>(type: "bigint", nullable: false),
        CreatedBy = table.Column<string>(type: "text", nullable: true),
        CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        UpdatedBy = table.Column<string>(type: "text", nullable: true),
        UpdatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
        IsPublished = table.Column<bool>(type: "boolean", nullable: false),
        PublishedVersion = table.Column<long>(type: "bigint", nullable: true),
        PublishedBy = table.Column<string>(type: "text", nullable: true),
        PublishedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_ContentLocales", x => x.ContentLocaleId);
        table.ForeignKey(
          name: "FK_ContentLocales_ContentTypes_ContentTypeId",
          column: x => x.ContentTypeId,
          principalSchema: "Content",
          principalTable: "ContentTypes",
          principalColumn: "ContentTypeId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_ContentLocales_Contents_ContentId",
          column: x => x.ContentId,
          principalSchema: "Content",
          principalTable: "Contents",
          principalColumn: "ContentId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_ContentLocales_Languages_LanguageId",
          column: x => x.LanguageId,
          principalSchema: "Localization",
          principalTable: "Languages",
          principalColumn: "LanguageId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "Recipients",
      schema: "Messaging",
      columns: table => new
      {
        RecipientId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        Id = table.Column<Guid>(type: "uuid", nullable: false),
        MessageId = table.Column<int>(type: "integer", nullable: false),
        Type = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        EmailAddress = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        PhoneCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
        PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
        PhoneExtension = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
        PhoneE164Formatted = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        UserId = table.Column<int>(type: "integer", nullable: true)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_Recipients", x => x.RecipientId);
        table.ForeignKey(
          name: "FK_Recipients_Messages_MessageId",
          column: x => x.MessageId,
          principalSchema: "Messaging",
          principalTable: "Messages",
          principalColumn: "MessageId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_Recipients_Users_UserId",
          column: x => x.UserId,
          principalSchema: "Identity",
          principalTable: "Users",
          principalColumn: "UserId",
          onDelete: ReferentialAction.SetNull);
    });

    migrationBuilder.CreateTable(
      name: "FieldIndex",
      schema: "Content",
      columns: table => new
      {
        FieldIndexId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        ContentTypeId = table.Column<int>(type: "integer", nullable: false),
        ContentId = table.Column<int>(type: "integer", nullable: false),
        LanguageId = table.Column<int>(type: "integer", nullable: true),
        ContentLocaleId = table.Column<int>(type: "integer", nullable: false),
        FieldTypeId = table.Column<int>(type: "integer", nullable: false),
        FieldDefinitionId = table.Column<int>(type: "integer", nullable: false),
        Status = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DataType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Boolean = table.Column<bool>(type: "boolean", nullable: true),
        DateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
        Number = table.Column<double>(type: "double precision", nullable: true),
        RelatedContent = table.Column<string>(type: "text", nullable: true),
        RichText = table.Column<string>(type: "text", nullable: true),
        Select = table.Column<string>(type: "text", nullable: true),
        String = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Tags = table.Column<string>(type: "text", nullable: true)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_FieldIndex", x => x.FieldIndexId);
        table.ForeignKey(
          name: "FK_FieldIndex_ContentLocales_ContentLocaleId",
          column: x => x.ContentLocaleId,
          principalSchema: "Content",
          principalTable: "ContentLocales",
          principalColumn: "ContentLocaleId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_FieldIndex_ContentTypes_ContentTypeId",
          column: x => x.ContentTypeId,
          principalSchema: "Content",
          principalTable: "ContentTypes",
          principalColumn: "ContentTypeId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_FieldIndex_Contents_ContentId",
          column: x => x.ContentId,
          principalSchema: "Content",
          principalTable: "Contents",
          principalColumn: "ContentId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_FieldIndex_FieldDefinitions_FieldDefinitionId",
          column: x => x.FieldDefinitionId,
          principalSchema: "Content",
          principalTable: "FieldDefinitions",
          principalColumn: "FieldDefinitionId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_FieldIndex_FieldTypes_FieldTypeId",
          column: x => x.FieldTypeId,
          principalSchema: "Content",
          principalTable: "FieldTypes",
          principalColumn: "FieldTypeId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_FieldIndex_Languages_LanguageId",
          column: x => x.LanguageId,
          principalSchema: "Localization",
          principalTable: "Languages",
          principalColumn: "LanguageId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_FieldIndex_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "PublishedContents",
      schema: "Content",
      columns: table => new
      {
        ContentLocaleId = table.Column<int>(type: "integer", nullable: false),
        ContentTypeId = table.Column<int>(type: "integer", nullable: false),
        ContentId = table.Column<int>(type: "integer", nullable: false),
        LanguageId = table.Column<int>(type: "integer", nullable: true),
        UniqueName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        UniqueNameNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        DisplayName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        Description = table.Column<string>(type: "text", nullable: true),
        FieldValues = table.Column<string>(type: "text", nullable: true),
        Version = table.Column<long>(type: "bigint", nullable: false),
        PublishedBy = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
        PublishedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_PublishedContents", x => x.ContentLocaleId);
        table.ForeignKey(
          name: "FK_PublishedContents_ContentLocales_ContentLocaleId",
          column: x => x.ContentLocaleId,
          principalSchema: "Content",
          principalTable: "ContentLocales",
          principalColumn: "ContentLocaleId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_PublishedContents_ContentTypes_ContentTypeId",
          column: x => x.ContentTypeId,
          principalSchema: "Content",
          principalTable: "ContentTypes",
          principalColumn: "ContentTypeId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_PublishedContents_Contents_ContentId",
          column: x => x.ContentId,
          principalSchema: "Content",
          principalTable: "Contents",
          principalColumn: "ContentId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_PublishedContents_Languages_LanguageId",
          column: x => x.LanguageId,
          principalSchema: "Localization",
          principalTable: "Languages",
          principalColumn: "LanguageId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateTable(
      name: "UniqueIndex",
      schema: "Content",
      columns: table => new
      {
        UniqueIndexId = table.Column<int>(type: "integer", nullable: false)
          .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
        RealmId = table.Column<int>(type: "integer", nullable: true),
        ContentTypeId = table.Column<int>(type: "integer", nullable: false),
        ContentId = table.Column<int>(type: "integer", nullable: false),
        LanguageId = table.Column<int>(type: "integer", nullable: true),
        ContentLocaleId = table.Column<int>(type: "integer", nullable: false),
        FieldTypeId = table.Column<int>(type: "integer", nullable: false),
        FieldDefinitionId = table.Column<int>(type: "integer", nullable: false),
        Status = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        Key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
        Value = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
        ValueNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false)
      },
      constraints: table =>
      {
        table.PrimaryKey("PK_UniqueIndex", x => x.UniqueIndexId);
        table.ForeignKey(
          name: "FK_UniqueIndex_ContentLocales_ContentLocaleId",
          column: x => x.ContentLocaleId,
          principalSchema: "Content",
          principalTable: "ContentLocales",
          principalColumn: "ContentLocaleId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_UniqueIndex_ContentTypes_ContentTypeId",
          column: x => x.ContentTypeId,
          principalSchema: "Content",
          principalTable: "ContentTypes",
          principalColumn: "ContentTypeId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_UniqueIndex_Contents_ContentId",
          column: x => x.ContentId,
          principalSchema: "Content",
          principalTable: "Contents",
          principalColumn: "ContentId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_UniqueIndex_FieldDefinitions_FieldDefinitionId",
          column: x => x.FieldDefinitionId,
          principalSchema: "Content",
          principalTable: "FieldDefinitions",
          principalColumn: "FieldDefinitionId",
          onDelete: ReferentialAction.Cascade);
        table.ForeignKey(
          name: "FK_UniqueIndex_FieldTypes_FieldTypeId",
          column: x => x.FieldTypeId,
          principalSchema: "Content",
          principalTable: "FieldTypes",
          principalColumn: "FieldTypeId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_UniqueIndex_Languages_LanguageId",
          column: x => x.LanguageId,
          principalSchema: "Localization",
          principalTable: "Languages",
          principalColumn: "LanguageId",
          onDelete: ReferentialAction.Restrict);
        table.ForeignKey(
          name: "FK_UniqueIndex_Realms_RealmId",
          column: x => x.RealmId,
          principalSchema: "Krakenar",
          principalTable: "Realms",
          principalColumn: "RealmId",
          onDelete: ReferentialAction.Restrict);
    });

    migrationBuilder.CreateIndex(
      name: "IX_Actors_Key",
      schema: "Identity",
      table: "Actors",
      column: "Key",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Actors_RealmId_Type_Id",
      schema: "Identity",
      table: "Actors",
      columns: new[] { "RealmId", "Type", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeyRoles_RoleId",
      schema: "Identity",
      table: "ApiKeyRoles",
      column: "RoleId");

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeys_AuthenticatedOn",
      schema: "Identity",
      table: "ApiKeys",
      column: "AuthenticatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeys_CreatedOn",
      schema: "Identity",
      table: "ApiKeys",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeys_DisplayName",
      schema: "Identity",
      table: "ApiKeys",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeys_ExpiresOn",
      schema: "Identity",
      table: "ApiKeys",
      column: "ExpiresOn");

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeys_RealmId_Id",
      schema: "Identity",
      table: "ApiKeys",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeys_StreamId",
      schema: "Identity",
      table: "ApiKeys",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ApiKeys_UpdatedOn",
      schema: "Identity",
      table: "ApiKeys",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_ContentLocales_ContentId_LanguageId",
      schema: "Content",
      table: "ContentLocales",
      columns: new[] { "ContentId", "LanguageId" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ContentLocales_ContentTypeId_LanguageId_UniqueNameNormalized",
      schema: "Content",
      table: "ContentLocales",
      columns: new[] { "ContentTypeId", "LanguageId", "UniqueNameNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ContentLocales_CreatedOn",
      schema: "Content",
      table: "ContentLocales",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_ContentLocales_DisplayName",
      schema: "Content",
      table: "ContentLocales",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_ContentLocales_LanguageId",
      schema: "Content",
      table: "ContentLocales",
      column: "LanguageId");

    migrationBuilder.CreateIndex(
      name: "IX_ContentLocales_UniqueName",
      schema: "Content",
      table: "ContentLocales",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_ContentLocales_UpdatedOn",
      schema: "Content",
      table: "ContentLocales",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Contents_ContentTypeId",
      schema: "Content",
      table: "Contents",
      column: "ContentTypeId");

    migrationBuilder.CreateIndex(
      name: "IX_Contents_CreatedOn",
      schema: "Content",
      table: "Contents",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Contents_RealmId_Id",
      schema: "Content",
      table: "Contents",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Contents_StreamId",
      schema: "Content",
      table: "Contents",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Contents_UpdatedOn",
      schema: "Content",
      table: "Contents",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_CreatedOn",
      schema: "Content",
      table: "ContentTypes",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_DisplayName",
      schema: "Content",
      table: "ContentTypes",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_IsInvariant",
      schema: "Content",
      table: "ContentTypes",
      column: "IsInvariant");

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_RealmId_Id",
      schema: "Content",
      table: "ContentTypes",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_RealmId_UniqueNameNormalized",
      schema: "Content",
      table: "ContentTypes",
      columns: new[] { "RealmId", "UniqueNameNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_StreamId",
      schema: "Content",
      table: "ContentTypes",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_UniqueName",
      schema: "Content",
      table: "ContentTypes",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_ContentTypes_UpdatedOn",
      schema: "Content",
      table: "ContentTypes",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Events_Id",
      schema: "Krakenar",
      table: "Events",
      column: "Id",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Events_StreamId_Version",
      schema: "Krakenar",
      table: "Events",
      columns: new[] { "StreamId", "Version" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_FieldDefinitions_ContentTypeId_Id",
      schema: "Content",
      table: "FieldDefinitions",
      columns: new[] { "ContentTypeId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_FieldDefinitions_ContentTypeId_Order",
      schema: "Content",
      table: "FieldDefinitions",
      columns: new[] { "ContentTypeId", "Order" });

    migrationBuilder.CreateIndex(
      name: "IX_FieldDefinitions_ContentTypeId_UniqueName",
      schema: "Content",
      table: "FieldDefinitions",
      columns: new[] { "ContentTypeId", "UniqueName" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_FieldDefinitions_DisplayName",
      schema: "Content",
      table: "FieldDefinitions",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_FieldDefinitions_FieldTypeId",
      schema: "Content",
      table: "FieldDefinitions",
      column: "FieldTypeId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldDefinitions_UniqueName",
      schema: "Content",
      table: "FieldDefinitions",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_Boolean",
      schema: "Content",
      table: "FieldIndex",
      column: "Boolean");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_ContentId",
      schema: "Content",
      table: "FieldIndex",
      column: "ContentId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_ContentLocaleId",
      schema: "Content",
      table: "FieldIndex",
      column: "ContentLocaleId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_ContentLocaleId_FieldDefinitionId_Status",
      schema: "Content",
      table: "FieldIndex",
      columns: new[] { "ContentLocaleId", "FieldDefinitionId", "Status" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_ContentTypeId",
      schema: "Content",
      table: "FieldIndex",
      column: "ContentTypeId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_DataType",
      schema: "Content",
      table: "FieldIndex",
      column: "DataType");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_DateTime",
      schema: "Content",
      table: "FieldIndex",
      column: "DateTime");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_FieldDefinitionId",
      schema: "Content",
      table: "FieldIndex",
      column: "FieldDefinitionId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_FieldTypeId",
      schema: "Content",
      table: "FieldIndex",
      column: "FieldTypeId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_LanguageId",
      schema: "Content",
      table: "FieldIndex",
      column: "LanguageId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_Number",
      schema: "Content",
      table: "FieldIndex",
      column: "Number");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_RealmId",
      schema: "Content",
      table: "FieldIndex",
      column: "RealmId");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_Status",
      schema: "Content",
      table: "FieldIndex",
      column: "Status");

    migrationBuilder.CreateIndex(
      name: "IX_FieldIndex_String",
      schema: "Content",
      table: "FieldIndex",
      column: "String");

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_CreatedOn",
      schema: "Content",
      table: "FieldTypes",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_DataType",
      schema: "Content",
      table: "FieldTypes",
      column: "DataType");

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_DisplayName",
      schema: "Content",
      table: "FieldTypes",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_RealmId_Id",
      schema: "Content",
      table: "FieldTypes",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_RealmId_UniqueNameNormalized",
      schema: "Content",
      table: "FieldTypes",
      columns: new[] { "RealmId", "UniqueNameNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_StreamId",
      schema: "Content",
      table: "FieldTypes",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_UniqueName",
      schema: "Content",
      table: "FieldTypes",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_FieldTypes_UpdatedOn",
      schema: "Content",
      table: "FieldTypes",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Languages_Code",
      schema: "Localization",
      table: "Languages",
      column: "Code");

    migrationBuilder.CreateIndex(
      name: "IX_Languages_CreatedOn",
      schema: "Localization",
      table: "Languages",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Languages_DisplayName",
      schema: "Localization",
      table: "Languages",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_Languages_EnglishName",
      schema: "Localization",
      table: "Languages",
      column: "EnglishName");

    migrationBuilder.CreateIndex(
      name: "IX_Languages_IsDefault",
      schema: "Localization",
      table: "Languages",
      column: "IsDefault");

    migrationBuilder.CreateIndex(
      name: "IX_Languages_NativeName",
      schema: "Localization",
      table: "Languages",
      column: "NativeName");

    migrationBuilder.CreateIndex(
      name: "IX_Languages_RealmId_CodeNormalized",
      schema: "Localization",
      table: "Languages",
      columns: new[] { "RealmId", "CodeNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Languages_RealmId_Id",
      schema: "Localization",
      table: "Languages",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Languages_StreamId",
      schema: "Localization",
      table: "Languages",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Languages_UpdatedOn",
      schema: "Localization",
      table: "Languages",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_CreatedOn",
      schema: "Messaging",
      table: "Messages",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_IsDemo",
      schema: "Messaging",
      table: "Messages",
      column: "IsDemo");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_RealmId_Id",
      schema: "Messaging",
      table: "Messages",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Messages_ScheduledOn",
      schema: "Messaging",
      table: "Messages",
      column: "ScheduledOn");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_SenderId",
      schema: "Messaging",
      table: "Messages",
      column: "SenderId");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_Status",
      schema: "Messaging",
      table: "Messages",
      column: "Status");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_Status_ScheduledOn",
      schema: "Messaging",
      table: "Messages",
      columns: new[] { "Status", "ScheduledOn" });

    migrationBuilder.CreateIndex(
      name: "IX_Messages_StreamId",
      schema: "Messaging",
      table: "Messages",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Messages_Subject",
      schema: "Messaging",
      table: "Messages",
      column: "Subject");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_TemplateId",
      schema: "Messaging",
      table: "Messages",
      column: "TemplateId");

    migrationBuilder.CreateIndex(
      name: "IX_Messages_UpdatedOn",
      schema: "Messaging",
      table: "Messages",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_OneTimePasswords_CreatedOn",
      schema: "Identity",
      table: "OneTimePasswords",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_OneTimePasswords_RealmId_Id",
      schema: "Identity",
      table: "OneTimePasswords",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_OneTimePasswords_StreamId",
      schema: "Identity",
      table: "OneTimePasswords",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_OneTimePasswords_UpdatedOn",
      schema: "Identity",
      table: "OneTimePasswords",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_OneTimePasswords_UserId",
      schema: "Identity",
      table: "OneTimePasswords",
      column: "UserId");

    migrationBuilder.CreateIndex(
      name: "IX_Outbox_Attempts",
      schema: "Krakenar",
      table: "Outbox",
      column: "Attempts");

    migrationBuilder.CreateIndex(
      name: "IX_Outbox_ExpiresOn",
      schema: "Krakenar",
      table: "Outbox",
      column: "ExpiresOn");

    migrationBuilder.CreateIndex(
      name: "IX_Outbox_NextAttemptOn",
      schema: "Krakenar",
      table: "Outbox",
      column: "NextAttemptOn");

    migrationBuilder.CreateIndex(
      name: "IX_Outbox_PublishedOn",
      schema: "Krakenar",
      table: "Outbox",
      column: "PublishedOn");

    migrationBuilder.CreateIndex(
      name: "IX_PublishedContents_ContentId_LanguageId",
      schema: "Content",
      table: "PublishedContents",
      columns: new[] { "ContentId", "LanguageId" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_PublishedContents_ContentTypeId_LanguageId_UniqueNameNormal~",
      schema: "Content",
      table: "PublishedContents",
      columns: new[] { "ContentTypeId", "LanguageId", "UniqueNameNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_PublishedContents_DisplayName",
      schema: "Content",
      table: "PublishedContents",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_PublishedContents_LanguageId",
      schema: "Content",
      table: "PublishedContents",
      column: "LanguageId");

    migrationBuilder.CreateIndex(
      name: "IX_PublishedContents_PublishedOn",
      schema: "Content",
      table: "PublishedContents",
      column: "PublishedOn");

    migrationBuilder.CreateIndex(
      name: "IX_PublishedContents_UniqueName",
      schema: "Content",
      table: "PublishedContents",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_Realms_CreatedOn",
      schema: "Krakenar",
      table: "Realms",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Realms_DisplayName",
      schema: "Krakenar",
      table: "Realms",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_Realms_Id",
      schema: "Krakenar",
      table: "Realms",
      column: "Id",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Realms_SigningKeyChangedOn",
      schema: "Krakenar",
      table: "Realms",
      column: "SigningKeyChangedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Realms_StreamId",
      schema: "Krakenar",
      table: "Realms",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Realms_UniqueSlug",
      schema: "Krakenar",
      table: "Realms",
      column: "UniqueSlug",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Realms_UpdatedOn",
      schema: "Krakenar",
      table: "Realms",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Recipients_Id",
      schema: "Messaging",
      table: "Recipients",
      column: "Id",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Recipients_MessageId",
      schema: "Messaging",
      table: "Recipients",
      column: "MessageId");

    migrationBuilder.CreateIndex(
      name: "IX_Recipients_UserId",
      schema: "Messaging",
      table: "Recipients",
      column: "UserId");

    migrationBuilder.CreateIndex(
      name: "IX_Roles_CreatedOn",
      schema: "Identity",
      table: "Roles",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Roles_DisplayName",
      schema: "Identity",
      table: "Roles",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_Roles_RealmId_Id",
      schema: "Identity",
      table: "Roles",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Roles_RealmId_UniqueNameNormalized",
      schema: "Identity",
      table: "Roles",
      columns: new[] { "RealmId", "UniqueNameNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Roles_StreamId",
      schema: "Identity",
      table: "Roles",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Roles_UniqueName",
      schema: "Identity",
      table: "Roles",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_Roles_UpdatedOn",
      schema: "Identity",
      table: "Roles",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_CreatedOn",
      schema: "Messaging",
      table: "Senders",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_DisplayName",
      schema: "Messaging",
      table: "Senders",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_EmailAddress",
      schema: "Messaging",
      table: "Senders",
      column: "EmailAddress");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_Kind",
      schema: "Messaging",
      table: "Senders",
      column: "Kind");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_PhoneE164Formatted",
      schema: "Messaging",
      table: "Senders",
      column: "PhoneE164Formatted");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_PhoneNumber",
      schema: "Messaging",
      table: "Senders",
      column: "PhoneNumber");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_Provider",
      schema: "Messaging",
      table: "Senders",
      column: "Provider");

    migrationBuilder.CreateIndex(
      name: "IX_Senders_RealmId_Id",
      schema: "Messaging",
      table: "Senders",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Senders_RealmId_Kind_IsDefault",
      schema: "Messaging",
      table: "Senders",
      columns: new[] { "RealmId", "Kind", "IsDefault" });

    migrationBuilder.CreateIndex(
      name: "IX_Senders_StreamId",
      schema: "Messaging",
      table: "Senders",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Senders_UpdatedOn",
      schema: "Messaging",
      table: "Senders",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_CreatedOn",
      schema: "Identity",
      table: "Sessions",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_IsActive",
      schema: "Identity",
      table: "Sessions",
      column: "IsActive");

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_IsPersistent",
      schema: "Identity",
      table: "Sessions",
      column: "IsPersistent");

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_RealmId_Id",
      schema: "Identity",
      table: "Sessions",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_SignedOutOn",
      schema: "Identity",
      table: "Sessions",
      column: "SignedOutOn");

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_StreamId",
      schema: "Identity",
      table: "Sessions",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_UpdatedOn",
      schema: "Identity",
      table: "Sessions",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Sessions_UserId",
      schema: "Identity",
      table: "Sessions",
      column: "UserId");

    migrationBuilder.CreateIndex(
      name: "IX_Templates_ContentType",
      schema: "Messaging",
      table: "Templates",
      column: "ContentType");

    migrationBuilder.CreateIndex(
      name: "IX_Templates_CreatedOn",
      schema: "Messaging",
      table: "Templates",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Templates_DisplayName",
      schema: "Messaging",
      table: "Templates",
      column: "DisplayName");

    migrationBuilder.CreateIndex(
      name: "IX_Templates_RealmId_Id",
      schema: "Messaging",
      table: "Templates",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Templates_RealmId_UniqueNameNormalized",
      schema: "Messaging",
      table: "Templates",
      columns: new[] { "RealmId", "UniqueNameNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Templates_StreamId",
      schema: "Messaging",
      table: "Templates",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Templates_Subject",
      schema: "Messaging",
      table: "Templates",
      column: "Subject");

    migrationBuilder.CreateIndex(
      name: "IX_Templates_UniqueName",
      schema: "Messaging",
      table: "Templates",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_Templates_UpdatedOn",
      schema: "Messaging",
      table: "Templates",
      column: "UpdatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_TokenBlacklist_ExpiresOn",
      schema: "Identity",
      table: "TokenBlacklist",
      column: "ExpiresOn");

    migrationBuilder.CreateIndex(
      name: "IX_TokenBlacklist_TokenId",
      schema: "Identity",
      table: "TokenBlacklist",
      column: "TokenId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_ContentId",
      schema: "Content",
      table: "UniqueIndex",
      column: "ContentId");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_ContentLocaleId",
      schema: "Content",
      table: "UniqueIndex",
      column: "ContentLocaleId");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_ContentLocaleId_FieldDefinitionId_Status",
      schema: "Content",
      table: "UniqueIndex",
      columns: new[] { "ContentLocaleId", "FieldDefinitionId", "Status" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_ContentTypeId",
      schema: "Content",
      table: "UniqueIndex",
      column: "ContentTypeId");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_FieldDefinitionId",
      schema: "Content",
      table: "UniqueIndex",
      column: "FieldDefinitionId");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_FieldDefinitionId_LanguageId_Status_ValueNormal~",
      schema: "Content",
      table: "UniqueIndex",
      columns: new[] { "FieldDefinitionId", "LanguageId", "Status", "ValueNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_FieldTypeId",
      schema: "Content",
      table: "UniqueIndex",
      column: "FieldTypeId");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_Key",
      schema: "Content",
      table: "UniqueIndex",
      column: "Key");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_LanguageId",
      schema: "Content",
      table: "UniqueIndex",
      column: "LanguageId");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_RealmId",
      schema: "Content",
      table: "UniqueIndex",
      column: "RealmId");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_Status",
      schema: "Content",
      table: "UniqueIndex",
      column: "Status");

    migrationBuilder.CreateIndex(
      name: "IX_UniqueIndex_Value",
      schema: "Content",
      table: "UniqueIndex",
      column: "Value");

    migrationBuilder.CreateIndex(
      name: "IX_UserIdentifiers_RealmId_Key_Value",
      schema: "Identity",
      table: "UserIdentifiers",
      columns: new[] { "RealmId", "Key", "Value" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_UserIdentifiers_UserId_Key",
      schema: "Identity",
      table: "UserIdentifiers",
      columns: new[] { "UserId", "Key" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_UserRoles_RoleId",
      schema: "Identity",
      table: "UserRoles",
      column: "RoleId");

    migrationBuilder.CreateIndex(
      name: "IX_Users_AddressFormatted",
      schema: "Identity",
      table: "Users",
      column: "AddressFormatted");

    migrationBuilder.CreateIndex(
      name: "IX_Users_AuthenticatedOn",
      schema: "Identity",
      table: "Users",
      column: "AuthenticatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Users_Birthdate",
      schema: "Identity",
      table: "Users",
      column: "Birthdate");

    migrationBuilder.CreateIndex(
      name: "IX_Users_CreatedOn",
      schema: "Identity",
      table: "Users",
      column: "CreatedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Users_DisabledOn",
      schema: "Identity",
      table: "Users",
      column: "DisabledOn");

    migrationBuilder.CreateIndex(
      name: "IX_Users_EmailAddress",
      schema: "Identity",
      table: "Users",
      column: "EmailAddress");

    migrationBuilder.CreateIndex(
      name: "IX_Users_FirstName",
      schema: "Identity",
      table: "Users",
      column: "FirstName");

    migrationBuilder.CreateIndex(
      name: "IX_Users_FullName",
      schema: "Identity",
      table: "Users",
      column: "FullName");

    migrationBuilder.CreateIndex(
      name: "IX_Users_Gender",
      schema: "Identity",
      table: "Users",
      column: "Gender");

    migrationBuilder.CreateIndex(
      name: "IX_Users_HasPassword",
      schema: "Identity",
      table: "Users",
      column: "HasPassword");

    migrationBuilder.CreateIndex(
      name: "IX_Users_IsConfirmed",
      schema: "Identity",
      table: "Users",
      column: "IsConfirmed");

    migrationBuilder.CreateIndex(
      name: "IX_Users_IsDisabled",
      schema: "Identity",
      table: "Users",
      column: "IsDisabled");

    migrationBuilder.CreateIndex(
      name: "IX_Users_LastName",
      schema: "Identity",
      table: "Users",
      column: "LastName");

    migrationBuilder.CreateIndex(
      name: "IX_Users_Locale",
      schema: "Identity",
      table: "Users",
      column: "Locale");

    migrationBuilder.CreateIndex(
      name: "IX_Users_MiddleName",
      schema: "Identity",
      table: "Users",
      column: "MiddleName");

    migrationBuilder.CreateIndex(
      name: "IX_Users_Nickname",
      schema: "Identity",
      table: "Users",
      column: "Nickname");

    migrationBuilder.CreateIndex(
      name: "IX_Users_PasswordChangedOn",
      schema: "Identity",
      table: "Users",
      column: "PasswordChangedOn");

    migrationBuilder.CreateIndex(
      name: "IX_Users_PhoneE164Formatted",
      schema: "Identity",
      table: "Users",
      column: "PhoneE164Formatted");

    migrationBuilder.CreateIndex(
      name: "IX_Users_PhoneNumber",
      schema: "Identity",
      table: "Users",
      column: "PhoneNumber");

    migrationBuilder.CreateIndex(
      name: "IX_Users_RealmId_EmailAddressNormalized",
      schema: "Identity",
      table: "Users",
      columns: new[] { "RealmId", "EmailAddressNormalized" });

    migrationBuilder.CreateIndex(
      name: "IX_Users_RealmId_Id",
      schema: "Identity",
      table: "Users",
      columns: new[] { "RealmId", "Id" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Users_RealmId_UniqueNameNormalized",
      schema: "Identity",
      table: "Users",
      columns: new[] { "RealmId", "UniqueNameNormalized" },
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Users_StreamId",
      schema: "Identity",
      table: "Users",
      column: "StreamId",
      unique: true);

    migrationBuilder.CreateIndex(
      name: "IX_Users_TimeZone",
      schema: "Identity",
      table: "Users",
      column: "TimeZone");

    migrationBuilder.CreateIndex(
      name: "IX_Users_UniqueName",
      schema: "Identity",
      table: "Users",
      column: "UniqueName");

    migrationBuilder.CreateIndex(
      name: "IX_Users_UpdatedOn",
      schema: "Identity",
      table: "Users",
      column: "UpdatedOn");
  }
}
