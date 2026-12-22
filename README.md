# Portal — Trang quản lý nội bộ

Trang quản trị nội bộ gồm đăng nhập (kèm 2FA), người dùng, vai trò & phân quyền, nhật ký hoạt động và cài đặt cá nhân.
Đặc tả nằm ở `openspec/changes/internal-admin-portal/` (proposal, design, specs, tasks).

## Cấu trúc thư mục
```
backend/                    ASP.NET Core 10 (modular monolith)
  BuildingBlocks/           BaseResponse, ExceptionMiddleware, TraceId, localization, Redis cache, logging, health
  Portal.Domain/            Entity, enum (AppUser, AppRole, AuditLog, ErrorCode, ...)
  Portal.Application/       Features/<Module>/{Commands,Queries}/<Name>/<Name>.cs  (Command + Validator + Handler + Response)
                            Permissions/ (IPermissionProvider, PermissionCatalog, IMenuProvider)
  Portal.Infrastructure/    EF Core + Identity, repository/UnitOfWork, audit interceptor, JWT/refresh token, email, Hangfire jobs, seeder, migrations
  Portal.Api/               Controllers mỏng, Program.cs, authorization, rate limit, CSRF, Swagger
  Portal.UnitTests/         xUnit: unit + tích hợp (Testcontainers PostgreSQL)
frontend/                   React + TypeScript + Vite
  src/app/                  router, shell admin/staff, hộp thoại hết phiên
  src/features/             auth, admin (users, roles, audit), staff (cài đặt cá nhân), kit (trang /_kit, chỉ dev)
  src/shared/               api (orval sinh sẵn + http client), ui (UI Kit), i18n, auth store
  e2e/                      Playwright (chức năng + so ảnh với design)
deploy/, docs/              Mẫu triển khai và tài liệu (xem docs/deployment.md)
openspec/                   Đặc tả thay đổi
```

## Chạy dev
Cần: .NET SDK 10, Node 22, Docker.

```powershell
docker compose -f docker-compose.dev.yml up -d          # PostgreSQL :5440 + Redis :6390
```
API (secret chỉ qua biến môi trường; `Jwt__Key` và `Encryption__Key` tự sinh cho phiên dev, không lưu vào file):
```powershell
cd backend/Portal.Api
$env:Jwt__Key = [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }) -as [byte[]])
$env:Encryption__Key = [Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }) -as [byte[]])
$env:Seed__AdminPassword = '<mật-khẩu-admin-dev>'      # dùng cho quản trị viên đầu tiên (Seed__AdminEmail, mặc định admin@congty.vn)
$env:ASPNETCORE_URLS = 'http://localhost:5080'
$env:Email__LogLinks = 'true'                           # in liên kết mời/đặt lại vào log (chỉ dev)
$env:Swagger__Enabled = 'true'                          # Swagger/Scalar + /openapi/v1.json (chỉ dev)
dotnet run --no-launch-profile
```
Frontend:
```powershell
cd frontend; npm install; npm run dev                   # http://localhost:5173 (proxy /api, /auth, /me tới :5080)
```
Đổi cổng/địa chỉ API: `VITE_API_PROXY` (xem `frontend/.env.example`).

### Biến môi trường chính
| Biến | Mặc định (trong `appsettings.json`) | Ghi chú |
|---|---|---|
| `Jwt__Key` | *(rỗng — bắt buộc)* | API không khởi động khi thiếu. |
| `Encryption__Key` | *(rỗng — bắt buộc)* | Khoá của `ISecretCipher`; thiếu thì API không khởi động. |
| `ConnectionStrings__Default` | PostgreSQL dev `localhost:5440` | |
| `Redis__ConnectionString` | `localhost:6390` | Mất Redis → đọc DB, không lỗi. |
| `Seed__AdminEmail` / `Seed__AdminPassword` | `admin@congty.vn` / rỗng | Tạo quản trị viên đầu tiên khi DB chưa có người dùng. |
| `App__FrontendBaseUrl`, `Cors__AllowedOrigins__0` | `http://localhost:5173` | |
| `Email__Provider` | `Logging` | `Logging`, `Smtp`, `Resend`, `SendGrid`, `Brevo`, `Postmark`, `Mailgun`; khoá từng loại xem [docs/deployment.md](docs/deployment.md). |
| `Storage__Provider` | `Local` | Nơi lưu ảnh tải lên: `Local`, `S3` (AWS, R2, MinIO…), `AzureBlob`; xem [docs/deployment.md](docs/deployment.md). |
| `Credentials__SecretStore` | `Database` | Nơi giữ giá trị bí mật của module Credentials; Production bắt buộc `AzureKeyVault`, xem [docs/deployment.md](docs/deployment.md). |
| `App__PublicBaseUrl` | rỗng | Địa chỉ tạo link gửi đối tác; rỗng thì dùng `App__FrontendBaseUrl`. |
| `Email__LogLinks` | `false` | `true` ghi liên kết email vào log (dev/E2E). |
| `Swagger__Enabled` | `false` | |
| `RateLimiting__LoginPerMinute`, `RateLimiting__RefreshPerMinute` | 10 / 30 | Nâng lên khi chạy E2E. |
| `Proxy__TrustForwardedHeaders` | `false` | Bật khi API sau reverse proxy tin cậy. |
| `Otel__Endpoint` | rỗng | OTLP collector. |

Chỉ có một `appsettings.json` (không có file theo môi trường); mọi khác biệt đi qua biến môi trường.

## Migration
Chạy tự động khi API khởi động (`Database__MigrateOnStartup`). Thêm migration mới:
```powershell
cd backend
dotnet ef migrations add TenMigration -p Portal.Infrastructure -s Portal.Infrastructure -o Persistence/Migrations
```

## Test
```powershell
cd backend;  dotnet test                                   # unit + tích hợp (cần Docker cho Testcontainers)
cd frontend; npx tsc -b; npx eslint src e2e; npx vitest run
```
### E2E và so ảnh với design (Playwright)
Cần API và Vite dev đang chạy (API với `Email__LogLinks=true`, ghi log ra file, nâng `RateLimiting__*`).
```powershell
cd frontend
$env:E2E_BASE_URL = 'http://localhost:5174'                # địa chỉ Vite dev
$env:E2E_ADMIN_PASSWORD = '<mật khẩu admin dev>'
$env:E2E_API_LOG = '<file log của API>'                    # để lấy liên kết mời / đặt lại mật khẩu
$env:E2E_CHROMIUM = '<đường dẫn Chromium có sẵn>'          # tuỳ chọn; bỏ qua thì Playwright dùng trình duyệt tự tải
npx playwright test
```
Ảnh chuẩn nằm ở `frontend/e2e/visual/design` (viewport 1440, sáng + tối, tiếng Việt). Tạo lại từ file design:
```powershell
$env:DESIGN_DIR = '<thư mục chứa *.dc.html của design>'
node e2e/visual/capture-design.mjs light; node e2e/visual/capture-design.mjs dark
```
Bản tiếng Anh không có ảnh chuẩn: `e2e/i18n-en.spec.ts` kiểm tra không lộ khoá dịch và không vỡ bố cục.
Tài khoản dev dùng cho E2E phải ở ngôn ngữ **VI**, chưa bật 2FA (các test tự tạo người dùng riêng cho phần 2FA).

## Cài đặt chung, thông báo, tìm nhanh
- **Cài đặt chung** (`/admin/settings`, quyền `settings.view|manage`) lưu trong bảng `portal.system_settings`; đọc qua `ISettingsService` (cache bộ nhớ 10 giây). Gồm công ty, bảo mật, bảo trì và mẫu email. Máy chủ gửi email (provider) không có trang trong app: cấu hình bằng `Email__Provider` trong appsettings/biến môi trường (xem bảng trên); thư gửi đi qua `IEmailSender`.
- **Bảo trì**: `MaintenanceGuard` trả 503 `MAINTENANCE` cho người đã đăng nhập không thuộc vai trò hệ thống được miễn (Administrator); trang đăng nhập cũng chặn tương tự.
- **Thông báo** (`/api/notifications`, `/me/notification-preferences`): `IUserNotifier.PublishAsync(type, args, path, actorId)` chọn người nhận theo quyền, loại trừ người thực hiện, tôn trọng tuỳ chọn (loại *bắt buộc* luôn gửi) rồi xếp email qua Hangfire. Câu chữ dựng ở frontend theo `type` + `args` nên đổi ngôn ngữ là đổi luôn thông báo cũ. Loại mới: thêm vào `NotificationTypes`, `NotificationText` (email) và khoá `notifications.types.*` ở frontend. Chuông cập nhật bằng polling 60 giây + khi focus, không push.
- **Tìm nhanh** (`GET /api/search?q=`): lọc theo quyền ở server (người dùng theo phạm vi, vai trò/phòng ban theo `*.view`, trang theo menu, thao tác tĩnh); không tìm trong nhật ký. Ctrl/Cmd+K mở palette.

## Job dọn dẹp hằng ngày
`CleanupJobs` (Hangfire, chạy trong API) xoá nhật ký hoạt động và refresh token cũ theo cấu hình `Jobs:Cleanup` trong `appsettings.json` (ghi đè bằng biến môi trường, ví dụ `Jobs__Cleanup__AuditLogRetentionDays`; job mới sau này thêm thành `Jobs:<Tên>` cạnh đó):
- `Enabled` (mặc định `true`; `false` thì gỡ job), `Cron` (UTC, mặc định `0 3 * * *` = 3 giờ sáng).
- `AuditLogRetentionDays` (365): xoá nhật ký cũ hơn số ngày này; `0` = giữ mãi.
- `RefreshTokenRetentionDays` (30): xoá token sau số ngày này kể từ lúc hết hạn hoặc bị thu hồi; `0` = giữ mãi.
- `NotificationRetentionDays` (90): xoá thông báo cũ hơn số ngày này, đã đọc hay chưa; `0` = giữ mãi.
- `BatchSize` (5000): xoá theo lô để không khoá bảng lâu. Xoá trực tiếp bằng SQL nên không tự sinh nhật ký cho từng dòng; mỗi lần chạy có xoá được dòng nào sẽ ghi một mục nhật ký tổng hợp (người thực hiện `system`).
Job được đăng ký lại mỗi lần API khởi động nên đổi `Cron` chỉ cần khởi động lại; không chạy khi `Hangfire:ServerEnabled=false`.

### Log của API

- `Serilog:ConsoleFormat` trong `appsettings.json` (`Auto` | `Text` | `Json`, ghi đè bằng `Serilog__ConsoleFormat`): `Auto` = chữ có màu, dễ đọc khi `Development` và JSON một dòng ở môi trường khác (để máy thu log đọc).
- Mỗi dòng dạng `giờ mức nguồn TraceId UserId` rồi nội dung ở dòng dưới; mỗi request có đúng một dòng `HTTP GET /đường-dẫn responded 200 in 12 ms` (`/health` chỉ ghi ở mức Debug).
- **Nhật ký hoạt động** (`/admin/audit`) lọc theo người thực hiện (`GET /api/audit-logs/actors`), hành động và khoảng thời gian; mặc định 7 ngày qua.

## Menu, quyền và bản dịch
- **Toàn bộ catalog nằm trong DB** (schema `portal`): `permission_groups`, `permissions`, `menus`, `search_actions`, `notification_templates`. Cột tên/mô tả là JSON nhiều ngôn ngữ `{"vi": "...", "en": "..."}`; thêm ngôn ngữ = thêm khoá vào JSON, không sửa code.
- **Thêm menu, quyền, nhóm quyền, thao tác tìm nhanh hay mẫu thông báo bằng migration** (`dotnet ef migrations add ...` rồi chèn dòng bằng `migrationBuilder.Sql`), xem khối `migrationBuilder.Sql` cuối migration `InitialCreate` làm mẫu. API không tự đồng bộ lúc khởi động, chỉ nạp catalog vào bộ nhớ.
- **Ma trận quyền lấy tên mục từ menu**: mỗi quyền có `MenuKey`; menu không có `Path` chỉ làm tên mục quyền, không hiện ở sidebar. Menu con (`ParentId`) hiện thành nhóm có mục con (Cài đặt chung).
- **Bảng `labels` + `LabelCatalog` cho mọi tên cần dịch không có bảng riêng**: khoá là (`Group`, `Key`), nạp một lần vào bộ nhớ lúc API khởi động (singleton), đọc bằng `labels.Localize(group, key)`. Hiện có hai nhóm cho nhật ký hoạt động: `audit.entity` (`AppUser`) và `audit.field` (`AppUser.PreferredLanguage`); chưa có dòng thì API tách `PreferredLanguage` thành "Preferred language". Thêm nhóm hay dòng mới bằng migration (xem `Labels`); cần dự phòng riêng thì viết thêm extension như `AuditLabelExtensions`.
- Hằng số `Perms` trong code vẫn cần có dòng tương ứng trong `permissions`; test `CatalogDataTests` báo lỗi nếu thiếu.

## Quy ước backend
- **Không throw cho lỗi nghiệp vụ.** Handler trả `BaseResponse`/`BaseResponse<T>` (`response.NotFound(ErrorCode.X); return response;`). Chỉ lỗi bất ngờ mới tới `ExceptionMiddleware`, trả `EXH_ERR_001` + `traceId`, không lộ chi tiết.
- Mọi Command/Query trả `BaseResponse` (có test kiến trúc); validator FluentValidation chạy trong `ValidationBehavior` và trả 400 + `errors[]`, không throw.
- Controller mỏng: `var response = await Mediator.Send(...); return response.BuildObjectResult();`. Mỗi action phải có `[RequirePermission]`, `[Authorize]` hoặc `[AllowAnonymous]` (có test).
- Phong cách tường minh: `if/foreach` luôn có `{ }`; không expression-bodied cho controller/handler.
- Mã lỗi nằm trong `ErrorCode` và phải có bản dịch VI/EN trong `Messages.resx` (test kiểm tra thiếu khoá).
- Phiên: access token 15 phút (chỉ `sub`, `role`, `perm_version`, `jti`, `sid`), refresh token xoay vòng trong cookie `HttpOnly; Secure; SameSite=Strict; Path=/auth`. Quyền đọc từ DB/Redis theo `perm_version` nên đổi quyền có hiệu lực ở request kế tiếp.

## Thêm module nghiệp vụ mới (và quyền của nó)
1. Tạo `Features/<Module>/...` trong `Portal.Application` theo mẫu Command/Query + Handler.
2. Khai báo quyền bằng một `IPermissionProvider` (mã `module.action`, tiêu đề/mô tả VI+EN, `Sensitive`, `Irreversible`, `SupportsScope`):
   ```csharp
   public class LeaveRequestsPermissionProvider : IPermissionProvider
   {
       public PermissionGroupDefinition Group { get; } = new("leave", "Đơn từ", "Requests", "…", "…", "example",
           new[] { new PermissionDefinition("leave.approve_l1", "leave_requests", "Duyệt cấp 1", "Level 1 approval", "…", "…") });
   }
   ```
   (xem `Permissions/AdministrationPermissionProvider.cs`) rồi đăng ký `services.AddSingleton<IPermissionProvider, ...>()` trong `ApplicationRegistration`.
   Trùng mã quyền → API không khởi động. Seeder đồng bộ bảng `permissions` ở mỗi lần khởi động; nhóm quyền mới tự hiện ở màn Vai trò.
3. Mục menu: thêm `IMenuProvider` (đồng bộ vào bảng `menus`, `GET /me/menu` lọc theo quyền).
4. Controller: `[RequirePermission(Perms.X)]` trên từng action; dữ liệu theo phạm vi dùng `UserScope`.
5. Xuất lại OpenAPI rồi sinh client (mục dưới).

## Sinh client API cho frontend
Client TypeScript (`frontend/src/shared/api/generated`) được sinh từ OpenAPI, **không sửa tay**.
```powershell
# API đang chạy với Swagger__Enabled=true
curl http://localhost:5080/openapi/v1.json -o frontend/openapi.json
cd frontend; npm run api:generate
```
Sau mọi thay đổi API (route, body, response) phải chạy lại hai bước trên rồi `npx tsc -b`.

## Triển khai
Xem [docs/deployment.md](docs/deployment.md): Dockerfile (`backend/`, `frontend/`), mẫu compose/proxy (`deploy/`, `frontend/deploy/nginx.conf.template`), bí mật, migration, Redis, OTLP, thêm nhà cung cấp email.

Toàn bộ bảng của portal nằm trong schema PostgreSQL `portal` (kể cả `__EFMigrationsHistory`), Hangfire nằm trong schema `hangfire`; hằng số ở `DatabaseSchema.cs`. Database có thể dùng chung cho service khác, mỗi service một schema riêng.
