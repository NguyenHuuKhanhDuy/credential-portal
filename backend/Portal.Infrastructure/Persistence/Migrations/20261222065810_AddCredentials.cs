using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCredentials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "credential_links",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RecipientName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RecipientEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    AuthMode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TokenNonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PasscodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    MaxViews = table.Column<int>(type: "integer", nullable: false),
                    ViewsUsed = table.Column<int>(type: "integer", nullable: false),
                    FailedAttempts = table.Column<int>(type: "integer", nullable: false),
                    OtpSendCount = table.Column<int>(type: "integer", nullable: false),
                    LockedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokeReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FirstOpenedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PurgeAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ContentDeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReferenceCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    NotifyOpened = table.Column<bool>(type: "boolean", nullable: false),
                    NotifySubmitted = table.Column<bool>(type: "boolean", nullable: false),
                    NotifyViewed = table.Column<bool>(type: "boolean", nullable: false),
                    NotifyUsedUp = table.Column<bool>(type: "boolean", nullable: false),
                    NotifyLocked = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credential_links_users_CreatedById",
                        column: x => x.CreatedById,
                        principalSchema: "portal",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "credential_secrets",
                schema: "portal",
                columns: table => new
                {
                    Name = table.Column<string>(type: "character varying(127)", maxLength: 127, nullable: false),
                    Cipher = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_secrets", x => x.Name);
                });

            migrationBuilder.CreateTable(
                name: "credential_templates",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UsedFor = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Fields = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "credential_events",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ActorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Args = table.Column<string>(type: "jsonb", nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Device = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_events", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credential_events_credential_links_LinkId",
                        column: x => x.LinkId,
                        principalSchema: "portal",
                        principalTable: "credential_links",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credential_fields",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    Spec = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_fields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credential_fields_credential_links_LinkId",
                        column: x => x.LinkId,
                        principalSchema: "portal",
                        principalTable: "credential_links",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credential_otps",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_otps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credential_otps_credential_links_LinkId",
                        column: x => x.LinkId,
                        principalSchema: "portal",
                        principalTable: "credential_links",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credential_sessions",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credential_sessions_credential_links_LinkId",
                        column: x => x.LinkId,
                        principalSchema: "portal",
                        principalTable: "credential_links",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credential_views",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Device = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_views", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credential_views_credential_links_LinkId",
                        column: x => x.LinkId,
                        principalSchema: "portal",
                        principalTable: "credential_links",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credential_template_uses",
                schema: "portal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_template_uses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credential_template_uses_credential_templates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "portal",
                        principalTable: "credential_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "credential_values",
                schema: "portal",
                columns: table => new
                {
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "text", nullable: true),
                    SecretName = table.Column<string>(type: "character varying(127)", maxLength: 127, nullable: true),
                    FileKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    FileSize = table.Column<long>(type: "bigint", nullable: true),
                    Fingerprint = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    KeyInfo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    SetAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_values", x => x.FieldId);
                    table.ForeignKey(
                        name: "FK_credential_values_credential_fields_FieldId",
                        column: x => x.FieldId,
                        principalSchema: "portal",
                        principalTable: "credential_fields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_credential_events_LinkId_At",
                schema: "portal",
                table: "credential_events",
                columns: new[] { "LinkId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_credential_fields_LinkId",
                schema: "portal",
                table: "credential_fields",
                column: "LinkId");

            migrationBuilder.CreateIndex(
                name: "IX_credential_links_CreatedById",
                schema: "portal",
                table: "credential_links",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_credential_links_Kind_CreatedAt",
                schema: "portal",
                table: "credential_links",
                columns: new[] { "Kind", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_credential_links_TokenHash",
                schema: "portal",
                table: "credential_links",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_credential_otps_LinkId",
                schema: "portal",
                table: "credential_otps",
                column: "LinkId");

            migrationBuilder.CreateIndex(
                name: "IX_credential_sessions_LinkId",
                schema: "portal",
                table: "credential_sessions",
                column: "LinkId");

            migrationBuilder.CreateIndex(
                name: "IX_credential_sessions_TokenHash",
                schema: "portal",
                table: "credential_sessions",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_credential_template_uses_TemplateId",
                schema: "portal",
                table: "credential_template_uses",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_credential_template_uses_UserId_At",
                schema: "portal",
                table: "credential_template_uses",
                columns: new[] { "UserId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_credential_views_LinkId",
                schema: "portal",
                table: "credential_views",
                column: "LinkId");

            // Reference data of the module.
            migrationBuilder.Sql(@"-- The example ""leave"" module is replaced by the first real one.
DELETE FROM portal.role_permissions WHERE ""PermissionCode"" LIKE 'leave.%';
DELETE FROM portal.permissions WHERE ""GroupKey"" = 'leave';
DELETE FROM portal.permission_groups WHERE ""Key"" = 'leave';
DELETE FROM portal.menus WHERE ""Key"" = 'leave.requests';
INSERT INTO portal.permission_groups (""Key"", ""Name"", ""Description"", ""Tag"", ""TagLabel"", ""SortOrder"") VALUES ('credentials', '{""en"": ""Credentials"", ""vi"": ""Credentials""}', '{""en"": ""Request%20links%2C%20share%20links%2C%20field%20templates"", ""vi"": ""Link%20nh%E1%BA%ADn%2C%20link%20g%E1%BB%ADi%2C%20m%E1%BA%ABu%20b%E1%BB%99%20tr%C6%B0%E1%BB%9Dng""}', 'module', '{""en"": ""Business%20module"", ""vi"": ""Module%20nghi%E1%BB%87p%20v%E1%BB%A5""}', 2);
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_requests.view', 'credentials', '{""en"": ""Create%20and%20view%20request%20links"", ""vi"": ""T%E1%BA%A1o%20%26%20xem%20link%20nh%E1%BA%ADn""}', '{""en"": ""Create%20links%20that%20ask%20partners%20for%20information"", ""vi"": ""T%E1%BA%A1o%20link%20y%C3%AAu%20c%E1%BA%A7u%20%C4%91%E1%BB%91i%20t%C3%A1c%20nh%E1%BA%ADp%20th%C3%B4ng%20tin""}', false, false, true, 'Company', 1, 'credentials.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_requests.reveal', 'credentials', '{""en"": ""View%20received%20data"", ""vi"": ""Xem%20d%E1%BB%AF%20li%E1%BB%87u%20%C4%91%C3%A3%20nh%E1%BA%ADn""}', '{""en"": ""Show%20secret%20values%2C%20with%20a%20new%20check%20every%20time"", ""vi"": ""Hi%E1%BB%87n%20gi%C3%A1%20tr%E1%BB%8B%20b%C3%AD%20m%E1%BA%ADt%2C%20ph%E1%BA%A3i%20x%C3%A1c%20th%E1%BB%B1c%20l%E1%BA%A1i%20m%E1%BB%97i%20l%E1%BA%A7n""}', true, false, true, 'Company', 2, 'credentials.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_requests.manage', 'credentials', '{""en"": ""Revoke%2C%20extend%20and%20unlock"", ""vi"": ""Thu%20h%E1%BB%93i%2C%20gia%20h%E1%BA%A1n%20%26%20m%E1%BB%9F%20kho%C3%A1""}', '{""en"": ""Close%20links%2C%20extend%20them%2C%20unlock%20locked%20ones"", ""vi"": ""%C4%90%C3%B3ng%20link%2C%20k%C3%A9o%20d%C3%A0i%20h%E1%BA%A1n%2C%20m%E1%BB%9F%20link%20b%E1%BB%8B%20kho%C3%A1""}', false, false, true, 'Company', 3, 'credentials.requests');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_shares.view', 'credentials', '{""en"": ""Create%20and%20view%20share%20links"", ""vi"": ""T%E1%BA%A1o%20%26%20xem%20link%20g%E1%BB%ADi""}', '{""en"": ""Share%20information%20with%20partners%20through%20a%20link"", ""vi"": ""Chia%20s%E1%BA%BB%20th%C3%B4ng%20tin%20cho%20%C4%91%E1%BB%91i%20t%C3%A1c%20qua%20link""}', false, false, true, 'Company', 4, 'credentials.shares');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_shares.reveal', 'credentials', '{""en"": ""View%20sent%20content"", ""vi"": ""Xem%20l%E1%BA%A1i%20n%E1%BB%99i%20dung%20%C4%91%C3%A3%20g%E1%BB%ADi""}', '{""en"": ""Show%20secret%20values%20before%20they%20are%20deleted"", ""vi"": ""Hi%E1%BB%87n%20gi%C3%A1%20tr%E1%BB%8B%20b%C3%AD%20m%E1%BA%ADt%20tr%C6%B0%E1%BB%9Bc%20khi%20b%E1%BB%8B%20xo%C3%A1""}', true, false, true, 'Company', 5, 'credentials.shares');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_shares.manage', 'credentials', '{""en"": ""Revoke%20and%20extend%20share%20links"", ""vi"": ""Thu%20h%E1%BB%93i%20%26%20gia%20h%E1%BA%A1n%20link%20g%E1%BB%ADi""}', '{""en"": ""Close%20links%2C%20extend%20them%2C%20unlock%20locked%20ones"", ""vi"": ""%C4%90%C3%B3ng%20link%2C%20k%C3%A9o%20d%C3%A0i%20h%E1%BA%A1n%2C%20m%E1%BB%9F%20link%20b%E1%BB%8B%20kho%C3%A1""}', false, false, true, 'Company', 6, 'credentials.shares');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_templates.manage', 'credentials', '{""en"": ""Manage%20field%20templates"", ""vi"": ""Qu%E1%BA%A3n%20l%C3%BD%20m%E1%BA%ABu%20b%E1%BB%99%20tr%C6%B0%E1%BB%9Dng""}', '{""en"": ""Add%2C%20edit%20and%20delete%20shared%20templates"", ""vi"": ""Th%C3%AAm%2C%20s%E1%BB%ADa%2C%20xo%C3%A1%20m%E1%BA%ABu%20d%C3%B9ng%20chung""}', false, false, false, 'Company', 7, 'credentials.manage');
INSERT INTO portal.permissions (""Code"", ""GroupKey"", ""Title"", ""Description"", ""Sensitive"", ""Irreversible"", ""SupportsScope"", ""MaxScope"", ""SortOrder"", ""MenuKey"") VALUES ('credential_settings.manage', 'credentials', '{""en"": ""Module%20settings"", ""vi"": ""C%C3%A0i%20%C4%91%E1%BA%B7t%20module""}', '{""en"": ""Expiry%2C%20locking%20and%20how%20long%20data%20is%20kept"", ""vi"": ""H%E1%BA%A1n%20d%C3%B9ng%2C%20kho%C3%A1%2C%20th%E1%BB%9Di%20gian%20gi%E1%BB%AF%20d%E1%BB%AF%20li%E1%BB%87u""}', true, false, false, 'Company', 8, 'credentials.manage');
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('db6e2f56-0028-58a8-8225-3e99248b4db7', 'credentials', NULL, 'business', '{""en"": ""Credentials"", ""vi"": ""Credentials""}', 'key', '/admin/credentials', NULL, 5, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('9f44b8cd-30cd-5892-ac63-d5375fba1548', 'credentials.requests', 'db6e2f56-0028-58a8-8225-3e99248b4db7', NULL, '{""en"": ""Request%20links"", ""vi"": ""Link%20nh%E1%BA%ADn""}', NULL, '/admin/credentials/requests', 'credential_requests.view', 1, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('be1e64e7-628c-5f20-a6f3-85bb90d32311', 'credentials.shares', 'db6e2f56-0028-58a8-8225-3e99248b4db7', NULL, '{""en"": ""Share%20links"", ""vi"": ""Link%20g%E1%BB%ADi""}', NULL, '/admin/credentials/shares', 'credential_shares.view', 2, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('34123832-0000-5745-9418-055991e2338b', 'credentials.templates', 'db6e2f56-0028-58a8-8225-3e99248b4db7', NULL, '{""en"": ""Field%20templates"", ""vi"": ""M%E1%BA%ABu%20b%E1%BB%99%20tr%C6%B0%E1%BB%9Dng""}', NULL, '/admin/credentials/templates', 'credential_templates.manage', 3, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('337c8d58-8057-5d33-b23e-6f39a53c5896', 'credentials.settings', 'db6e2f56-0028-58a8-8225-3e99248b4db7', NULL, '{""en"": ""Settings"", ""vi"": ""C%C3%A0i%20%C4%91%E1%BA%B7t""}', NULL, '/admin/credentials/settings', 'credential_settings.manage', 4, true);
INSERT INTO portal.menus (""Id"", ""Key"", ""ParentId"", ""SectionKey"", ""Title"", ""Icon"", ""Path"", ""PermissionCode"", ""SortOrder"", ""IsActive"") VALUES ('7c8a73cd-cd03-5867-af8b-223f1fb8f75f', 'credentials.manage', NULL, NULL, '{""en"": ""Templates%20and%20settings"", ""vi"": ""M%E1%BA%ABu%20%26%20c%C3%A0i%20%C4%91%E1%BA%B7t""}', NULL, NULL, NULL, 101, true);
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('credential_opened', '{""en"": ""A%20partner%20opened%20your%20link"", ""vi"": ""%C4%90%E1%BB%91i%20t%C3%A1c%20%C4%91%C3%A3%20m%E1%BB%9F%20link""}', '{""en"": ""%7Brecipient%7D%20opened%20the%20link%20%E2%80%9C%7Btitle%7D%E2%80%9D."", ""vi"": ""%7Brecipient%7D%20%C4%91%C3%A3%20m%E1%BB%9F%20link%20%E2%80%9C%7Btitle%7D%E2%80%9D.""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('credential_submitted', '{""en"": ""A%20partner%20sent%20the%20information"", ""vi"": ""%C4%90%E1%BB%91i%20t%C3%A1c%20%C4%91%C3%A3%20g%E1%BB%ADi%20th%C3%B4ng%20tin""}', '{""en"": ""%7Brecipient%7D%20sent%20the%20information%20through%20%E2%80%9C%7Btitle%7D%E2%80%9D."", ""vi"": ""%7Brecipient%7D%20%C4%91%C3%A3%20g%E1%BB%ADi%20th%C3%B4ng%20tin%20qua%20link%20%E2%80%9C%7Btitle%7D%E2%80%9D.""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('credential_viewed', '{""en"": ""A%20partner%20viewed%20what%20you%20sent"", ""vi"": ""%C4%90%E1%BB%91i%20t%C3%A1c%20%C4%91%C3%A3%20xem%20n%E1%BB%99i%20dung""}', '{""en"": ""%7Brecipient%7D%20viewed%20the%20content%20of%20%E2%80%9C%7Btitle%7D%E2%80%9D."", ""vi"": ""%7Brecipient%7D%20%C4%91%C3%A3%20xem%20n%E1%BB%99i%20dung%20c%E1%BB%A7a%20link%20%E2%80%9C%7Btitle%7D%E2%80%9D.""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('credential_used_up', '{""en"": ""A%20share%20link%20has%20no%20views%20left"", ""vi"": ""Link%20g%E1%BB%ADi%20%C4%91%C3%A3%20h%E1%BA%BFt%20l%C6%B0%E1%BB%A3t%20xem""}', '{""en"": ""The%20link%20%E2%80%9C%7Btitle%7D%E2%80%9D%20has%20no%20views%20left."", ""vi"": ""Link%20%E2%80%9C%7Btitle%7D%E2%80%9D%20%C4%91%C3%A3%20h%E1%BA%BFt%20l%C6%B0%E1%BB%A3t%20xem.""}');
INSERT INTO portal.notification_templates (""Type"", ""Subject"", ""Body"") VALUES ('credential_locked', '{""en"": ""A%20link%20was%20locked"", ""vi"": ""Link%20b%E1%BB%8B%20kho%C3%A1""}', '{""en"": ""The%20link%20%E2%80%9C%7Btitle%7D%E2%80%9D%20was%20locked%20after%20too%20many%20wrong%20codes."", ""vi"": ""Link%20%E2%80%9C%7Btitle%7D%E2%80%9D%20b%E1%BB%8B%20kho%C3%A1%20v%C3%AC%20nh%E1%BA%ADp%20sai%20m%C3%A3%20nhi%E1%BB%81u%20l%E1%BA%A7n.""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'CredentialLink', '{""en"": ""Credential%20link"", ""vi"": ""Link%20credentials""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('audit.entity', 'CredentialTemplate', '{""en"": ""Field%20template"", ""vi"": ""M%E1%BA%ABu%20b%E1%BB%99%20tr%C6%B0%E1%BB%9Dng""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'ten_link', '{""en"": ""Payment%20gateway%20connection"", ""vi"": ""Th%C3%B4ng%20tin%20k%E1%BA%BFt%20n%E1%BB%91i%20c%E1%BB%95ng%20thanh%20to%C3%A1n""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'nguoi_gui', '{""en"": ""Tran%20Quoc%20Bao"", ""vi"": ""Tr%E1%BA%A7n%20Qu%E1%BB%91c%20B%E1%BA%A3o""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'ma_xac_nhan', '{""en"": ""482%20915"", ""vi"": ""482%20915""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'han_ma', '{""en"": ""10%3A49%2C%2022%2F12%2F2026"", ""vi"": ""10%3A49%2C%2022%2F12%2F2026""}');
INSERT INTO portal.labels (""Group"", ""Key"", ""Name"") VALUES ('email.sample', 'so_phut', '{""en"": ""10"", ""vi"": ""10""}');
INSERT INTO portal.email_templates (""Key"", ""Fields"", ""UpdatedAt"", ""UpdatedBy"", ""UpdatedByName"") VALUES ('credential_code', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Link%20verification%20code%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20code%20to%20open%20the%20link%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EYou%20opened%20the%20link%20%E2%80%9C%7B%7Bten_link%7D%7D%E2%80%9D%20sent%20by%20%7B%7Bnguoi_gui%7D%7D%20%28%7B%7Bten_cong_ty%7D%7D%29.%20Enter%20the%20code%20below%20to%20continue.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A18px%200%204px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EVerification%20code%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A0%3Bfont-size%3A30px%3Bfont-weight%3A700%3Bletter-spacing%3A6px%22%3E%7B%7Bma_xac_nhan%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A4px%200%2018px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EExpires%20%7B%7Bhan_ma%7D%7D%20%28%7B%7Bso_phut%7D%7D%20minutes%29%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EDidn%E2%80%99t%20open%20a%20link%3F%20Ignore%20this%20email%3B%20nobody%20can%20see%20anything%20without%20the%20code.%20Don%E2%80%99t%20forward%20the%20code%20to%20anyone.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20M%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20link%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EM%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20%C4%91%E1%BB%83%20m%E1%BB%9F%20link%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20b%E1%BA%A1n%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EB%E1%BA%A1n%20v%E1%BB%ABa%20m%E1%BB%9F%20link%20%E2%80%9C%7B%7Bten_link%7D%7D%E2%80%9D%20do%20%7B%7Bnguoi_gui%7D%7D%20%28%7B%7Bten_cong_ty%7D%7D%29%20g%E1%BB%ADi.%20Nh%E1%BA%ADp%20m%C3%A3%20d%C6%B0%E1%BB%9Bi%20%C4%91%C3%A2y%20%C4%91%E1%BB%83%20ti%E1%BA%BFp%20t%E1%BB%A5c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A18px%200%204px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EM%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A0%3Bfont-size%3A30px%3Bfont-weight%3A700%3Bletter-spacing%3A6px%22%3E%7B%7Bma_xac_nhan%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A4px%200%2018px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EH%E1%BA%BFt%20h%E1%BA%A1n%20%7B%7Bhan_ma%7D%7D%20%28%7B%7Bso_phut%7D%7D%20ph%C3%BAt%29%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EKh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%20m%E1%BB%9F%20link%3F%20C%E1%BB%A9%20b%E1%BB%8F%20qua%20email%20n%C3%A0y%3B%20kh%C3%B4ng%20ai%20xem%20%C4%91%C6%B0%E1%BB%A3c%20g%C3%AC%20n%E1%BA%BFu%20kh%C3%B4ng%20c%C3%B3%20m%C3%A3.%20%C4%90%E1%BB%ABng%20chuy%E1%BB%83n%20ti%E1%BA%BFp%20m%C3%A3%20cho%20ng%C6%B0%E1%BB%9Di%20kh%C3%A1c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20code%20to%20open%20a%20link%20from%20%7B%7Bten_cong_ty%7D%7D"", ""vi"": ""M%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20%C4%91%E1%BB%83%20m%E1%BB%9F%20link%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D""}, ""preheader"": {""en"": ""The%20code%20is%20valid%20for%20%7B%7Bso_phut%7D%7D%20minutes.%20Don%E2%80%99t%20forward%20this%20email."", ""vi"": ""M%C3%A3%20c%C3%B3%20hi%E1%BB%87u%20l%E1%BB%B1c%20%7B%7Bso_phut%7D%7D%20ph%C3%BAt.%20Kh%C3%B4ng%20chuy%E1%BB%83n%20ti%E1%BA%BFp%20email%20n%C3%A0y.""}}', NULL, NULL, NULL);
INSERT INTO portal.email_template_defaults (""Key"", ""Fields"") VALUES ('credential_code', '{""html"": {""en"": ""%3C%21--%20Template%3A%20Link%20verification%20code%20%C2%B7%20en%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EYour%20code%20to%20open%20the%20link%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EHi%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EYou%20opened%20the%20link%20%E2%80%9C%7B%7Bten_link%7D%7D%E2%80%9D%20sent%20by%20%7B%7Bnguoi_gui%7D%7D%20%28%7B%7Bten_cong_ty%7D%7D%29.%20Enter%20the%20code%20below%20to%20continue.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A18px%200%204px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EVerification%20code%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A0%3Bfont-size%3A30px%3Bfont-weight%3A700%3Bletter-spacing%3A6px%22%3E%7B%7Bma_xac_nhan%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A4px%200%2018px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EExpires%20%7B%7Bhan_ma%7D%7D%20%28%7B%7Bso_phut%7D%7D%20minutes%29%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EDidn%E2%80%99t%20open%20a%20link%3F%20Ignore%20this%20email%3B%20nobody%20can%20see%20anything%20without%20the%20code.%20Don%E2%80%99t%20forward%20the%20code%20to%20anyone.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Automated%20email%20from%20%7B%7Bten_cong_ty%7D%7D.%20Please%20don%E2%80%99t%20reply.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E"", ""vi"": ""%3C%21--%20M%E1%BA%ABu%3A%20M%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20link%20%C2%B7%20vi%20--%3E%0A%3Ctable%20role%3D%22presentation%22%20width%3D%22100%25%22%20cellpadding%3D%220%22%20cellspacing%3D%220%22%3E%0A%20%20%3Ctr%3E%0A%20%20%20%20%3Ctd%20align%3D%22center%22%20style%3D%22padding%3A24px%3Bbackground%3A%23f5f6f8%22%3E%0A%20%20%20%20%20%20%3Ctable%20role%3D%22presentation%22%20width%3D%22600%22%20style%3D%22background%3A%23ffffff%3Bborder-radius%3A12px%22%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A20px%2028px%3Bfont-weight%3A700%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%7B%7Blogo_cong_ty%7D%7D%20%7B%7Bten_cong_ty%7D%7D%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A28px%3Bfont%3A15px%2F1.6%20Arial%2Csans-serif%3Bcolor%3A%231a1d24%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Ch1%20style%3D%22margin%3A0%200%2014px%3Bfont-size%3A20px%22%3EM%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20%C4%91%E1%BB%83%20m%E1%BB%9F%20link%3C%2Fh1%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3ECh%C3%A0o%20b%E1%BA%A1n%2C%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%3EB%E1%BA%A1n%20v%E1%BB%ABa%20m%E1%BB%9F%20link%20%E2%80%9C%7B%7Bten_link%7D%7D%E2%80%9D%20do%20%7B%7Bnguoi_gui%7D%7D%20%28%7B%7Bten_cong_ty%7D%7D%29%20g%E1%BB%ADi.%20Nh%E1%BA%ADp%20m%C3%A3%20d%C6%B0%E1%BB%9Bi%20%C4%91%C3%A2y%20%C4%91%E1%BB%83%20ti%E1%BA%BFp%20t%E1%BB%A5c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A18px%200%204px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EM%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A0%3Bfont-size%3A30px%3Bfont-weight%3A700%3Bletter-spacing%3A6px%22%3E%7B%7Bma_xac_nhan%7D%7D%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22margin%3A4px%200%2018px%3Bfont-size%3A13px%3Bcolor%3A%235b6170%22%3EH%E1%BA%BFt%20h%E1%BA%A1n%20%7B%7Bhan_ma%7D%7D%20%28%7B%7Bso_phut%7D%7D%20ph%C3%BAt%29%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20%3Cp%20style%3D%22font-size%3A13px%3Bcolor%3A%235b6170%22%3EKh%C3%B4ng%20ph%E1%BA%A3i%20b%E1%BA%A1n%20m%E1%BB%9F%20link%3F%20C%E1%BB%A9%20b%E1%BB%8F%20qua%20email%20n%C3%A0y%3B%20kh%C3%B4ng%20ai%20xem%20%C4%91%C6%B0%E1%BB%A3c%20g%C3%AC%20n%E1%BA%BFu%20kh%C3%B4ng%20c%C3%B3%20m%C3%A3.%20%C4%90%E1%BB%ABng%20chuy%E1%BB%83n%20ti%E1%BA%BFp%20m%C3%A3%20cho%20ng%C6%B0%E1%BB%9Di%20kh%C3%A1c.%3C%2Fp%3E%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%20%20%3Ctr%3E%0A%20%20%20%20%20%20%20%20%20%20%3Ctd%20style%3D%22padding%3A16px%2028px%3Bbackground%3A%23f5f6f8%3Bfont-size%3A12px%3Bcolor%3A%236b7180%22%3E%0A%20%20%20%20%20%20%20%20%20%20%20%20Email%20t%E1%BB%B1%20%C4%91%E1%BB%99ng%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D.%20Vui%20l%C3%B2ng%20kh%C3%B4ng%20tr%E1%BA%A3%20l%E1%BB%9Di%20email%20n%C3%A0y.%0A%20%20%20%20%20%20%20%20%20%20%3C%2Ftd%3E%0A%20%20%20%20%20%20%20%20%3C%2Ftr%3E%0A%20%20%20%20%20%20%3C%2Ftable%3E%0A%20%20%20%20%3C%2Ftd%3E%0A%20%20%3C%2Ftr%3E%0A%3C%2Ftable%3E""}, ""subject"": {""en"": ""Your%20code%20to%20open%20a%20link%20from%20%7B%7Bten_cong_ty%7D%7D"", ""vi"": ""M%C3%A3%20x%C3%A1c%20nh%E1%BA%ADn%20%C4%91%E1%BB%83%20m%E1%BB%9F%20link%20t%E1%BB%AB%20%7B%7Bten_cong_ty%7D%7D""}, ""preheader"": {""en"": ""The%20code%20is%20valid%20for%20%7B%7Bso_phut%7D%7D%20minutes.%20Don%E2%80%99t%20forward%20this%20email."", ""vi"": ""M%C3%A3%20c%C3%B3%20hi%E1%BB%87u%20l%E1%BB%B1c%20%7B%7Bso_phut%7D%7D%20ph%C3%BAt.%20Kh%C3%B4ng%20chuy%E1%BB%83n%20ti%E1%BA%BFp%20email%20n%C3%A0y.""}}');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reference data of the module.
            migrationBuilder.Sql(@"DELETE FROM portal.email_templates WHERE ""Key"" = 'credential_code';
DELETE FROM portal.email_template_defaults WHERE ""Key"" = 'credential_code';
DELETE FROM portal.labels WHERE ""Group"" = 'audit.entity' AND ""Key"" IN ('CredentialLink', 'CredentialTemplate');
DELETE FROM portal.labels WHERE ""Group"" = 'email.sample' AND ""Key"" IN ('ten_link', 'nguoi_gui', 'ma_xac_nhan', 'han_ma', 'so_phut');
DELETE FROM portal.notification_templates WHERE ""Type"" LIKE 'credential_%';
DELETE FROM portal.menus WHERE ""Key"" LIKE 'credentials%';
DELETE FROM portal.role_permissions WHERE ""PermissionCode"" LIKE 'credential_%';
DELETE FROM portal.permissions WHERE ""GroupKey"" = 'credentials';
DELETE FROM portal.permission_groups WHERE ""Key"" = 'credentials';");

            migrationBuilder.DropTable(
                name: "credential_events",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_otps",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_secrets",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_sessions",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_template_uses",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_values",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_views",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_templates",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_fields",
                schema: "portal");

            migrationBuilder.DropTable(
                name: "credential_links",
                schema: "portal");
        }
    }
}
