using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Portal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "portal");

            migrationBuilder.CreateTable(
                name: "audit_logs",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Action = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Changes = table.Column<string>(type: "jsonb", nullable: true),
                    Summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TraceId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    DeviceLabel = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "email_changes",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    NewEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SupersededAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_email_changes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "email_template_defaults",
                schema: "portal",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Fields = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_email_template_defaults", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "email_templates",
                schema: "portal",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    VersionedBy = table.Column<string>(type: "text", nullable: true),
                    VersionedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Fields = table.Column<string>(type: "jsonb", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_email_templates", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "export_files",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Rows = table.Column<int>(type: "integer", nullable: false),
                    Content = table.Column<byte[]>(type: "bytea", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_export_files", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "invitations",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SupersededAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    InvitedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invitations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "labels",
                schema: "portal",
                columns: table => new
                {
                    Group = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Key = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Name = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_labels", x => new { x.Group, x.Key });
                });

            migrationBuilder.CreateTable(
                name: "notification_preferences",
                schema: "portal",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    InApp = table.Column<bool>(type: "boolean", nullable: false),
                    Email = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_preferences", x => new { x.UserId, x.Type });
                });

            migrationBuilder.CreateTable(
                name: "notification_templates",
                schema: "portal",
                columns: table => new
                {
                    Type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Subject = table.Column<string>(type: "jsonb", nullable: false),
                    Body = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_templates", x => x.Type);
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ArgsJson = table.Column<string>(type: "jsonb", nullable: false),
                    Path = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    InApp = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "permission_groups",
                schema: "portal",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "jsonb", nullable: false),
                    Description = table.Column<string>(type: "jsonb", nullable: false),
                    Tag = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    TagLabel = table.Column<string>(type: "jsonb", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permission_groups", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                schema: "portal",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GroupKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MenuKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "jsonb", nullable: false),
                    Description = table.Column<string>(type: "jsonb", nullable: false),
                    Sensitive = table.Column<bool>(type: "boolean", nullable: false),
                    Irreversible = table.Column<bool>(type: "boolean", nullable: false),
                    SupportsScope = table.Column<bool>(type: "boolean", nullable: false),
                    MaxScope = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permissions", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReplacedById = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastUsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedReason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RememberDevice = table.Column<bool>(type: "boolean", nullable: false),
                    UserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DeviceLabel = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DeviceKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    VersionedBy = table.Column<string>(type: "text", nullable: true),
                    VersionedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsSystem = table.Column<bool>(type: "boolean", nullable: false),
                    Audience = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    Mark = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    Tint = table.Column<int>(type: "integer", nullable: false),
                    RequiresTwoFactor = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "search_actions",
                schema: "portal",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "jsonb", nullable: false),
                    Path = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PermissionCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_search_actions", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "system_settings",
                schema: "portal",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    VersionedBy = table.Column<string>(type: "text", nullable: true),
                    VersionedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Value = table.Column<string>(type: "jsonb", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_settings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "menus",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    SectionKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "jsonb", nullable: false),
                    Icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Path = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PermissionCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menus_menus_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "portal",
                        principalTable: "menus",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_menus_permissions_PermissionCode",
                        column: x => x.PermissionCode,
                        principalSchema: "portal",
                        principalTable: "permissions",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "portal",
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    PermissionCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Scope = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_role_permissions_permissions_PermissionCode",
                        column: x => x.PermissionCode,
                        principalSchema: "portal",
                        principalTable: "permissions",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_role_permissions_roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "portal",
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                schema: "portal",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                schema: "portal",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "portal",
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                schema: "portal",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                });

            migrationBuilder.CreateTable(
                name: "departments",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    VersionedBy = table.Column<string>(type: "text", nullable: true),
                    VersionedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    HeadUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Path = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_departments_departments_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "portal",
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    VersionedBy = table.Column<string>(type: "text", nullable: true),
                    VersionedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    JobTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    AvatarUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DepartmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    PermVersion = table.Column<int>(type: "integer", nullable: false),
                    TwoFactorRequiredBy = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastActiveAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LockReason = table.Column<string>(type: "text", nullable: true),
                    LockedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PasswordChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TwoFactorEnabledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PreferredLanguage = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Theme = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Density = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    TimeZone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DateFormat = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    RecoveryCodesHash = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_users_departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalSchema: "portal",
                        principalTable: "departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                schema: "portal",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                schema: "portal",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                schema: "portal",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                schema: "portal",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_ActorId",
                schema: "portal",
                table: "audit_logs",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_At",
                schema: "portal",
                table: "audit_logs",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_EntityType_EntityId",
                schema: "portal",
                table: "audit_logs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_departments_Code",
                schema: "portal",
                table: "departments",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_departments_HeadUserId",
                schema: "portal",
                table: "departments",
                column: "HeadUserId");

            migrationBuilder.CreateIndex(
                name: "IX_departments_Name",
                schema: "portal",
                table: "departments",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_departments_ParentId",
                schema: "portal",
                table: "departments",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_departments_Path",
                schema: "portal",
                table: "departments",
                column: "Path");

            migrationBuilder.CreateIndex(
                name: "IX_email_changes_TokenHash",
                schema: "portal",
                table: "email_changes",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_email_changes_UserId",
                schema: "portal",
                table: "email_changes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_export_files_ExpiresAt",
                schema: "portal",
                table: "export_files",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_export_files_OwnerId",
                schema: "portal",
                table: "export_files",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_invitations_TokenHash",
                schema: "portal",
                table: "invitations",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invitations_UserId",
                schema: "portal",
                table: "invitations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_menus_Key",
                schema: "portal",
                table: "menus",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menus_ParentId",
                schema: "portal",
                table: "menus",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_menus_PermissionCode",
                schema: "portal",
                table: "menus",
                column: "PermissionCode");

            migrationBuilder.CreateIndex(
                name: "IX_notifications_UserId_CreatedAt",
                schema: "portal",
                table: "notifications",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_permissions_GroupKey",
                schema: "portal",
                table: "permissions",
                column: "GroupKey");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_FamilyId",
                schema: "portal",
                table: "refresh_tokens",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_TokenHash",
                schema: "portal",
                table: "refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_UserId_RevokedAt",
                schema: "portal",
                table: "refresh_tokens",
                columns: new[] { "UserId", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_PermissionCode",
                schema: "portal",
                table: "role_permissions",
                column: "PermissionCode");

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_RoleId_PermissionCode",
                schema: "portal",
                table: "role_permissions",
                columns: new[] { "RoleId", "PermissionCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_roles_IsDefault",
                schema: "portal",
                table: "roles",
                column: "IsDefault",
                unique: true,
                filter: "\"IsDefault\"");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "portal",
                table: "roles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "portal",
                table: "users",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_users_DepartmentId",
                schema: "portal",
                table: "users",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_users_Status",
                schema: "portal",
                table: "users",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "portal",
                table: "users",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserClaims_users_UserId",
                schema: "portal",
                table: "AspNetUserClaims",
                column: "UserId",
                principalSchema: "portal",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserLogins_users_UserId",
                schema: "portal",
                table: "AspNetUserLogins",
                column: "UserId",
                principalSchema: "portal",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserRoles_users_UserId",
                schema: "portal",
                table: "AspNetUserRoles",
                column: "UserId",
                principalSchema: "portal",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUserTokens_users_UserId",
                schema: "portal",
                table: "AspNetUserTokens",
                column: "UserId",
                principalSchema: "portal",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_departments_users_HeadUserId",
                schema: "portal",
                table: "departments",
                column: "HeadUserId",
                principalSchema: "portal",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Reference data the portal needs on an empty database: permission catalog, menus, search actions,
            // labels, notification templates and the default email templates.
            migrationBuilder.Sql(@"-- permission_groups
INSERT INTO portal.permission_groups (""Key"", ""Name"", ""Description"", ""Tag"", ""TagLabel"", ""SortOrder"") VALUES ('admin', '{""en"": ""Administration"", ""vi"": ""Qu%E1%BA%A3n%20tr%E1%BB%8B""}', '{""en"": ""Users%2C%20departments%2C%20activity%20log"", ""vi"": ""Ng%C6%B0%E1%BB%9Di%20d%C3%B9ng%2C%20ph%C3%B2ng%20ban%2C%20nh%E1%BA%ADt%20k%C3%BD""}', 'core', '{""en"": ""Core"", ""vi"": ""L%C3%B5i""}', 1);
INSERT INTO portal.permission_groups (""Key"", ""Name"", ""Description"", ""Tag"", ""TagLabel"", ""SortOrder"") VALUES ('leave', '{""en"": ""Requests"", ""vi"": ""%C4%90%C6%A1n%20t%E1%BB%AB""}', '{""en"": ""Leave%20and%20overtime%20%E2%80%94%20permissions%20are%20defined%20by%20the%20module%20itself"", ""vi"": ""Ngh%E1%BB%89%20ph%C3%A9p%2C%20l%C3%A0m%20th%C3%AAm%20gi%E1%BB%9D%20%E2%80%94%20quy%E1%BB%81n%20do%20module%20t%E1%BB%B1%20%C4%91%E1%BB%8Bnh%20ngh%C4%A9a""}', 'example', '{""en"": ""Example%20business%20module"", ""vi"": ""V%C3%AD%20d%E1%BB%A5%20module%20nghi%E1%BB%87p%20v%E1%BB%A5""}', 2);


--
--

-- permissions
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.view', 'admin', '{""en"": ""View%20list%20%26%20profiles"", ""vi"": ""Xem%20danh%20s%C3%A1ch%20%26%20h%E1%BB%93%20s%C6%A1""}', '{""en"": ""See%20staff%20list%20and%20contact%20details"", ""vi"": ""Th%E1%BA%A5y%20danh%20s%C3%A1ch%20nh%C3%A2n%20s%E1%BB%B1%20v%C3%A0%20th%C3%B4ng%20tin%20li%C3%AAn%20h%E1%BB%87""}', false, false, true, 'Company', 1, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.invite', 'admin', '{""en"": ""Invite%20new%20users"", ""vi"": ""M%E1%BB%9Di%20ng%C6%B0%E1%BB%9Di%20d%C3%B9ng%20m%E1%BB%9Bi""}', '{""en"": ""Send%20account%20invitation%20emails"", ""vi"": ""G%E1%BB%ADi%20email%20m%E1%BB%9Di%20t%E1%BA%A1o%20t%C3%A0i%20kho%E1%BA%A3n""}', false, false, false, 'Company', 2, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.edit', 'admin', '{""en"": ""Edit%20information"", ""vi"": ""S%E1%BB%ADa%20th%C3%B4ng%20tin""}', '{""en"": ""Change%20name%2C%20department%2C%20job%20title"", ""vi"": ""%C4%90%E1%BB%95i%20t%C3%AAn%2C%20ph%C3%B2ng%20ban%2C%20ch%E1%BB%A9c%20danh""}', false, false, true, 'Company', 3, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.assign_role', 'admin', '{""en"": ""Assign%20roles"", ""vi"": ""G%C3%A1n%20vai%20tr%C3%B2""}', '{""en"": ""Grant%20or%20remove%20roles%20for%20others"", ""vi"": ""C%E1%BA%A5p%20ho%E1%BA%B7c%20g%E1%BB%A1%20vai%20tr%C3%B2%20cho%20ng%C6%B0%E1%BB%9Di%20kh%C3%A1c""}', true, false, false, 'Company', 4, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.lock', 'admin', '{""en"": ""Lock%20%2F%20unlock%20accounts"", ""vi"": ""Kho%C3%A1%20%2F%20m%E1%BB%9F%20kho%C3%A1%20t%C3%A0i%20kho%E1%BA%A3n""}', '{""en"": ""Temporarily%20block%20sign-in"", ""vi"": ""Ch%E1%BA%B7n%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BA%A1m%20th%E1%BB%9Di""}', true, false, false, 'Company', 5, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.reset_credentials', 'admin', '{""en"": ""Reset%20password%20%26%202FA"", ""vi"": ""%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%20%26%202FA""}', '{""en"": ""Force%20the%20user%20to%20set%20them%20up%20again%20at%20sign-in"", ""vi"": ""Bu%E1%BB%99c%20ng%C6%B0%E1%BB%9Di%20d%C3%B9ng%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%20khi%20%C4%91%C4%83ng%20nh%E1%BA%ADp""}', true, false, false, 'Company', 6, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.export', 'admin', '{""en"": ""Export%20list%20as%20CSV"", ""vi"": ""Xu%E1%BA%A5t%20danh%20s%C3%A1ch%20CSV""}', '{""en"": ""Download%20the%20user%20list"", ""vi"": ""T%E1%BA%A3i%20danh%20s%C3%A1ch%20ng%C6%B0%E1%BB%9Di%20d%C3%B9ng%20v%E1%BB%81%20m%C3%A1y""}', false, false, false, 'Company', 7, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('users.delete', 'admin', '{""en"": ""Delete%20permanently"", ""vi"": ""Xo%C3%A1%20v%C4%A9nh%20vi%E1%BB%85n""}', '{""en"": ""Delete%20the%20account%20and%20related%20data"", ""vi"": ""Xo%C3%A1%20t%C3%A0i%20kho%E1%BA%A3n%20v%C3%A0%20d%E1%BB%AF%20li%E1%BB%87u%20li%C3%AAn%20quan""}', true, true, false, 'Company', 8, 'admin.users');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('roles.view', 'admin', '{""en"": ""View%20roles"", ""vi"": ""Xem%20vai%20tr%C3%B2""}', '{""en"": ""View%20roles%20and%20permissions"", ""vi"": ""Xem%20vai%20tr%C3%B2%20v%C3%A0%20quy%E1%BB%81n%20h%E1%BA%A1n""}', false, false, false, 'Company', 9, 'admin.roles');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('roles.manage', 'admin', '{""en"": ""Manage%20roles"", ""vi"": ""Qu%E1%BA%A3n%20l%C3%BD%20vai%20tr%C3%B2""}', '{""en"": ""Create%2C%20edit%2C%20delete%20roles%20and%20permissions"", ""vi"": ""T%E1%BA%A1o%2C%20s%E1%BB%ADa%2C%20xo%C3%A1%20vai%20tr%C3%B2%20v%C3%A0%20quy%E1%BB%81n""}', true, false, false, 'Company', 10, 'admin.roles');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('departments.view', 'admin', '{""en"": ""View%20departments"", ""vi"": ""Xem%20c%C6%A1%20c%E1%BA%A5u%20ph%C3%B2ng%20ban""}', '{""en"": ""See%20the%20department%20chart%20and%20list"", ""vi"": ""Th%E1%BA%A5y%20s%C6%A1%20%C4%91%E1%BB%93%20v%C3%A0%20danh%20s%C3%A1ch%20ph%C3%B2ng%20ban""}', false, false, true, 'Company', 11, 'admin.departments');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('departments.manage', 'admin', '{""en"": ""Create%20%26%20edit%20departments"", ""vi"": ""T%E1%BA%A1o%20%26%20s%E1%BB%ADa%20ph%C3%B2ng%20ban""}', '{""en"": ""Add%2C%20rename%2C%20merge%20departments"", ""vi"": ""Th%C3%AAm%2C%20%C4%91%E1%BB%95i%20t%C3%AAn%2C%20g%E1%BB%99p%20ph%C3%B2ng%20ban""}', false, false, true, 'Company', 12, 'admin.departments');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('departments.assign_head', 'admin', '{""en"": ""Assign%20department%20head"", ""vi"": ""Ch%E1%BB%89%20%C4%91%E1%BB%8Bnh%20tr%C6%B0%E1%BB%9Fng%20ph%C3%B2ng""}', '{""en"": ""The%20chosen%20person%20approves%20on%20behalf%20of%20the%20department"", ""vi"": ""Ng%C6%B0%E1%BB%9Di%20%C4%91%C6%B0%E1%BB%A3c%20ch%E1%BB%8Dn%20s%E1%BA%BD%20duy%E1%BB%87t%20thay%20ph%C3%B2ng%20ban""}', true, false, false, 'Company', 13, 'admin.departments');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('audit.view', 'admin', '{""en"": ""View%20log"", ""vi"": ""Xem%20nh%E1%BA%ADt%20k%C3%BD""}', '{""en"": ""See%20who%20did%20what%2C%20and%20when"", ""vi"": ""Th%E1%BA%A5y%20ai%20%C4%91%C3%A3%20l%C3%A0m%20g%C3%AC%2C%20l%C3%BAc%20n%C3%A0o""}', false, false, false, 'Company', 14, 'admin.audit');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('audit.export', 'admin', '{""en"": ""Export%20log"", ""vi"": ""Xu%E1%BA%A5t%20nh%E1%BA%ADt%20k%C3%BD""}', '{""en"": ""Download%20the%20log%20for%20reconciliation"", ""vi"": ""T%E1%BA%A3i%20nh%E1%BA%ADt%20k%C3%BD%20v%E1%BB%81%20%C4%91%E1%BB%83%20%C4%91%E1%BB%91i%20chi%E1%BA%BFu""}', true, false, false, 'Company', 15, 'admin.audit');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('settings.view', 'admin', '{""en"": ""View%20general%20settings"", ""vi"": ""Xem%20c%C3%A0i%20%C4%91%E1%BA%B7t%20chung""}', '{""en"": ""See%20company%2C%20security%20and%20maintenance%20settings"", ""vi"": ""Th%E1%BA%A5y%20c%E1%BA%A5u%20h%C3%ACnh%20c%C3%B4ng%20ty%2C%20b%E1%BA%A3o%20m%E1%BA%ADt%2C%20b%E1%BA%A3o%20tr%C3%AC""}', false, false, false, 'Company', 16, 'admin.settings');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('settings.manage', 'admin', '{""en"": ""Change%20general%20settings"", ""vi"": ""S%E1%BB%ADa%20c%C3%A0i%20%C4%91%E1%BA%B7t%20chung""}', '{""en"": ""Change%20configuration%20that%20applies%20to%20everyone"", ""vi"": ""%C4%90%E1%BB%95i%20c%E1%BA%A5u%20h%C3%ACnh%20%C3%A1p%20d%E1%BB%A5ng%20cho%20m%E1%BB%8Di%20ng%C6%B0%E1%BB%9Di""}', false, false, false, 'Company', 17, 'admin.settings');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('leave.view_others', 'leave', '{""en"": ""View%20others%27%20requests"", ""vi"": ""Xem%20%C4%91%C6%A1n%20c%E1%BB%A7a%20ng%C6%B0%E1%BB%9Di%20kh%C3%A1c""}', '{""en"": ""Not%20only%20your%20own%20requests"", ""vi"": ""Kh%C3%B4ng%20ch%E1%BB%89%20%C4%91%C6%A1n%20c%E1%BB%A7a%20ch%C3%ADnh%20m%C3%ACnh""}', false, false, true, 'Company', 18, 'leave.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('leave.approve_l1', 'leave', '{""en"": ""Level%201%20approval"", ""vi"": ""Duy%E1%BB%87t%20c%E1%BA%A5p%201""}', '{""en"": ""The%20first%20approval%20step"", ""vi"": ""B%C6%B0%E1%BB%9Bc%20duy%E1%BB%87t%20%C4%91%E1%BA%A7u%20ti%C3%AAn%20c%E1%BB%A7a%20%C4%91%C6%A1n""}', false, false, false, 'Company', 19, 'leave.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('leave.approve_final', 'leave', '{""en"": ""Final%20approval"", ""vi"": ""Duy%E1%BB%87t%20c%E1%BA%A5p%20cu%E1%BB%91i""}', '{""en"": ""Once%20approved%20the%20request%20takes%20effect"", ""vi"": ""Duy%E1%BB%87t%20xong%20l%C3%A0%20%C4%91%C6%A1n%20c%C3%B3%20hi%E1%BB%87u%20l%E1%BB%B1c""}', false, false, false, 'Company', 20, 'leave.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('leave.cancel_approved', 'leave', '{""en"": ""Cancel%20approved%20requests"", ""vi"": ""Hu%E1%BB%B7%20%C4%91%C6%A1n%20%C4%91%C3%A3%20duy%E1%BB%87t""}', '{""en"": ""The%20request%20is%20cancelled%20and%20leave%20days%20are%20refunded"", ""vi"": ""%C4%90%C6%A1n%20s%E1%BA%BD%20b%E1%BB%8B%20hu%E1%BB%B7%20v%C3%A0%20ho%C3%A0n%20ng%C3%A0y%20ph%C3%A9p""}', true, false, false, 'Company', 21, 'leave.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('leave.view_reports', 'leave', '{""en"": ""View%20leave%20reports"", ""vi"": ""Xem%20b%C3%A1o%20c%C3%A1o%20ng%C3%A0y%20ph%C3%A9p""}', '{""en"": ""Leave%20summary%20by%20person%20and%20department"", ""vi"": ""T%E1%BB%95ng%20h%E1%BB%A3p%20ng%C3%A0y%20ph%C3%A9p%20theo%20ng%C6%B0%E1%BB%9Di%2C%20ph%C3%B2ng""}', false, false, false, 'Company', 22, 'leave.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('leave.configure_types', 'leave', '{""en"": ""Configure%20leave%20types%20%26%20quotas"", ""vi"": ""C%E1%BA%A5u%20h%C3%ACnh%20lo%E1%BA%A1i%20ph%C3%A9p%20%26%20h%E1%BA%A1n%20m%E1%BB%A9c""}', '{""en"": ""Set%20leave%20days%20and%20leave%20types"", ""vi"": ""%C4%90%E1%BA%B7t%20s%E1%BB%91%20ng%C3%A0y%20ph%C3%A9p%20v%C3%A0%20c%C3%A1c%20lo%E1%BA%A1i%20ph%C3%A9p""}', true, false, false, 'Company', 23, 'leave.requests');


--
--

-- menus
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('710d8d03-fc11-4b10-aaa9-64a0014d0c7f', 'admin.dashboard', NULL, NULL, '{""en"": ""Dashboard"", ""vi"": ""B%E1%BA%A3ng%20%C4%91i%E1%BB%81u%20khi%E1%BB%83n""}', 'dashboard', '/admin/dashboard', NULL, 1, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('c95b5c2b-9f51-4ca9-aea2-9c15e400bf6b', 'admin.users', NULL, 'admin', '{""en"": ""Users"", ""vi"": ""Ng%C6%B0%E1%BB%9Di%20d%C3%B9ng""}', 'users', '/admin/users', 'users.view', 10, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('fd30ad67-79b5-44bf-bf2d-65b505c1fda0', 'admin.roles', NULL, 'admin', '{""en"": ""Roles%20%26%20permissions"", ""vi"": ""Vai%20tr%C3%B2%20%26%20quy%E1%BB%81n""}', 'shield', '/admin/roles', 'roles.view', 20, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('6ebc916c-4845-4ae1-9371-7331e94565e0', 'admin.departments', NULL, 'admin', '{""en"": ""Departments"", ""vi"": ""Ph%C3%B2ng%20ban""}', 'building', '/admin/departments', 'departments.view', 25, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('46a1f5de-41e6-4287-9c79-a2d17a351c60', 'admin.audit', NULL, 'admin', '{""en"": ""Activity%20log"", ""vi"": ""Nh%E1%BA%ADt%20k%C3%BD%20ho%E1%BA%A1t%20%C4%91%E1%BB%99ng""}', 'activity', '/admin/audit', 'audit.view', 30, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('de7bbc36-81b7-4a52-9a98-31a774698b99', 'admin.settings', NULL, 'admin', '{""en"": ""General%20settings"", ""vi"": ""C%C3%A0i%20%C4%91%E1%BA%B7t%20chung""}', 'sliders', '/admin/settings', 'settings.view', 40, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('a4dd9050-706b-4b3c-b858-7af616a6b2de', 'leave.requests', NULL, NULL, '{""en"": ""Requests"", ""vi"": ""%C4%90%C6%A1n%20t%E1%BB%AB""}', NULL, NULL, NULL, 100, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('0dea883f-feae-48a1-9532-1ace59f89a20', 'admin.settings.company', 'de7bbc36-81b7-4a52-9a98-31a774698b99', NULL, '{""en"": ""Company"", ""vi"": ""C%C3%B4ng%20ty""}', NULL, '/admin/settings/company', 'settings.view', 1, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('20a3e2a9-d53b-46f0-b93b-5ca4032d2cc9', 'admin.settings.security', 'de7bbc36-81b7-4a52-9a98-31a774698b99', NULL, '{""en"": ""Security"", ""vi"": ""B%E1%BA%A3o%20m%E1%BA%ADt""}', NULL, '/admin/settings/security', 'settings.view', 2, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('77503fb9-e6bd-4a46-8997-61fe08244cfa', 'admin.settings.maintenance', 'de7bbc36-81b7-4a52-9a98-31a774698b99', NULL, '{""en"": ""Maintenance"", ""vi"": ""B%E1%BA%A3o%20tr%C3%AC""}', NULL, '/admin/settings/maintenance', 'settings.view', 4, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('cf3f1efe-1362-4804-a02c-e24449bc9e0a', 'admin.settings.email_templates', 'de7bbc36-81b7-4a52-9a98-31a774698b99', NULL, '{""en"": ""Email%20templates"", ""vi"": ""M%E1%BA%ABu%20email""}', NULL, '/admin/settings/email-templates', 'settings.view', 5, true);


--
--

-- search_actions
INSERT INTO portal.search_actions (""Key"", ""Title"", ""Path"", ""PermissionCode"", ""SortOrder"") VALUES ('schedule_maintenance', '{""en"": ""Schedule%20maintenance"", ""vi"": ""%C4%90%E1%BA%B7t%20l%E1%BB%8Bch%20b%E1%BA%A3o%20tr%C3%AC""}', '/admin/settings/maintenance', 'settings.manage', 1);
INSERT INTO portal.search_actions (""Key"", ""Title"", ""Path"", ""PermissionCode"", ""SortOrder"") VALUES ('import_users', '{""en"": ""Import%20users%20from%20a%20CSV%20file"", ""vi"": ""Nh%E1%BA%ADp%20ng%C6%B0%E1%BB%9Di%20d%C3%B9ng%20t%E1%BB%AB%20file%20CSV""}', '/admin/users/import', 'users.invite', 2);
INSERT INTO portal.search_actions (""Key"", ""Title"", ""Path"", ""PermissionCode"", ""SortOrder"") VALUES ('change_security', '{""en"": ""Change%20the%20password%20policy"", ""vi"": ""%C4%90%E1%BB%95i%20ch%C3%ADnh%20s%C3%A1ch%20m%E1%BA%ADt%20kh%E1%BA%A9u""}', '/admin/settings/security', 'settings.manage', 3);


--
--

-- labels
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'AppUser', '{""en"": ""User"", ""vi"": ""Ng%C6%B0%E1%BB%9Di%20d%C3%B9ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'User', '{""en"": ""User"", ""vi"": ""Ng%C6%B0%E1%BB%9Di%20d%C3%B9ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'AppRole', '{""en"": ""Role"", ""vi"": ""Vai%20tr%C3%B2""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'Role', '{""en"": ""Role"", ""vi"": ""Vai%20tr%C3%B2""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'RolePermission', '{""en"": ""Role%20permission"", ""vi"": ""Quy%E1%BB%81n%20c%E1%BB%A7a%20vai%20tr%C3%B2""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'Department', '{""en"": ""Department"", ""vi"": ""Ph%C3%B2ng%20ban""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'Auth', '{""en"": ""Sign-in"", ""vi"": ""%C4%90%C4%83ng%20nh%E1%BA%ADp""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'Session', '{""en"": ""Session"", ""vi"": ""Phi%C3%AAn%20%C4%91%C4%83ng%20nh%E1%BA%ADp""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'Settings', '{""en"": ""General%20settings"", ""vi"": ""C%C3%A0i%20%C4%91%E1%BA%B7t%20chung""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'Cleanup', '{""en"": ""Data%20cleanup"", ""vi"": ""D%E1%BB%8Dn%20d%E1%BA%B9p%20d%E1%BB%AF%20li%E1%BB%87u""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'AuditLog', '{""en"": ""Activity%20log"", ""vi"": ""Nh%E1%BA%ADt%20k%C3%BD%20ho%E1%BA%A1t%20%C4%91%E1%BB%99ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.FullName', '{""en"": ""Full%20name"", ""vi"": ""H%E1%BB%8D%20v%C3%A0%20t%C3%AAn""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.JobTitle', '{""en"": ""Job%20title"", ""vi"": ""Ch%E1%BB%A9c%20danh""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.AvatarUrl', '{""en"": ""Avatar"", ""vi"": ""%E1%BA%A2nh%20%C4%91%E1%BA%A1i%20di%E1%BB%87n""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.DepartmentId', '{""en"": ""Department"", ""vi"": ""Ph%C3%B2ng%20ban""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.Status', '{""en"": ""Status"", ""vi"": ""Tr%E1%BA%A1ng%20th%C3%A1i""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.Email', '{""en"": ""Email"", ""vi"": ""Email""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.UserName', '{""en"": ""Username"", ""vi"": ""T%C3%AAn%20%C4%91%C4%83ng%20nh%E1%BA%ADp""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.PhoneNumber', '{""en"": ""Phone%20number"", ""vi"": ""S%E1%BB%91%20%C4%91i%E1%BB%87n%20tho%E1%BA%A1i""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.EmailConfirmed', '{""en"": ""Email%20confirmed"", ""vi"": ""%C4%90%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20email""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.PhoneNumberConfirmed', '{""en"": ""Phone%20number%20confirmed"", ""vi"": ""%C4%90%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20s%E1%BB%91%20%C4%91i%E1%BB%87n%20tho%E1%BA%A1i""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.TwoFactorEnabled', '{""en"": ""Two-factor%20enabled"", ""vi"": ""B%E1%BA%ADt%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.TwoFactorRequiredBy', '{""en"": ""Two-factor%20required%20by"", ""vi"": ""H%E1%BA%A1n%20b%E1%BA%ADt%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.TwoFactorEnabledAt', '{""en"": ""Two-factor%20enabled%20on"", ""vi"": ""Ng%C3%A0y%20b%E1%BA%ADt%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.LockoutEnabled', '{""en"": ""Lockout%20enabled"", ""vi"": ""Cho%20ph%C3%A9p%20kho%C3%A1%20t%C3%A0i%20kho%E1%BA%A3n""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.LockReason', '{""en"": ""Lock%20reason"", ""vi"": ""L%C3%BD%20do%20kho%C3%A1""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.LockedAt', '{""en"": ""Locked%20at"", ""vi"": ""Th%E1%BB%9Di%20%C4%91i%E1%BB%83m%20kho%C3%A1""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.PasswordChangedAt', '{""en"": ""Password%20changed%20on"", ""vi"": ""Ng%C3%A0y%20%C4%91%E1%BB%95i%20m%E1%BA%ADt%20kh%E1%BA%A9u""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.LastActiveAt', '{""en"": ""Last%20active"", ""vi"": ""Ho%E1%BA%A1t%20%C4%91%E1%BB%99ng%20g%E1%BA%A7n%20nh%E1%BA%A5t""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.PreferredLanguage', '{""en"": ""Language"", ""vi"": ""Ng%C3%B4n%20ng%E1%BB%AF""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.Theme', '{""en"": ""Theme"", ""vi"": ""Giao%20di%E1%BB%87n""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.Density', '{""en"": ""Display%20density"", ""vi"": ""M%E1%BA%ADt%20%C4%91%E1%BB%99%20hi%E1%BB%83n%20th%E1%BB%8B""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.TimeZone', '{""en"": ""Time%20zone"", ""vi"": ""M%C3%BAi%20gi%E1%BB%9D""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppUser.DateFormat', '{""en"": ""Date%20format"", ""vi"": ""%C4%90%E1%BB%8Bnh%20d%E1%BA%A1ng%20ng%C3%A0y""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.Name', '{""en"": ""Role%20name"", ""vi"": ""T%C3%AAn%20vai%20tr%C3%B2""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.Description', '{""en"": ""Description"", ""vi"": ""M%C3%B4%20t%E1%BA%A3""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.IsSystem', '{""en"": ""System%20role"", ""vi"": ""Vai%20tr%C3%B2%20h%E1%BB%87%20th%E1%BB%91ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.Audience', '{""en"": ""Audience"", ""vi"": ""%C4%90%E1%BB%91i%20t%C6%B0%E1%BB%A3ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.IsDefault', '{""en"": ""Default%20role"", ""vi"": ""Vai%20tr%C3%B2%20m%E1%BA%B7c%20%C4%91%E1%BB%8Bnh""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.Mark', '{""en"": ""Mark"", ""vi"": ""K%C3%BD%20hi%E1%BB%87u""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.Tint', '{""en"": ""Colour"", ""vi"": ""M%C3%A0u""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'AppRole.RequiresTwoFactor', '{""en"": ""Requires%20two-factor"", ""vi"": ""B%E1%BA%AFt%20bu%E1%BB%99c%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'Department.Name', '{""en"": ""Department%20name"", ""vi"": ""T%C3%AAn%20ph%C3%B2ng%20ban""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'Department.Code', '{""en"": ""Code"", ""vi"": ""M%C3%A3%20ph%C3%B2ng%20ban""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'Department.Description', '{""en"": ""Description"", ""vi"": ""M%C3%B4%20t%E1%BA%A3""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'Department.ParentId', '{""en"": ""Parent%20department"", ""vi"": ""Ph%C3%B2ng%20ban%20cha""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'Department.HeadUserId', '{""en"": ""Head%20of%20department"", ""vi"": ""Tr%C6%B0%E1%BB%9Fng%20ph%C3%B2ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'Department.Path', '{""en"": ""Tree%20path"", ""vi"": ""%C4%90%C6%B0%E1%BB%9Dng%20d%E1%BA%ABn%20c%C3%A2y""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'RolePermission.RoleId', '{""en"": ""Role"", ""vi"": ""Vai%20tr%C3%B2""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'RolePermission.PermissionCode', '{""en"": ""Permission"", ""vi"": ""Quy%E1%BB%81n""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.field', 'RolePermission.Scope', '{""en"": ""Scope"", ""vi"": ""Ph%E1%BA%A1m%20vi""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'footer', '{""en"": ""Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D%20%C2%B7%20Internal%20portal.%20Please%20don%E2%80%99t%20reply."", ""vi"": ""Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D%20%C2%B7%20C%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fallback_link', '{""en"": ""If%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%20%7B%7Blink%7D%7D"", ""vi"": ""N%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%20%7B%7Blink%7D%7D""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'hello', '{""en"": ""Hi%20%7B%7Bten_nguoi_nhan%7D%7D%2C"", ""vi"": ""Ch%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'nguoi_dat_lai', '{""en"": ""Nguy%E1%BB%85n%20Minh%20Anh"", ""vi"": ""Nguy%E1%BB%85n%20Minh%20Anh""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'thiet_bi', '{""en"": ""Safari%20%C2%B7%20iPhone"", ""vi"": ""Safari%20%C2%B7%20iPhone""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'vi_tri', '{""en"": ""Hanoi%2C%20Vietnam"", ""vi"": ""H%C3%A0%20N%E1%BB%99i%2C%20Vi%E1%BB%87t%20Nam""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.invitation', '{""en"": ""This%20invitation%20expires%20on%20%7B%7Bhan_loi_moi%7D%7D.%20If%20it%20expires%2C%20ask%20an%20admin%20to%20resend%20it.%20If%20you%20weren%E2%80%99t%20expecting%20this%2C%20you%20can%20ignore%20it."", ""vi"": ""L%E1%BB%9Di%20m%E1%BB%9Di%20h%E1%BA%BFt%20h%E1%BA%A1n%20ng%C3%A0y%20%7B%7Bhan_loi_moi%7D%7D.%20H%E1%BA%BFt%20h%E1%BA%A1n%20th%C3%AC%20nh%E1%BB%9D%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20g%E1%BB%ADi%20l%E1%BA%A1i.%20N%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20bi%E1%BA%BFt%20l%E1%BB%9Di%20m%E1%BB%9Di%20n%C3%A0y%2C%20c%E1%BB%A9%20b%E1%BB%8F%20qua%20email.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.password_reset', '{""en"": ""This%20link%20can%20be%20used%20once%20and%20expires%20in%20%7B%7Bhan_lien_ket%7D%7D.%20Didn%E2%80%99t%20ask%20for%20this%3F%20Ignore%20this%20email%20%E2%80%94%20your%20current%20password%20still%20works."", ""vi"": ""Li%C3%AAn%20k%E1%BA%BFt%20d%C3%B9ng%20m%E1%BB%99t%20l%E1%BA%A7n%2C%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%20%7B%7Bhan_lien_ket%7D%7D.%20Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%20y%C3%AAu%20c%E1%BA%A7u%3F%20B%E1%BB%8F%20qua%20email%20n%C3%A0y%2C%20m%E1%BA%ADt%20kh%E1%BA%A9u%20c%C5%A9%20v%E1%BA%ABn%20d%C3%B9ng%20%C4%91%C6%B0%E1%BB%A3c.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.email_change', '{""en"": ""This%20link%20expires%20in%20%7B%7Bhan_lien_ket%7D%7D.%20Until%20then%2C%20keep%20signing%20in%20with%20%7B%7Bemail_cu%7D%7D."", ""vi"": ""Li%C3%AAn%20k%E1%BA%BFt%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%20%7B%7Bhan_lien_ket%7D%7D.%20T%E1%BB%9Bi%20khi%20x%C3%A1c%20nh%E1%BA%ADn%2C%20b%E1%BA%A1n%20v%E1%BA%ABn%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20b%E1%BA%B1ng%20%7B%7Bemail_cu%7D%7D.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.email_change_notice', '{""en"": ""The%20change%20only%20takes%20effect%20once%20the%20new%20address%20is%20confirmed.%20If%20you%20don%E2%80%99t%20recognise%20this%2C%20contact%20an%20admin."", ""vi"": ""%C4%90%E1%BB%95i%20email%20ch%E1%BB%89%20c%C3%B3%20hi%E1%BB%87u%20l%E1%BB%B1c%20khi%20email%20m%E1%BB%9Bi%20%C4%91%C6%B0%E1%BB%A3c%20x%C3%A1c%20nh%E1%BA%ADn.%20N%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20bi%E1%BA%BFt%20vi%E1%BB%87c%20n%C3%A0y%2C%20li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.two_factor_reset', '{""en"": ""If%20you%20didn%E2%80%99t%20ask%20for%20this%2C%20tell%20an%20admin%20right%20away%20and%20change%20your%20password."", ""vi"": ""N%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20nh%E1%BB%9D%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%2C%20b%C3%A1o%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ngay%20v%C3%A0%20%C4%91%E1%BB%95i%20m%E1%BA%ADt%20kh%E1%BA%A9u.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.new_device', '{""en"": ""If%20this%20was%20you%2C%20there%E2%80%99s%20nothing%20to%20do.%20If%20not%2C%20use%20the%20button%20to%20sign%20that%20device%20out%2C%20then%20change%20your%20password."", ""vi"": ""L%C3%A0%20b%E1%BA%A1n%20th%C3%AC%20kh%C3%B4ng%20c%E1%BA%A7n%20l%C3%A0m%20g%C3%AC.%20Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%3F%20B%E1%BA%A5m%20n%C3%BAt%20tr%C3%AAn%20%C4%91%E1%BB%83%20%C4%91%C4%83ng%20xu%E1%BA%A5t%20thi%E1%BA%BFt%20b%E1%BB%8B%20%C4%91%C3%B3%2C%20r%E1%BB%93i%20%C4%91%E1%BB%95i%20m%E1%BA%ADt%20kh%E1%BA%A9u.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.account_locked', '{""en"": ""Your%20data%20is%20kept.%20If%20you%20think%20this%20is%20a%20mistake%2C%20contact%20an%20admin%20or%20HR.%0A%0AThis%20email%20doesn%E2%80%99t%20include%20the%20reason%3B%20only%20admins%20can%20see%20it%20in%20the%20activity%20log."", ""vi"": ""D%E1%BB%AF%20li%E1%BB%87u%20c%E1%BB%A7a%20b%E1%BA%A1n%20v%E1%BA%ABn%20%C4%91%C6%B0%E1%BB%A3c%20gi%E1%BB%AF%20nguy%C3%AAn.%20N%E1%BA%BFu%20b%E1%BA%A1n%20ngh%C4%A9%20%C4%91%C3%A2y%20l%C3%A0%20nh%E1%BA%A7m%20l%E1%BA%ABn%2C%20li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ho%E1%BA%B7c%20ph%C3%B2ng%20Nh%C3%A2n%20s%E1%BB%B1.%0A%0AEmail%20n%C3%A0y%20kh%C3%B4ng%20ghi%20l%C3%BD%20do%20kho%C3%A1%3B%20l%C3%BD%20do%20ch%E1%BB%89%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20xem%20%C4%91%C6%B0%E1%BB%A3c%20trong%20nh%E1%BA%ADt%20k%C3%BD.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.export_ready', '{""en"": ""The%20link%20expires%20in%2024%20hours%20and%20only%20works%20while%20you%E2%80%99re%20signed%20in."", ""vi"": ""Li%C3%AAn%20k%E1%BA%BFt%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%2024%20gi%E1%BB%9D%20v%C3%A0%20ch%E1%BB%89%20m%E1%BB%9F%20%C4%91%C6%B0%E1%BB%A3c%20khi%20b%E1%BA%A1n%20%C4%91%C3%A3%20%C4%91%C4%83ng%20nh%E1%BA%ADp.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'note.maintenance', '{""en"": ""We%E2%80%99ll%20email%20again%20if%20the%20schedule%20changes."", ""vi"": ""B%E1%BA%A1n%20s%E1%BA%BD%20nh%E1%BA%ADn%20email%20kh%C3%A1c%20n%E1%BA%BFu%20l%E1%BB%8Bch%20thay%20%C4%91%E1%BB%95i.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'duration.hours', '{""en"": ""%7B%7Bn%7D%7D%20hours"", ""vi"": ""%7B%7Bn%7D%7D%20gi%E1%BB%9D""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'maintenance.scope', '{""en"": ""Admin%20and%20staff%20portals"", ""vi"": ""C%E1%BA%A3%20trang%20qu%E1%BA%A3n%20tr%E1%BB%8B%20v%C3%A0%20c%E1%BB%95ng%20nh%C3%A2n%20vi%C3%AAn""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.new_email', '{""en"": ""New%20email"", ""vi"": ""Email%20m%E1%BB%9Bi""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.changed_by', '{""en"": ""Changed%20by"", ""vi"": ""Ng%C6%B0%E1%BB%9Di%20%C4%91%E1%BB%95i""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.when', '{""en"": ""When"", ""vi"": ""L%C3%BAc""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.device', '{""en"": ""Device"", ""vi"": ""Thi%E1%BA%BFt%20b%E1%BB%8B""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.location', '{""en"": ""Approx.%20location"", ""vi"": ""V%E1%BB%8B%20tr%C3%AD%20g%E1%BA%A7n%20%C4%91%C3%BAng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.ip', '{""en"": ""IP%20address"", ""vi"": ""%C4%90%E1%BB%8Ba%20ch%E1%BB%89%20IP""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.rows', '{""en"": ""Rows"", ""vi"": ""S%E1%BB%91%20d%C3%B2ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.filters', '{""en"": ""Filters"", ""vi"": ""B%E1%BB%99%20l%E1%BB%8Dc""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.format', '{""en"": ""Format"", ""vi"": ""%C4%90%E1%BB%8Bnh%20d%E1%BA%A1ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.starts', '{""en"": ""Starts"", ""vi"": ""B%E1%BA%AFt%20%C4%91%E1%BA%A7u""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.ends', '{""en"": ""Expected%20end"", ""vi"": ""D%E1%BB%B1%20ki%E1%BA%BFn%20xong""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.system', 'fact.affects', '{""en"": ""Affects"", ""vi"": ""%E1%BA%A2nh%20h%C6%B0%E1%BB%9Fng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'ten_nguoi_nhan', '{""en"": ""Lan"", ""vi"": ""Lan""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'nguoi_moi', '{""en"": ""Nguy%E1%BB%85n%20Minh%20Anh"", ""vi"": ""Nguy%E1%BB%85n%20Minh%20Anh""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'vai_tro', '{""en"": ""Staff"", ""vi"": ""Nh%C3%A2n%20vi%C3%AAn""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'phong_ban', '{""en"": ""HR"", ""vi"": ""Nh%C3%A2n%20s%E1%BB%B1""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'han_loi_moi', '{""en"": ""Dec%2025%2C%202026"", ""vi"": ""25%2F12%2F2026""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'ten_cong_ty', '{""en"": ""%5BCompany%20name%5D"", ""vi"": ""%5BT%C3%AAn%20c%C3%B4ng%20ty%5D""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'email', '{""en"": ""bao.tran%40congty.vn"", ""vi"": ""bao.tran%40congty.vn""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'han_lien_ket', '{""en"": ""30%20minutes"", ""vi"": ""30%20ph%C3%BAt""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'email_moi', '{""en"": ""quocbao.tran%40congty.vn"", ""vi"": ""quocbao.tran%40congty.vn""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'email_cu', '{""en"": ""bao.tran%40congty.vn"", ""vi"": ""bao.tran%40congty.vn""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'nguoi_doi', '{""en"": ""Nguy%E1%BB%85n%20Minh%20Anh%20(admin)"", ""vi"": ""Nguy%E1%BB%85n%20Minh%20Anh%20(qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn)""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'thoi_diem', '{""en"": ""Dec%2018%2C%202026%20%C2%B7%208%3A14%20PM"", ""vi"": ""18%2F12%2F2026%20%C2%B7%2020%3A14""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'dia_chi_ip', '{""en"": ""113.161.4.22"", ""vi"": ""113.161.4.22""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'ten_file_xuat', '{""en"": ""Activity%20log"", ""vi"": ""Nh%E1%BA%ADt%20k%C3%BD%20ho%E1%BA%A1t%20%C4%91%E1%BB%99ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'thoi_diem_yeu_cau', '{""en"": ""8%3A12%20PM"", ""vi"": ""20%3A12""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'so_dong', '{""en"": ""48%2C210"", ""vi"": ""48.210""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'bo_loc', '{""en"": ""December%202026%20%C2%B7%20All%20users"", ""vi"": ""Th%C3%A1ng%2012%2F2026%20%C2%B7%20M%E1%BB%8Di%20ng%C6%B0%E1%BB%9Di%20d%C3%B9ng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'dinh_dang', '{""en"": ""CSV%20UTF-8"", ""vi"": ""CSV%20UTF-8""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'bat_dau', '{""en"": ""Sat%2C%20Dec%2020%2C%202026%20%C2%B7%2010%3A00%20PM"", ""vi"": ""Th%E1%BB%A9%20B%E1%BA%A3y%2020%2F12%2F2026%20%C2%B7%2022%3A00""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'du_kien_xong', '{""en"": ""11%3A30%20PM%20(UTC%2B7)"", ""vi"": ""23%3A30%20(UTC%2B7)""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'pham_vi', '{""en"": ""Admin%20and%20staff%20portals"", ""vi"": ""C%E1%BA%A3%20trang%20qu%E1%BA%A3n%20tr%E1%BB%8B%20v%C3%A0%20c%E1%BB%95ng%20nh%C3%A2n%20vi%C3%AAn""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'link', '{""en"": ""https%3A%2F%2Fportal.congty.vn%2F%E2%80%A6"", ""vi"": ""https%3A%2F%2Fportal.congty.vn%2F%E2%80%A6""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'EmailTemplate', '{""en"": ""Email%20template"", ""vi"": ""M%E1%BA%ABu%20email""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'EmailTemplateDefault', '{""en"": ""Default%20email%20template"", ""vi"": ""M%E1%BA%ABu%20email%20g%E1%BB%91c""}');


--
--

-- notification_templates
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('role_permissions_changed', '{""en"": ""Role%20permissions%20changed"", ""vi"": ""Quy%E1%BB%81n%20c%E1%BB%A7a%20vai%20tr%C3%B2%20%C4%91%C3%A3%20thay%20%C4%91%E1%BB%95i""}', '{""en"": ""%7Bactor%7D%20changed%20the%20permissions%20of%20the%20role%20%7Brole%7D."", ""vi"": ""%7Bactor%7D%20%C4%91%C3%A3%20s%E1%BB%ADa%20quy%E1%BB%81n%20c%E1%BB%A7a%20vai%20tr%C3%B2%20%7Brole%7D.""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('user_locked', '{""en"": ""Account%20locked"", ""vi"": ""T%C3%A0i%20kho%E1%BA%A3n%20b%E1%BB%8B%20kho%C3%A1""}', '{""en"": ""The%20account%20of%20%7Buser%7D%20was%20locked."", ""vi"": ""T%C3%A0i%20kho%E1%BA%A3n%20%7Buser%7D%20%C4%91%C3%A3%20b%E1%BB%8B%20kho%C3%A1.""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('invite_accepted', '{""en"": ""An%20invited%20person%20joined"", ""vi"": ""Ng%C6%B0%E1%BB%9Di%20%C4%91%C6%B0%E1%BB%A3c%20m%E1%BB%9Di%20%C4%91%C3%A3%20tham%20gia""}', '{""en"": ""%7Buser%7D%20accepted%20the%20invitation%20and%20signed%20in%20for%20the%20first%20time."", ""vi"": ""%7Buser%7D%20%C4%91%C3%A3%20nh%E1%BA%ADn%20l%E1%BB%9Di%20m%E1%BB%9Di%20v%C3%A0%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20l%E1%BA%A7n%20%C4%91%E1%BA%A7u.""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('settings_changed', '{""en"": ""General%20settings%20changed"", ""vi"": ""C%C3%A0i%20%C4%91%E1%BA%B7t%20chung%20%C4%91%C3%A3%20thay%20%C4%91%E1%BB%95i""}', '{""en"": ""%7Bactor%7D%20changed%20the%20general%20settings%20(%7Bgroup%7D)."", ""vi"": ""%7Bactor%7D%20%C4%91%C3%A3%20thay%20%C4%91%E1%BB%95i%20c%C3%A0i%20%C4%91%E1%BA%B7t%20chung%20(%7Bgroup%7D).""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('maintenance', '{""en"": ""System%20maintenance"", ""vi"": ""B%E1%BA%A3o%20tr%C3%AC%20h%E1%BB%87%20th%E1%BB%91ng""}', '{""en"": ""The%20system%20will%20be%20under%20maintenance%20from%20%7BstartsAt%7D%20to%20%7BendsAt%7D%20(UTC).%20%7Bmessage%7D"", ""vi"": ""H%E1%BB%87%20th%E1%BB%91ng%20s%E1%BA%BD%20b%E1%BA%A3o%20tr%C3%AC%20t%E1%BB%AB%20%7BstartsAt%7D%20%C4%91%E1%BA%BFn%20%7BendsAt%7D%20(UTC).%20%7Bmessage%7D""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('new_device_login', '{""en"": ""Sign-in%20from%20a%20new%20device"", ""vi"": ""%C4%90%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%AB%20thi%E1%BA%BFt%20b%E1%BB%8B%20m%E1%BB%9Bi""}', '{""en"": ""Your%20account%20just%20signed%20in%20from%20%7Bdevice%7D."", ""vi"": ""T%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n%20v%E1%BB%ABa%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%AB%20%7Bdevice%7D.""}');


--
--

-- email_template_defaults
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('invitation', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Invitation%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYou%E2%80%99re%20invited%20to%20the%20internal%20portal%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%3Cstrong%3E%7B%7Bnguoi_moi%7D%7D%3C%2Fstrong%3E%20invited%20you%20to%20the%20%7B%7Bten_cong_ty%7D%7D%20internal%20portal%20as%20%3Cstrong%3E%7B%7Bvai_tro%7D%7D%3C%2Fstrong%3E%20in%20%3Cstrong%3E%7B%7Bphong_ban%7D%7D%3C%2Fstrong%3E.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_nhan_loi_moi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EAccept%20invitation%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_nhan_loi_moi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20invitation%20expires%20in%207%20days%20(%7B%7Bhan_loi_moi%7D%7D).%20If%20you%20weren%E2%80%99t%20expecting%20it%2C%20you%20can%20ignore%20it.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20L%E1%BB%9Di%20m%E1%BB%9Di%20tham%20gia%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EB%E1%BA%A1n%20%C4%91%C6%B0%E1%BB%A3c%20m%E1%BB%9Di%20v%C3%A0o%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%3Cstrong%3E%7B%7Bnguoi_moi%7D%7D%3C%2Fstrong%3E%20%C4%91%C3%A3%20m%E1%BB%9Di%20b%E1%BA%A1n%20d%C3%B9ng%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20c%E1%BB%A7a%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Bten_cong_ty%7D%7D%20v%E1%BB%9Bi%20vai%20tr%C3%B2%20%3Cstrong%3E%7B%7Bvai_tro%7D%7D%3C%2Fstrong%3E%2C%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20ph%C3%B2ng%20%3Cstrong%3E%7B%7Bphong_ban%7D%7D%3C%2Fstrong%3E.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_nhan_loi_moi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3B%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20background%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3ENh%E1%BA%ADn%20l%E1%BB%9Di%20m%E1%BB%9Di%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blink_nhan_loi_moi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EL%E1%BB%9Di%20m%E1%BB%9Di%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%207%20ng%C3%A0y%20(%7B%7Bhan_loi_moi%7D%7D).%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20N%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20bi%E1%BA%BFt%20l%E1%BB%9Di%20m%E1%BB%9Di%20n%C3%A0y%2C%20c%E1%BB%A9%20b%E1%BB%8F%20qua%20email.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""%7B%7Bnguoi_moi%7D%7D%20invited%20you%20to%20the%20%7B%7Bten_cong_ty%7D%7D%20portal"", ""vi"": ""%7B%7Bnguoi_moi%7D%7D%20m%E1%BB%9Di%20b%E1%BA%A1n%20v%C3%A0o%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20%7B%7Bten_cong_ty%7D%7D""}, ""preheader"": {""en"": ""Accept%20within%207%20days%20to%20set%20your%20password."", ""vi"": ""Nh%E1%BA%ADn%20l%E1%BB%9Di%20m%E1%BB%9Di%20trong%207%20ng%C3%A0y%20%C4%91%E1%BB%83%20t%E1%BA%A1o%20m%E1%BA%ADt%20kh%E1%BA%A9u.""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('password_reset', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Password%20reset%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EReset%20your%20password%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EWe%20received%20a%20request%20to%20reset%20the%20password%20for%20%7B%7Bemail%7D%7D.%20Use%20the%20button%20below%20to%20choose%20a%20new%20one.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dat_lai_mat_khau%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EChoose%20a%20new%20password%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_dat_lai_mat_khau%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20link%20can%20be%20used%20once%20and%20expires%20in%20%7B%7Bhan_lien_ket%7D%7D.%20Didn%E2%80%99t%20ask%20for%20this%3F%20Ignore%20this%20email%20%E2%80%94%20your%20current%20password%20still%20works.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3E%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EC%C3%B3%20y%C3%AAu%20c%E1%BA%A7u%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%20cho%20t%C3%A0i%20kho%E1%BA%A3n%20%7B%7Bemail%7D%7D.%20B%E1%BA%A5m%20n%C3%BAt%20d%C6%B0%E1%BB%9Bi%20%C4%91%E1%BB%83%20%C4%91%E1%BA%B7t%20m%E1%BA%ADt%20kh%E1%BA%A9u%20m%E1%BB%9Bi.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dat_lai_mat_khau%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3E%C4%90%E1%BA%B7t%20m%E1%BA%ADt%20kh%E1%BA%A9u%20m%E1%BB%9Bi%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_dat_lai_mat_khau%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ELi%C3%AAn%20k%E1%BA%BFt%20d%C3%B9ng%20m%E1%BB%99t%20l%E1%BA%A7n%2C%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%20%7B%7Bhan_lien_ket%7D%7D.%20Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%20y%C3%AAu%20c%E1%BA%A7u%3F%20B%E1%BB%8F%20qua%20email%20n%C3%A0y%2C%20m%E1%BA%ADt%20kh%E1%BA%A9u%20c%C5%A9%20v%E1%BA%ABn%20d%C3%B9ng%20%C4%91%C6%B0%E1%BB%A3c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Reset%20your%20portal%20password"", ""vi"": ""%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99""}, ""preheader"": {""en"": ""This%20link%20can%20only%20be%20used%20once."", ""vi"": ""Li%C3%AAn%20k%E1%BA%BFt%20ch%E1%BB%89%20d%C3%B9ng%20%C4%91%C6%B0%E1%BB%A3c%20m%E1%BB%99t%20l%E1%BA%A7n.""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('email_change', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Confirm%20new%20email%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EConfirm%20your%20new%20email%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EAn%20admin%20changed%20your%20sign-in%20email%20to%20%7B%7Bemail_moi%7D%7D.%20Confirm%20it%20to%20use%20this%20address%20from%20your%20next%20sign-in.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_xac_nhan_email%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EConfirm%20email%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_xac_nhan_email%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20link%20expires%20in%20%7B%7Bhan_lien_ket%7D%7D.%20Until%20then%2C%20keep%20signing%20in%20with%20%7B%7Bemail_cu%7D%7D.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20X%C3%A1c%20nh%E1%BA%ADn%20email%20m%E1%BB%9Bi%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EX%C3%A1c%20nh%E1%BA%ADn%20email%20m%E1%BB%9Bi%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EQu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20v%E1%BB%ABa%20%C4%91%E1%BB%95i%20email%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20c%E1%BB%A7a%20b%E1%BA%A1n%20sang%20%7B%7Bemail_moi%7D%7D.%20X%C3%A1c%20nh%E1%BA%ADn%20%C4%91%E1%BB%83%20d%C3%B9ng%20email%20n%C3%A0y%20t%E1%BB%AB%20l%E1%BA%A7n%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20sau.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_xac_nhan_email%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EX%C3%A1c%20nh%E1%BA%ADn%20email%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_xac_nhan_email%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ELi%C3%AAn%20k%E1%BA%BFt%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%20%7B%7Bhan_lien_ket%7D%7D.%20T%E1%BB%9Bi%20khi%20x%C3%A1c%20nh%E1%BA%ADn%2C%20b%E1%BA%A1n%20v%E1%BA%ABn%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20b%E1%BA%B1ng%20%7B%7Bemail_cu%7D%7D.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Confirm%20your%20new%20sign-in%20email"", ""vi"": ""X%C3%A1c%20nh%E1%BA%ADn%20email%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20m%E1%BB%9Bi""}, ""preheader"": {""en"": ""Confirm%20within%2024%20hours%20to%20start%20using%20this%20address."", ""vi"": ""X%C3%A1c%20nh%E1%BA%ADn%20trong%2024%20gi%E1%BB%9D%20%C4%91%E1%BB%83%20b%E1%BA%AFt%20%C4%91%E1%BA%A7u%20d%C3%B9ng%20email%20n%C3%A0y.""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('email_change_notice', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Email%20change%20notice%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20sign-in%20email%20is%20changing%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20sign-in%20email%20for%20your%20account%20is%20being%20changed.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ENew%20email%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bemail_moi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EChanged%20by%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bnguoi_doi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EWhen%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThe%20change%20only%20takes%20effect%20once%20the%20new%20address%20is%20confirmed.%20If%20you%20don%E2%80%99t%20recognise%20this%2C%20contact%20an%20admin.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20B%C3%A1o%20%C4%91%E1%BB%95i%20email%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EEmail%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20s%E1%BA%AFp%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BB%95i%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ET%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91ang%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BB%95i%20email%20%C4%91%C4%83ng%20nh%E1%BA%ADp.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EEmail%20m%E1%BB%9Bi%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bemail_moi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ENg%C6%B0%E1%BB%9Di%20%C4%91%E1%BB%95i%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bnguoi_doi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EL%C3%BAc%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3E%C4%90%E1%BB%95i%20email%20ch%E1%BB%89%20c%C3%B3%20hi%E1%BB%87u%20l%E1%BB%B1c%20khi%20email%20m%E1%BB%9Bi%20%C4%91%C6%B0%E1%BB%A3c%20x%C3%A1c%20nh%E1%BA%ADn.%20N%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20bi%E1%BA%BFt%20vi%E1%BB%87c%20n%C3%A0y%2C%20li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20sign-in%20email%20is%20about%20to%20change"", ""vi"": ""Email%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20c%E1%BB%A7a%20b%E1%BA%A1n%20s%E1%BA%AFp%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BB%95i""}, ""preheader"": {""en"": ""Didn%E2%80%99t%20expect%20this%3F%20Tell%20an%20admin%20now."", ""vi"": ""Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%20y%C3%AAu%20c%E1%BA%A7u%3F%20B%C3%A1o%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ngay.""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('two_factor_reset', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Two-step%20reset%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3ETwo-step%20verification%20was%20reset%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%7B%7Bnguoi_dat_lai%7D%7D%20reset%20two-step%20verification%20on%20your%20account%2C%20usually%20because%20of%20a%20new%20or%20lost%20phone.%20Your%20old%20recovery%20codes%20no%20longer%20work.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EAt%20your%20next%20sign-in%20you%E2%80%99ll%20be%20guided%20to%20scan%20a%20new%20QR%20code.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dang_nhap%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3ESign%20in%20and%20set%20up%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_dang_nhap%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EIf%20you%20didn%E2%80%99t%20ask%20for%20this%2C%20tell%20an%20admin%20right%20away%20and%20change%20your%20password.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EX%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20%C4%91%C3%A3%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%7B%7Bnguoi_dat_lai%7D%7D%20%C4%91%C3%A3%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20cho%20t%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n%2C%20th%C6%B0%E1%BB%9Dng%20l%C3%A0%20v%C3%AC%20b%E1%BA%A1n%20%C4%91%E1%BB%95i%20ho%E1%BA%B7c%20m%E1%BA%A5t%20%C4%91i%E1%BB%87n%20tho%E1%BA%A1i.%20M%C3%A3%20kh%C3%B4i%20ph%E1%BB%A5c%20c%C5%A9%20kh%C3%B4ng%20c%C3%B2n%20d%C3%B9ng%20%C4%91%C6%B0%E1%BB%A3c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EL%E1%BA%A7n%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%9Bi%2C%20h%E1%BB%87%20th%E1%BB%91ng%20s%E1%BA%BD%20h%C6%B0%E1%BB%9Bng%20d%E1%BA%ABn%20b%E1%BA%A1n%20qu%C3%A9t%20m%C3%A3%20QR%20m%E1%BB%9Bi.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dang_nhap%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3E%C4%90%C4%83ng%20nh%E1%BA%ADp%20v%C3%A0%20c%C3%A0i%20l%E1%BA%A1i%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_dang_nhap%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20nh%E1%BB%9D%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%2C%20b%C3%A1o%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ngay%20v%C3%A0%20%C4%91%E1%BB%95i%20m%E1%BA%ADt%20kh%E1%BA%A9u.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20two-step%20verification%20was%20reset"", ""vi"": ""X%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91%C3%A3%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i""}, ""preheader"": {""en"": ""You%E2%80%99ll%20set%20it%20up%20again%20at%20your%20next%20sign-in."", ""vi"": ""L%E1%BA%A7n%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20sau%20b%E1%BA%A1n%20s%E1%BA%BD%20c%C3%A0i%20l%E1%BA%A1i%202FA.""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('new_device', '{""html"": {""en"": ""%3C%21--%20Template%3A%20New%20device%20sign-in%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3ENew%20sign-in%20from%20a%20new%20device%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EYour%20account%20was%20just%20used%20to%20sign%20in%20on%20a%20device%20we%20haven%E2%80%99t%20seen%20before.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EDevice%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthiet_bi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EApprox.%20location%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bvi_tri%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EWhen%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EIP%20address%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdia_chi_ip%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_thiet_bi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EReview%20signed-in%20devices%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_thiet_bi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EIf%20this%20was%20you%2C%20there%E2%80%99s%20nothing%20to%20do.%20If%20not%2C%20use%20the%20button%20to%20sign%20that%20device%20out%2C%20then%20change%20your%20password.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20%C4%90%C4%83ng%20nh%E1%BA%ADp%20thi%E1%BA%BFt%20b%E1%BB%8B%20m%E1%BB%9Bi%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EC%C3%B3%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%AB%20thi%E1%BA%BFt%20b%E1%BB%8B%20m%E1%BB%9Bi%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ET%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n%20v%E1%BB%ABa%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%AB%20m%E1%BB%99t%20thi%E1%BA%BFt%20b%E1%BB%8B%20ch%C6%B0a%20t%E1%BB%ABng%20d%C3%B9ng.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EThi%E1%BA%BFt%20b%E1%BB%8B%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthiet_bi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EV%E1%BB%8B%20tr%C3%AD%20g%E1%BA%A7n%20%C4%91%C3%BAng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bvi_tri%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EL%C3%BAc%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3E%C4%90%E1%BB%8Ba%20ch%E1%BB%89%20IP%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdia_chi_ip%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_thiet_bi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EXem%20thi%E1%BA%BFt%20b%E1%BB%8B%20%C4%91ang%20%C4%91%C4%83ng%20nh%E1%BA%ADp%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_thiet_bi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EL%C3%A0%20b%E1%BA%A1n%20th%C3%AC%20kh%C3%B4ng%20c%E1%BA%A7n%20l%C3%A0m%20g%C3%AC.%20Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%3F%20B%E1%BA%A5m%20n%C3%BAt%20tr%C3%AAn%20%C4%91%E1%BB%83%20%C4%91%C4%83ng%20xu%E1%BA%A5t%20thi%E1%BA%BFt%20b%E1%BB%8B%20%C4%91%C3%B3%2C%20r%E1%BB%93i%20%C4%91%E1%BB%95i%20m%E1%BA%ADt%20kh%E1%BA%A9u.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""New%20sign-in%20to%20your%20account"", ""vi"": ""%C4%90%C4%83ng%20nh%E1%BA%ADp%20m%E1%BB%9Bi%20v%C3%A0o%20t%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n""}, ""preheader"": {""en"": ""%7B%7Bthiet_bi%7D%7D%20%C2%B7%20%7B%7Bvi_tri%7D%7D%20%C2%B7%20%7B%7Bthoi_diem%7D%7D"", ""vi"": ""%7B%7Bthiet_bi%7D%7D%20%C2%B7%20%7B%7Bvi_tri%7D%7D%20%C2%B7%20%7B%7Bthoi_diem%7D%7D""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('account_locked', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Account%20locked%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20account%20has%20been%20locked%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20account%20%7B%7Bemail%7D%7D%20was%20locked%20on%20%7B%7Bthoi_diem%7D%7D%2C%20and%20you%E2%80%99ve%20been%20signed%20out%20everywhere.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EYour%20data%20is%20kept.%20If%20you%20think%20this%20is%20a%20mistake%2C%20contact%20an%20admin%20or%20HR.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20email%20doesn%E2%80%99t%20include%20the%20reason%3B%20only%20admins%20can%20see%20it%20in%20the%20activity%20log.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20T%C3%A0i%20kho%E1%BA%A3n%20b%E1%BB%8B%20kho%C3%A1%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3ET%C3%A0i%20kho%E1%BA%A3n%20%C4%91%C3%A3%20b%E1%BB%8B%20kho%C3%A1%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ET%C3%A0i%20kho%E1%BA%A3n%20%7B%7Bemail%7D%7D%20%C4%91%C3%A3%20b%E1%BB%8B%20kho%C3%A1%20t%E1%BB%AB%20%7B%7Bthoi_diem%7D%7D.%20B%E1%BA%A1n%20%C4%91%C3%A3%20b%E1%BB%8B%20%C4%91%C4%83ng%20xu%E1%BA%A5t%20kh%E1%BB%8Fi%20m%E1%BB%8Di%20thi%E1%BA%BFt%20b%E1%BB%8B.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ED%E1%BB%AF%20li%E1%BB%87u%20c%E1%BB%A7a%20b%E1%BA%A1n%20v%E1%BA%ABn%20%C4%91%C6%B0%E1%BB%A3c%20gi%E1%BB%AF%20nguy%C3%AAn.%20N%E1%BA%BFu%20b%E1%BA%A1n%20ngh%C4%A9%20%C4%91%C3%A2y%20l%C3%A0%20nh%E1%BA%A7m%20l%E1%BA%ABn%2C%20li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ho%E1%BA%B7c%20ph%C3%B2ng%20Nh%C3%A2n%20s%E1%BB%B1.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EEmail%20n%C3%A0y%20kh%C3%B4ng%20ghi%20l%C3%BD%20do%20kho%C3%A1%3B%20l%C3%BD%20do%20ch%E1%BB%89%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20xem%20%C4%91%C6%B0%E1%BB%A3c%20trong%20nh%E1%BA%ADt%20k%C3%BD.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20portal%20account%20has%20been%20locked"", ""vi"": ""T%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91%C3%A3%20b%E1%BB%8B%20kho%C3%A1""}, ""preheader"": {""en"": ""Contact%20an%20admin%20if%20you%20need%20it%20reopened."", ""vi"": ""Li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20n%E1%BA%BFu%20c%E1%BA%A7n%20m%E1%BB%9F%20l%E1%BA%A1i.""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('export_ready', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Export%20ready%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20file%20is%20ready%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20%7B%7Bten_file_xuat%7D%7D%20export%20you%20requested%20at%20%7B%7Bthoi_diem_yeu_cau%7D%7D%20is%20ready.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ERows%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bso_dong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EFilters%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbo_loc%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EFormat%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdinh_dang%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_tai_file%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EDownload%20file%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_tai_file%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThe%20link%20expires%20in%2024%20hours%20and%20only%20works%20while%20you%E2%80%99re%20signed%20in.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20File%20xu%E1%BA%A5t%20s%E1%BA%B5n%20s%C3%A0ng%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EFile%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91%C3%A3%20s%E1%BA%B5n%20s%C3%A0ng%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EFile%20xu%E1%BA%A5t%20%7B%7Bten_file_xuat%7D%7D%20b%E1%BA%A1n%20y%C3%AAu%20c%E1%BA%A7u%20l%C3%BAc%20%7B%7Bthoi_diem_yeu_cau%7D%7D%20%C4%91%C3%A3%20t%E1%BA%A1o%20xong.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ES%E1%BB%91%20d%C3%B2ng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bso_dong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EB%E1%BB%99%20l%E1%BB%8Dc%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbo_loc%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3E%C4%90%E1%BB%8Bnh%20d%E1%BA%A1ng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdinh_dang%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_tai_file%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3ET%E1%BA%A3i%20file%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_tai_file%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ELi%C3%AAn%20k%E1%BA%BFt%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%2024%20gi%E1%BB%9D%20v%C3%A0%20ch%E1%BB%89%20m%E1%BB%9F%20%C4%91%C6%B0%E1%BB%A3c%20khi%20b%E1%BA%A1n%20%C4%91%C3%A3%20%C4%91%C4%83ng%20nh%E1%BA%ADp.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20%7B%7Bten_file_xuat%7D%7D%20export%20is%20ready"", ""vi"": ""File%20xu%E1%BA%A5t%20%7B%7Bten_file_xuat%7D%7D%20%C4%91%C3%A3%20s%E1%BA%B5n%20s%C3%A0ng""}, ""preheader"": {""en"": ""%7B%7Bso_dong%7D%7D%20rows%20%C2%B7%20download%20within%2024%20hours."", ""vi"": ""%7B%7Bso_dong%7D%7D%20d%C3%B2ng%20%C2%B7%20t%E1%BA%A3i%20trong%2024%20gi%E1%BB%9D.""}}');
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('maintenance', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Maintenance%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EScheduled%20maintenance%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20internal%20portal%20will%20be%20offline%20for%20maintenance.%20You%20won%E2%80%99t%20be%20able%20to%20sign%20in%20or%20make%20changes%20during%20this%20time%2C%20so%20save%20any%20work%20first.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EStarts%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbat_dau%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EExpected%20end%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdu_kien_xong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EAffects%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bpham_vi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EWe%E2%80%99ll%20email%20again%20if%20the%20schedule%20changes.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20L%E1%BB%8Bch%20b%E1%BA%A3o%20tr%C3%AC%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EL%E1%BB%8Bch%20b%E1%BA%A3o%20tr%C3%AC%20h%E1%BB%87%20th%E1%BB%91ng%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EC%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20s%E1%BA%BD%20t%E1%BA%A1m%20ng%C6%B0ng%20%C4%91%E1%BB%83%20b%E1%BA%A3o%20tr%C3%AC.%20Trong%20th%E1%BB%9Di%20gian%20n%C3%A0y%20b%E1%BA%A1n%20kh%C3%B4ng%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20hay%20thao%20t%C3%A1c%20%C4%91%C6%B0%E1%BB%A3c%3B%20c%C3%B4ng%20vi%E1%BB%87c%20%C4%91ang%20d%E1%BB%9F%20n%C3%AAn%20l%C6%B0u%20tr%C6%B0%E1%BB%9Bc.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EB%E1%BA%AFt%20%C4%91%E1%BA%A7u%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbat_dau%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ED%E1%BB%B1%20ki%E1%BA%BFn%20xong%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdu_kien_xong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3E%E1%BA%A2nh%20h%C6%B0%E1%BB%9Fng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bpham_vi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EB%E1%BA%A1n%20s%E1%BA%BD%20nh%E1%BA%ADn%20email%20kh%C3%A1c%20n%E1%BA%BFu%20l%E1%BB%8Bch%20thay%20%C4%91%E1%BB%95i.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Portal%20maintenance%20on%20%7B%7Bbat_dau%7D%7D"", ""vi"": ""B%E1%BA%A3o%20tr%C3%AC%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20l%C3%BAc%20%7B%7Bbat_dau%7D%7D""}, ""preheader"": {""en"": ""You%20won%E2%80%99t%20be%20able%20to%20sign%20in%20during%20this%20window."", ""vi"": ""Trong%20th%E1%BB%9Di%20gian%20n%C3%A0y%20kh%C3%B4ng%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20%C4%91%C6%B0%E1%BB%A3c.""}}');


--
--

-- email_templates
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('invitation', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Invitation%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYou%E2%80%99re%20invited%20to%20the%20internal%20portal%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%3Cstrong%3E%7B%7Bnguoi_moi%7D%7D%3C%2Fstrong%3E%20invited%20you%20to%20the%20%7B%7Bten_cong_ty%7D%7D%20internal%20portal%20as%20%3Cstrong%3E%7B%7Bvai_tro%7D%7D%3C%2Fstrong%3E%20in%20%3Cstrong%3E%7B%7Bphong_ban%7D%7D%3C%2Fstrong%3E.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_nhan_loi_moi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EAccept%20invitation%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_nhan_loi_moi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20invitation%20expires%20in%207%20days%20(%7B%7Bhan_loi_moi%7D%7D).%20If%20you%20weren%E2%80%99t%20expecting%20it%2C%20you%20can%20ignore%20it.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20L%E1%BB%9Di%20m%E1%BB%9Di%20tham%20gia%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EB%E1%BA%A1n%20%C4%91%C6%B0%E1%BB%A3c%20m%E1%BB%9Di%20v%C3%A0o%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%3Cstrong%3E%7B%7Bnguoi_moi%7D%7D%3C%2Fstrong%3E%20%C4%91%C3%A3%20m%E1%BB%9Di%20b%E1%BA%A1n%20d%C3%B9ng%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20c%E1%BB%A7a%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Bten_cong_ty%7D%7D%20v%E1%BB%9Bi%20vai%20tr%C3%B2%20%3Cstrong%3E%7B%7Bvai_tro%7D%7D%3C%2Fstrong%3E%2C%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20ph%C3%B2ng%20%3Cstrong%3E%7B%7Bphong_ban%7D%7D%3C%2Fstrong%3E.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_nhan_loi_moi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3B%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20background%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3ENh%E1%BA%ADn%20l%E1%BB%9Di%20m%E1%BB%9Di%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blink_nhan_loi_moi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EL%E1%BB%9Di%20m%E1%BB%9Di%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%207%20ng%C3%A0y%20(%7B%7Bhan_loi_moi%7D%7D).%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20N%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20bi%E1%BA%BFt%20l%E1%BB%9Di%20m%E1%BB%9Di%20n%C3%A0y%2C%20c%E1%BB%A9%20b%E1%BB%8F%20qua%20email.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""%7B%7Bnguoi_moi%7D%7D%20invited%20you%20to%20the%20%7B%7Bten_cong_ty%7D%7D%20portal"", ""vi"": ""%7B%7Bnguoi_moi%7D%7D%20m%E1%BB%9Di%20b%E1%BA%A1n%20v%C3%A0o%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20%7B%7Bten_cong_ty%7D%7D""}, ""preheader"": {""en"": ""Accept%20within%207%20days%20to%20set%20your%20password."", ""vi"": ""Nh%E1%BA%ADn%20l%E1%BB%9Di%20m%E1%BB%9Di%20trong%207%20ng%C3%A0y%20%C4%91%E1%BB%83%20t%E1%BA%A1o%20m%E1%BA%ADt%20kh%E1%BA%A9u.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('password_reset', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Password%20reset%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EReset%20your%20password%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EWe%20received%20a%20request%20to%20reset%20the%20password%20for%20%7B%7Bemail%7D%7D.%20Use%20the%20button%20below%20to%20choose%20a%20new%20one.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dat_lai_mat_khau%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EChoose%20a%20new%20password%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_dat_lai_mat_khau%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20link%20can%20be%20used%20once%20and%20expires%20in%20%7B%7Bhan_lien_ket%7D%7D.%20Didn%E2%80%99t%20ask%20for%20this%3F%20Ignore%20this%20email%20%E2%80%94%20your%20current%20password%20still%20works.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3E%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EC%C3%B3%20y%C3%AAu%20c%E1%BA%A7u%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%20cho%20t%C3%A0i%20kho%E1%BA%A3n%20%7B%7Bemail%7D%7D.%20B%E1%BA%A5m%20n%C3%BAt%20d%C6%B0%E1%BB%9Bi%20%C4%91%E1%BB%83%20%C4%91%E1%BA%B7t%20m%E1%BA%ADt%20kh%E1%BA%A9u%20m%E1%BB%9Bi.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dat_lai_mat_khau%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3E%C4%90%E1%BA%B7t%20m%E1%BA%ADt%20kh%E1%BA%A9u%20m%E1%BB%9Bi%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_dat_lai_mat_khau%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ELi%C3%AAn%20k%E1%BA%BFt%20d%C3%B9ng%20m%E1%BB%99t%20l%E1%BA%A7n%2C%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%20%7B%7Bhan_lien_ket%7D%7D.%20Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%20y%C3%AAu%20c%E1%BA%A7u%3F%20B%E1%BB%8F%20qua%20email%20n%C3%A0y%2C%20m%E1%BA%ADt%20kh%E1%BA%A9u%20c%C5%A9%20v%E1%BA%ABn%20d%C3%B9ng%20%C4%91%C6%B0%E1%BB%A3c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Reset%20your%20portal%20password"", ""vi"": ""%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20m%E1%BA%ADt%20kh%E1%BA%A9u%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99""}, ""preheader"": {""en"": ""This%20link%20can%20only%20be%20used%20once."", ""vi"": ""Li%C3%AAn%20k%E1%BA%BFt%20ch%E1%BB%89%20d%C3%B9ng%20%C4%91%C6%B0%E1%BB%A3c%20m%E1%BB%99t%20l%E1%BA%A7n.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('email_change', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Confirm%20new%20email%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EConfirm%20your%20new%20email%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EAn%20admin%20changed%20your%20sign-in%20email%20to%20%7B%7Bemail_moi%7D%7D.%20Confirm%20it%20to%20use%20this%20address%20from%20your%20next%20sign-in.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_xac_nhan_email%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EConfirm%20email%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_xac_nhan_email%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20link%20expires%20in%20%7B%7Bhan_lien_ket%7D%7D.%20Until%20then%2C%20keep%20signing%20in%20with%20%7B%7Bemail_cu%7D%7D.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20X%C3%A1c%20nh%E1%BA%ADn%20email%20m%E1%BB%9Bi%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EX%C3%A1c%20nh%E1%BA%ADn%20email%20m%E1%BB%9Bi%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EQu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20v%E1%BB%ABa%20%C4%91%E1%BB%95i%20email%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20c%E1%BB%A7a%20b%E1%BA%A1n%20sang%20%7B%7Bemail_moi%7D%7D.%20X%C3%A1c%20nh%E1%BA%ADn%20%C4%91%E1%BB%83%20d%C3%B9ng%20email%20n%C3%A0y%20t%E1%BB%AB%20l%E1%BA%A7n%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20sau.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_xac_nhan_email%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EX%C3%A1c%20nh%E1%BA%ADn%20email%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_xac_nhan_email%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ELi%C3%AAn%20k%E1%BA%BFt%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%20%7B%7Bhan_lien_ket%7D%7D.%20T%E1%BB%9Bi%20khi%20x%C3%A1c%20nh%E1%BA%ADn%2C%20b%E1%BA%A1n%20v%E1%BA%ABn%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20b%E1%BA%B1ng%20%7B%7Bemail_cu%7D%7D.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Confirm%20your%20new%20sign-in%20email"", ""vi"": ""X%C3%A1c%20nh%E1%BA%ADn%20email%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20m%E1%BB%9Bi""}, ""preheader"": {""en"": ""Confirm%20within%2024%20hours%20to%20start%20using%20this%20address."", ""vi"": ""X%C3%A1c%20nh%E1%BA%ADn%20trong%2024%20gi%E1%BB%9D%20%C4%91%E1%BB%83%20b%E1%BA%AFt%20%C4%91%E1%BA%A7u%20d%C3%B9ng%20email%20n%C3%A0y.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('email_change_notice', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Email%20change%20notice%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20sign-in%20email%20is%20changing%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20sign-in%20email%20for%20your%20account%20is%20being%20changed.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ENew%20email%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bemail_moi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EChanged%20by%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bnguoi_doi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EWhen%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThe%20change%20only%20takes%20effect%20once%20the%20new%20address%20is%20confirmed.%20If%20you%20don%E2%80%99t%20recognise%20this%2C%20contact%20an%20admin.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20B%C3%A1o%20%C4%91%E1%BB%95i%20email%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EEmail%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20s%E1%BA%AFp%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BB%95i%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ET%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91ang%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BB%95i%20email%20%C4%91%C4%83ng%20nh%E1%BA%ADp.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EEmail%20m%E1%BB%9Bi%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bemail_moi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ENg%C6%B0%E1%BB%9Di%20%C4%91%E1%BB%95i%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bnguoi_doi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EL%C3%BAc%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3E%C4%90%E1%BB%95i%20email%20ch%E1%BB%89%20c%C3%B3%20hi%E1%BB%87u%20l%E1%BB%B1c%20khi%20email%20m%E1%BB%9Bi%20%C4%91%C6%B0%E1%BB%A3c%20x%C3%A1c%20nh%E1%BA%ADn.%20N%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20bi%E1%BA%BFt%20vi%E1%BB%87c%20n%C3%A0y%2C%20li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20sign-in%20email%20is%20about%20to%20change"", ""vi"": ""Email%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20c%E1%BB%A7a%20b%E1%BA%A1n%20s%E1%BA%AFp%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BB%95i""}, ""preheader"": {""en"": ""Didn%E2%80%99t%20expect%20this%3F%20Tell%20an%20admin%20now."", ""vi"": ""Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%20y%C3%AAu%20c%E1%BA%A7u%3F%20B%C3%A1o%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ngay.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('two_factor_reset', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Two-step%20reset%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3ETwo-step%20verification%20was%20reset%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%7B%7Bnguoi_dat_lai%7D%7D%20reset%20two-step%20verification%20on%20your%20account%2C%20usually%20because%20of%20a%20new%20or%20lost%20phone.%20Your%20old%20recovery%20codes%20no%20longer%20work.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EAt%20your%20next%20sign-in%20you%E2%80%99ll%20be%20guided%20to%20scan%20a%20new%20QR%20code.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dang_nhap%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3ESign%20in%20and%20set%20up%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_dang_nhap%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EIf%20you%20didn%E2%80%99t%20ask%20for%20this%2C%20tell%20an%20admin%20right%20away%20and%20change%20your%20password.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20%C4%90%E1%BA%B7t%20l%E1%BA%A1i%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EX%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20%C4%91%C3%A3%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3E%7B%7Bnguoi_dat_lai%7D%7D%20%C4%91%C3%A3%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%20x%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20cho%20t%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n%2C%20th%C6%B0%E1%BB%9Dng%20l%C3%A0%20v%C3%AC%20b%E1%BA%A1n%20%C4%91%E1%BB%95i%20ho%E1%BA%B7c%20m%E1%BA%A5t%20%C4%91i%E1%BB%87n%20tho%E1%BA%A1i.%20M%C3%A3%20kh%C3%B4i%20ph%E1%BB%A5c%20c%C5%A9%20kh%C3%B4ng%20c%C3%B2n%20d%C3%B9ng%20%C4%91%C6%B0%E1%BB%A3c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EL%E1%BA%A7n%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%9Bi%2C%20h%E1%BB%87%20th%E1%BB%91ng%20s%E1%BA%BD%20h%C6%B0%E1%BB%9Bng%20d%E1%BA%ABn%20b%E1%BA%A1n%20qu%C3%A9t%20m%C3%A3%20QR%20m%E1%BB%9Bi.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_dang_nhap%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3E%C4%90%C4%83ng%20nh%E1%BA%ADp%20v%C3%A0%20c%C3%A0i%20l%E1%BA%A1i%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_dang_nhap%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20b%E1%BA%A1n%20kh%C3%B4ng%20nh%E1%BB%9D%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i%2C%20b%C3%A1o%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ngay%20v%C3%A0%20%C4%91%E1%BB%95i%20m%E1%BA%ADt%20kh%E1%BA%A9u.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20two-step%20verification%20was%20reset"", ""vi"": ""X%C3%A1c%20th%E1%BB%B1c%202%20l%E1%BB%9Bp%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91%C3%A3%20%C4%91%C6%B0%E1%BB%A3c%20%C4%91%E1%BA%B7t%20l%E1%BA%A1i""}, ""preheader"": {""en"": ""You%E2%80%99ll%20set%20it%20up%20again%20at%20your%20next%20sign-in."", ""vi"": ""L%E1%BA%A7n%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20sau%20b%E1%BA%A1n%20s%E1%BA%BD%20c%C3%A0i%20l%E1%BA%A1i%202FA.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('new_device', '{""html"": {""en"": ""%3C%21--%20Template%3A%20New%20device%20sign-in%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3ENew%20sign-in%20from%20a%20new%20device%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EYour%20account%20was%20just%20used%20to%20sign%20in%20on%20a%20device%20we%20haven%E2%80%99t%20seen%20before.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EDevice%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthiet_bi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EApprox.%20location%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bvi_tri%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EWhen%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EIP%20address%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdia_chi_ip%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_thiet_bi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EReview%20signed-in%20devices%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_thiet_bi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EIf%20this%20was%20you%2C%20there%E2%80%99s%20nothing%20to%20do.%20If%20not%2C%20use%20the%20button%20to%20sign%20that%20device%20out%2C%20then%20change%20your%20password.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20%C4%90%C4%83ng%20nh%E1%BA%ADp%20thi%E1%BA%BFt%20b%E1%BB%8B%20m%E1%BB%9Bi%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EC%C3%B3%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%AB%20thi%E1%BA%BFt%20b%E1%BB%8B%20m%E1%BB%9Bi%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ET%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n%20v%E1%BB%ABa%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20t%E1%BB%AB%20m%E1%BB%99t%20thi%E1%BA%BFt%20b%E1%BB%8B%20ch%C6%B0a%20t%E1%BB%ABng%20d%C3%B9ng.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EThi%E1%BA%BFt%20b%E1%BB%8B%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthiet_bi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EV%E1%BB%8B%20tr%C3%AD%20g%E1%BA%A7n%20%C4%91%C3%BAng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bvi_tri%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EL%C3%BAc%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bthoi_diem%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3E%C4%90%E1%BB%8Ba%20ch%E1%BB%89%20IP%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdia_chi_ip%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_thiet_bi%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EXem%20thi%E1%BA%BFt%20b%E1%BB%8B%20%C4%91ang%20%C4%91%C4%83ng%20nh%E1%BA%ADp%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_thiet_bi%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EL%C3%A0%20b%E1%BA%A1n%20th%C3%AC%20kh%C3%B4ng%20c%E1%BA%A7n%20l%C3%A0m%20g%C3%AC.%20Kh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%3F%20B%E1%BA%A5m%20n%C3%BAt%20tr%C3%AAn%20%C4%91%E1%BB%83%20%C4%91%C4%83ng%20xu%E1%BA%A5t%20thi%E1%BA%BFt%20b%E1%BB%8B%20%C4%91%C3%B3%2C%20r%E1%BB%93i%20%C4%91%E1%BB%95i%20m%E1%BA%ADt%20kh%E1%BA%A9u.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""New%20sign-in%20to%20your%20account"", ""vi"": ""%C4%90%C4%83ng%20nh%E1%BA%ADp%20m%E1%BB%9Bi%20v%C3%A0o%20t%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%A7a%20b%E1%BA%A1n""}, ""preheader"": {""en"": ""%7B%7Bthiet_bi%7D%7D%20%C2%B7%20%7B%7Bvi_tri%7D%7D%20%C2%B7%20%7B%7Bthoi_diem%7D%7D"", ""vi"": ""%7B%7Bthiet_bi%7D%7D%20%C2%B7%20%7B%7Bvi_tri%7D%7D%20%C2%B7%20%7B%7Bthoi_diem%7D%7D""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('account_locked', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Account%20locked%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20account%20has%20been%20locked%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20account%20%7B%7Bemail%7D%7D%20was%20locked%20on%20%7B%7Bthoi_diem%7D%7D%2C%20and%20you%E2%80%99ve%20been%20signed%20out%20everywhere.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EYour%20data%20is%20kept.%20If%20you%20think%20this%20is%20a%20mistake%2C%20contact%20an%20admin%20or%20HR.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThis%20email%20doesn%E2%80%99t%20include%20the%20reason%3B%20only%20admins%20can%20see%20it%20in%20the%20activity%20log.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20T%C3%A0i%20kho%E1%BA%A3n%20b%E1%BB%8B%20kho%C3%A1%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3ET%C3%A0i%20kho%E1%BA%A3n%20%C4%91%C3%A3%20b%E1%BB%8B%20kho%C3%A1%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ET%C3%A0i%20kho%E1%BA%A3n%20%7B%7Bemail%7D%7D%20%C4%91%C3%A3%20b%E1%BB%8B%20kho%C3%A1%20t%E1%BB%AB%20%7B%7Bthoi_diem%7D%7D.%20B%E1%BA%A1n%20%C4%91%C3%A3%20b%E1%BB%8B%20%C4%91%C4%83ng%20xu%E1%BA%A5t%20kh%E1%BB%8Fi%20m%E1%BB%8Di%20thi%E1%BA%BFt%20b%E1%BB%8B.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ED%E1%BB%AF%20li%E1%BB%87u%20c%E1%BB%A7a%20b%E1%BA%A1n%20v%E1%BA%ABn%20%C4%91%C6%B0%E1%BB%A3c%20gi%E1%BB%AF%20nguy%C3%AAn.%20N%E1%BA%BFu%20b%E1%BA%A1n%20ngh%C4%A9%20%C4%91%C3%A2y%20l%C3%A0%20nh%E1%BA%A7m%20l%E1%BA%ABn%2C%20li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20ho%E1%BA%B7c%20ph%C3%B2ng%20Nh%C3%A2n%20s%E1%BB%B1.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EEmail%20n%C3%A0y%20kh%C3%B4ng%20ghi%20l%C3%BD%20do%20kho%C3%A1%3B%20l%C3%BD%20do%20ch%E1%BB%89%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20xem%20%C4%91%C6%B0%E1%BB%A3c%20trong%20nh%E1%BA%ADt%20k%C3%BD.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20portal%20account%20has%20been%20locked"", ""vi"": ""T%C3%A0i%20kho%E1%BA%A3n%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91%C3%A3%20b%E1%BB%8B%20kho%C3%A1""}, ""preheader"": {""en"": ""Contact%20an%20admin%20if%20you%20need%20it%20reopened."", ""vi"": ""Li%C3%AAn%20h%E1%BB%87%20qu%E1%BA%A3n%20tr%E1%BB%8B%20vi%C3%AAn%20n%E1%BA%BFu%20c%E1%BA%A7n%20m%E1%BB%9F%20l%E1%BA%A1i.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('export_ready', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Export%20ready%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20file%20is%20ready%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20%7B%7Bten_file_xuat%7D%7D%20export%20you%20requested%20at%20%7B%7Bthoi_diem_yeu_cau%7D%7D%20is%20ready.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ERows%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bso_dong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EFilters%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbo_loc%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EFormat%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdinh_dang%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_tai_file%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3EDownload%20file%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EIf%20the%20button%20doesn%E2%80%99t%20work%2C%20open%20this%20link%3A%3Cbr%3E%7B%7Blink_tai_file%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EThe%20link%20expires%20in%2024%20hours%20and%20only%20works%20while%20you%E2%80%99re%20signed%20in.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20File%20xu%E1%BA%A5t%20s%E1%BA%B5n%20s%C3%A0ng%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EFile%20c%E1%BB%A7a%20b%E1%BA%A1n%20%C4%91%C3%A3%20s%E1%BA%B5n%20s%C3%A0ng%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EFile%20xu%E1%BA%A5t%20%7B%7Bten_file_xuat%7D%7D%20b%E1%BA%A1n%20y%C3%AAu%20c%E1%BA%A7u%20l%C3%BAc%20%7B%7Bthoi_diem_yeu_cau%7D%7D%20%C4%91%C3%A3%20t%E1%BA%A1o%20xong.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ES%E1%BB%91%20d%C3%B2ng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bso_dong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EB%E1%BB%99%20l%E1%BB%8Dc%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbo_loc%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3E%C4%90%E1%BB%8Bnh%20d%E1%BA%A1ng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdinh_dang%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ca%20href%3D%22%7B%7Blink_tai_file%7D%7D%22%20style%3D%22display%3Ainline-block%3Bpadding%3A12px%2020px%3Bbackground%3A%232f5bea%3Bcolor%3A%23ffffff%3Bborder-radius%3A8px%3Btext-decoration%3Anone%22%3ET%E1%BA%A3i%20file%3C%2Fa%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A12px%3Bcolor%3A%235b6170%22%3EN%E1%BA%BFu%20n%C3%BAt%20kh%C3%B4ng%20b%E1%BA%A5m%20%C4%91%C6%B0%E1%BB%A3c%2C%20m%E1%BB%9F%20li%C3%AAn%20k%E1%BA%BFt%20n%C3%A0y%3A%3Cbr%3E%7B%7Blink_tai_file%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3ELi%C3%AAn%20k%E1%BA%BFt%20h%E1%BA%BFt%20h%E1%BA%A1n%20sau%2024%20gi%E1%BB%9D%20v%C3%A0%20ch%E1%BB%89%20m%E1%BB%9F%20%C4%91%C6%B0%E1%BB%A3c%20khi%20b%E1%BA%A1n%20%C4%91%C3%A3%20%C4%91%C4%83ng%20nh%E1%BA%ADp.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20%7B%7Bten_file_xuat%7D%7D%20export%20is%20ready"", ""vi"": ""File%20xu%E1%BA%A5t%20%7B%7Bten_file_xuat%7D%7D%20%C4%91%C3%A3%20s%E1%BA%B5n%20s%C3%A0ng""}, ""preheader"": {""en"": ""%7B%7Bso_dong%7D%7D%20rows%20%C2%B7%20download%20within%2024%20hours."", ""vi"": ""%7B%7Bso_dong%7D%7D%20d%C3%B2ng%20%C2%B7%20t%E1%BA%A3i%20trong%2024%20gi%E1%BB%9D.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('maintenance', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Maintenance%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EScheduled%20maintenance%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EThe%20internal%20portal%20will%20be%20offline%20for%20maintenance.%20You%20won%E2%80%99t%20be%20able%20to%20sign%20in%20or%20make%20changes%20during%20this%20time%2C%20so%20save%20any%20work%20first.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EStarts%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbat_dau%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EExpected%20end%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdu_kien_xong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EAffects%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bpham_vi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EWe%E2%80%99ll%20email%20again%20if%20the%20schedule%20changes.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20L%E1%BB%8Bch%20b%E1%BA%A3o%20tr%C3%AC%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EL%E1%BB%8Bch%20b%E1%BA%A3o%20tr%C3%AC%20h%E1%BB%87%20th%E1%BB%91ng%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20%7B%7Bten_nguoi_nhan%7D%7D%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EC%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20s%E1%BA%BD%20t%E1%BA%A1m%20ng%C6%B0ng%20%C4%91%E1%BB%83%20b%E1%BA%A3o%20tr%C3%AC.%20Trong%20th%E1%BB%9Di%20gian%20n%C3%A0y%20b%E1%BA%A1n%20kh%C3%B4ng%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20hay%20thao%20t%C3%A1c%20%C4%91%C6%B0%E1%BB%A3c%3B%20c%C3%B4ng%20vi%E1%BB%87c%20%C4%91ang%20d%E1%BB%9F%20n%C3%AAn%20l%C6%B0u%20tr%C6%B0%E1%BB%9Bc.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%20style%3D%22margin%3A0%200%2016px%3Bbackground%3A%23f5f6f8%3Bborder-radius%3A8px%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EB%E1%BA%AFt%20%C4%91%E1%BA%A7u%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bbat_dau%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3ED%E1%BB%B1%20ki%E1%BA%BFn%20xong%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bdu_kien_xong%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%20%20%3Ctr%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bwidth%3A40%25%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3E%E1%BA%A2nh%20h%C6%B0%E1%BB%9Fng%3C%2Ftd%3E%3Ctd%20style%3D%22padding%3A8px%2014px%3Bfont-size%3A14px%22%3E%7B%7Bpham_vi%7D%7D%3C%2Ftd%3E%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EB%E1%BA%A1n%20s%E1%BA%BD%20nh%E1%BA%ADn%20email%20kh%C3%A1c%20n%E1%BA%BFu%20l%E1%BB%8Bch%20thay%20%C4%91%E1%BB%95i.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Portal%20maintenance%20on%20%7B%7Bbat_dau%7D%7D"", ""vi"": ""B%E1%BA%A3o%20tr%C3%AC%20c%E1%BB%95ng%20n%E1%BB%99i%20b%E1%BB%99%20l%C3%BAc%20%7B%7Bbat_dau%7D%7D""}, ""preheader"": {""en"": ""You%20won%E2%80%99t%20be%20able%20to%20sign%20in%20during%20this%20window."", ""vi"": ""Trong%20th%E1%BB%9Di%20gian%20n%C3%A0y%20kh%C3%B4ng%20%C4%91%C4%83ng%20nh%E1%BA%ADp%20%C4%91%C6%B0%E1%BB%A3c.""}}', NULL, NULL, NULL);


--
--");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_departments_users_HeadUserId",
                schema: "portal",
                table: "departments");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "audit_logs",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "email_changes",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "email_template_defaults",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "email_templates",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "export_files",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "invitations",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "labels",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "menus",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "notification_preferences",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "notification_templates",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "notifications",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "permission_groups",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "refresh_tokens",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "role_permissions",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "search_actions",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "system_settings",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "permissions",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "users",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "departments",
                schema: "portal");
        }
    }
}
