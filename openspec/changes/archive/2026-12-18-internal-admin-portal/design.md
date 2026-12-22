## Context

Repo đang trống. Cần dựng từ đầu một trang quản lý nội bộ gồm 2 site trong cùng một SPA: **site quản trị** (sidebar, `/admin/*`) và **site nhân viên** (header ngang, `/` và `/settings`). Design nằm ở canvas "Internal app — core screens" (trang "Màn hình" + trang "UI Kit"); UI Kit chốt trong `ui-kit.css` (token `.kt` / `.kt.dark`, class `ui-*`, font Plus Jakarta Sans/Be Vietnam Pro). Quy tắc của design: chỉ dùng token + class `ui-*`, không inline style (ngoại lệ: % chiều rộng cột/thanh tiến độ), component mới phải vào UI Kit trước.

Backend lấy `D:\Work\Repo\Main\repo_extra\WGD_DotNet\Services\Payment` làm mẫu: 5 project `Api / Application / Domain / Infrastructure / Jobs` + `UnitTests`, dùng project dùng chung `BuildingBlocks` (BaseResponse, ExceptionMiddleware, TraceId, CORS, caching…). Handler MediatR, mỗi handler `try/catch` → `ex.LogError(...)` → `response.InternalServerError()`; controller chỉ `_mediator.Send(...)` rồi `response.BuildObjectResult()`.

## Goals / Non-Goals

**Goals:**
- Chạy được end-to-end: đăng nhập (kể cả 2FA) → xem/mời/khoá người dùng → sửa vai trò & quyền có hiệu lực ngay → xem phiên đăng nhập → đăng xuất.
- Backend bám cấu trúc và phong cách code của Payment; FE bám sát design từng màn/trạng thái đã vẽ.
- Thêm module nghiệp vụ mới = thêm 1 thư mục `Features/<Module>` + 1 `IPermissionProvider`; nhóm quyền tự xuất hiện ở màn Vai trò.

**Non-Goals:**
- Màn Phòng ban (CRUD), màn Nhật ký hoạt động, Bảng điều khiển, Cài đặt chung, Ngôn ngữ & bản dịch (mục nav có sẵn nhưng chưa có màn; route trả 404 trong app cho tới khi có spec).
- SSO/OAuth ngoài, nhà cung cấp email thật (chỉ dựng interface), mobile app, prototype có animation ngoài design.

## Decisions

### D1. Bố cục repo
```
backend/
  Portal.sln
  BuildingBlocks/            # BaseResponse, ExceptionMiddleware, TraceId, Localization, Caching, Validation
  Portal.Domain/             # Entities, Enums, Attributes (AuditIgnore), Common
  Portal.Application/        # Features/<Module>/..., Common/{Behaviors,Interfaces,Extensions}, Constants, Options, Services
  Portal.Infrastructure/     # Persistence (AppDbContext, Configurations, Migrations, Repository, UnitOfWork, Interceptors), Services (Jwt, Email, Totp)
  Portal.Api/                # Controllers (AdminControllers, AuthControllers, MeControllers), Attributes, Middlewares, StartupRegistrations, Program.cs
  Portal.UnitTests/          # xUnit + Testcontainers (PostgreSql, Redis)
frontend/                    # Vite + React + TS
```
`BuildingBlocks` được **copy có chọn lọc** từ WGD (BaseResponse, ExceptionMiddleware, TraceIdMiddleware, Localization/ErrorCode, ConfigurationExtensions, LogError…) vào repo này, không tham chiếu chéo repo. *Thay thế đã loại:* tham chiếu project WGD bằng đường dẫn tuyệt đối — dính chặt hai repo, CI không build được.

### D2. Modular monolith bằng thư mục Features + khai báo quyền
Module = thư mục dưới `Portal.Application/Features/` (`Administration`, `LeaveRequests` (ví dụ)…). Mỗi module có một lớp triển khai `IPermissionProvider { string Module; IReadOnlyList<PermissionGroup> Describe(); }` trả về nhóm → tài nguyên → quyền (`Code`, `NameKey`, `DescriptionKey`, `IsSensitive`, `IsIrreversible`, `SupportsScope`). `PermissionCatalog` gom toàn bộ provider đăng ký qua DI lúc khởi động, **kiểm tra trùng mã** và fail-fast. Mã quyền dạng `<resource>.<action>` (`users.lock`, `roles.edit`, `leave.approve_l1`). Tên/mô tả quyền dùng khoá i18n, không hardcode text. DB chỉ lưu `RolePermission(RoleId, PermissionCode, Scope)`; mã không còn trong catalog bị bỏ qua khi tính quyền và báo cảnh báo log.

### D3. Quy ước lỗi: BaseResponse, không throw
- Handler trả `BaseResponse`/`BaseResponse<T>` và **chủ động** gọi `response.BadRequest(ErrorCode.X)`, `.NotFound(...)`, `.Conflict(...)`, `.Unauthorized(...)`, `.TooManyRequest(...)`; chỉ `catch (Exception)` ngoài cùng để log + `InternalServerError()`. Không `throw` để điều khiển luồng, không dùng exception làm kết quả nghiệp vụ.
- `ValidationBehavior<TRequest,TResponse>` (khác Payment vốn `throw ValidationException`): ràng buộc `TResponse : BaseResponse, new()`; khi FluentValidation lỗi thì **trả về** response `BadRequest` kèm `errors[]` (field + mã lỗi) thay vì ném. Mọi Command/Query phải có response kế thừa `BaseResponse`.
- `ExceptionMiddleware` chỉ bắt lỗi chưa lường trước → 500 cùng envelope, ghi log đầy đủ, **không lộ** `exception.Message` ra client (khác Payment: `_ => exception.Message`).
- Envelope: `{ success, errorMessage, errorMessageCode, data, errors?, traceId }`. `BuildObjectResult()` luôn gắn `traceId` (lấy từ `TraceIdMiddleware`/`Activity`) khi `success=false`; FE hiển thị `traceId` là "Mã sự cố" ở màn 500. 401/403 sinh ra từ pipeline auth (JwtBearer events, `IAuthorizationMiddlewareResultHandler`) cũng ghi cùng envelope.
- *Lệch so với mô tả stack ban đầu:* yêu cầu gốc nói "ProblemDetails chuẩn". Vì người dùng yêu cầu thêm "lỗi trả qua BaseResponse như Payment", ta chọn **một** envelope thống nhất (BaseResponse + `traceId`) thay vì hai dạng. OpenAPI mô tả đúng envelope này. *Đã cân nhắc:* map BaseResponse → `application/problem+json`; bỏ vì FE phải xử lý nhiều hình dạng và lệch hẳn khỏi convention Payment.

### D4. Xác thực
- **Identity**: `AppUser : IdentityUser<Guid>` (thêm `FullName`, `DepartmentId`, `Status`, `PermVersion`, `PreferredLanguage/Theme/Density/TimeZone`, `TwoFactorRequiredBy`…), `AppRole : IdentityRole<Guid>` (thêm `IsSystem`, `Description`, `Tint`). Chỉ dùng `UserManager`/`SignInManager` cho hash, lockout, TOTP (`AuthenticatorTokenProvider`), reset token; **không** dùng cookie auth/endpoint Identity sẵn có. Lockout: 5 lần sai → khoá 15 phút (cấu hình được); `AuthLoginLocked` hiển thị thời điểm mở lại.
- **Access token** (JwtBearer, HS256 khoá từ cấu hình/secret store; ký bằng `Microsoft.IdentityModel`): 15 phút, claim `sub`, `role` (danh sách tên vai trò), `perm_version`, `jti`, `sid` (id phiên). Không nhét quyền.
- **Refresh token**: chuỗi ngẫu nhiên 256-bit, **chỉ lưu SHA-256** trong bảng `RefreshTokens(Id, UserId, FamilyId, TokenHash, ParentId, CreatedAt, ExpiresAt, RememberDevice, UserAgent, DeviceLabel, IpAddress, Location?, LastUsedAt, RevokedAt, RevokedReason, ReplacedById)`. Hạn 7 ngày, "Ghi nhớ thiết bị" → 30 ngày. Mỗi lần `/auth/refresh` **xoay vòng**: thu hồi token cũ (`ReplacedById`), cấp token mới cùng `FamilyId`. Token đã bị thay thế mà bị dùng lại ⇒ thu hồi **toàn bộ `FamilyId`** + ghi log bảo mật. Mỗi `FamilyId` = một dòng "phiên" trên màn Phiên đăng nhập; "Đăng xuất" ở đó = thu hồi family.
- **Cookie**: `refresh_token; HttpOnly; Secure; SameSite=Strict; Path=/auth`. Access token chỉ nằm trong bộ nhớ JS. Nếu FE/API khác site (cấu hình `Cors:CrossSite=true`) thì `SameSite=None` và `/auth/refresh`, `/auth/logout` yêu cầu header chống CSRF (`X-Requested-With: portal` + kiểm tra `Origin`). Dev mặc định cùng site qua proxy của Vite.
- **2FA**: đăng nhập thành công bước 1 với tài khoản có 2FA ⇒ trả `requiresTwoFactor=true` + `challengeToken` (JWT 5 phút, mục đích `2fa`, không dùng được cho API). `/auth/2fa/verify` đổi challenge + mã TOTP lấy cặp token. Bật 2FA: `/me/2fa/setup` (secret + otpauth URI) → `/me/2fa/enable` (xác nhận mã) → trả mã khôi phục dùng một lần. Vai trò có quyền quản trị bắt buộc 2FA trước hạn `TwoFactorRequiredBy`; quá hạn mà chưa bật ⇒ token chỉ vào được site nhân viên (claim `scope=staff`) — chính sách này được kiểm tra ở handler cấp token và `RequirePermission` loại trừ quyền `admin.*`.
- **Rate limiting**: `AddRateLimiter` policy `auth-login` (theo IP + email, vd 10 lần/phút) và `auth-refresh` (theo IP/`sid`), trả 429 theo envelope kèm `Retry-After`.
- *Đã loại:* lưu access token trong localStorage (XSS), IdentityServer/OpenIddict (quá nặng cho một API tự phát token).

### D5. Phân quyền & `perm_version`
- `RequirePermissionAttribute(string code)` → `AuthorizeAttribute` với policy động `perm:<code>`; `PermissionPolicyProvider` (`IAuthorizationPolicyProvider`) tạo policy, `PermissionHandler` kiểm tra `IPermissionService.HasAsync(userId, permVersion, code)`.
- `IPermissionService` cache bằng **Redis** (`IDistributedCache`/StackExchange.Redis qua `BuildingBlocks/Caching/Redis`) khoá `perm:{userId}:{permVersion}` → `{ Codes, ScopeByCode }`; TTL trượt 30 phút. Khi `perm_version` trong token **nhỏ hơn** giá trị hiện tại của user (đọc rẻ từ cache khoá `permver:{userId}`, nạp lại từ DB khi miss) ⇒ vẫn **dùng quyền mới** (tính theo vai trò hiện tại) chứ không tin token; mọi thay đổi vai trò/quyền/trạng thái gọi `IPermissionVersionService.BumpAsync(userIds)` (tăng `AppUser.PermVersion` + xoá cache). Người dùng bị khoá/xoá ⇒ bump + thu hồi mọi refresh token; request tiếp theo nhận 401 và FE chuyển qua refresh/đăng xuất.
- Cache nằm sau `IPermissionCache` cài đặt bằng Redis (mẫu `BuildingBlocks/Caching/Redis` của WGD); `IMemoryCache` chỉ làm lớp L1 ngắn hạn (vài giây) nếu cần giảm tải, không phải nguồn sự thật. Dùng Redis ngay từ đầu nên chạy nhiều instance không bị lệch quyền.
- **Phạm vi dữ liệu** (`Own`, `Department`, `Company`) lưu theo cặp (vai trò, tài nguyên) trong `RolePermission.Scope`; handler dữ liệu nhận `IDataScope` (từ `ICurrentUser`) để thêm điều kiện lọc. Nếu user có nhiều vai trò: lấy phạm vi rộng nhất cho từng quyền.
- `GET /me` → `{ profile, roles, permissions: string[], scopes: {code: scope}, permVersion, twoFactor: {enabled, requiredBy}, preferences }`. FE chỉ dùng cho hiển thị; **server luôn kiểm tra lại**.
- Vai trò hệ thống (`Quản trị viên`, `Nhân viên` mặc định): `IsSystem=true`, không sửa/xoá được; "Quản trị viên" tự có mọi quyền kể cả quyền module mới (không lưu từng dòng), có ràng buộc luôn còn ≥1 quản trị viên hoạt động.

### D6. Dữ liệu & audit
- PostgreSQL + EF Core (Npgsql 10), mỗi entity một `IEntityTypeConfiguration`, migration trong `Portal.Infrastructure/Persistence/Migrations`; tên bảng/cột `snake_case` (`UseSnakeCaseNamingConvention`), thời gian `timestamptz` (UTC), enum lưu string. Repository + `IUnitOfWork` đúng kiểu Payment (`IUnitOfWork.User`, `.Role`, `.RefreshToken`, `.AuditLog`…).
- Bảng chính: `users`(Identity) , `roles`, `user_roles`, `role_permissions`, `departments`, `refresh_tokens`, `invitations`, `audit_logs`, `hangfire.*` (schema riêng).
- `AuditSaveChangesInterceptor : SaveChangesInterceptor` quét `ChangeTracker` trước khi lưu: với entity gắn `IAuditable`, ghi `AuditLog(Id, At, ActorId, ActorName, Action(Create/Update/Delete), EntityType, EntityId, Changes jsonb [{field, old, new}], TraceId, Ip)`; bỏ qua thuộc tính `[AuditIgnore]` (hash mật khẩu, security stamp, token…). Cũng điền `CreatedAt/By`, `UpdatedAt/By` (giống `AuditableEntity` của Payment). Hành động không đi qua EF (đăng nhập, thu hồi phiên) ghi bằng `IAuditWriter` tường minh. Actor lấy từ `ICurrentUser` (HttpContext hoặc "system" cho job).

### D7. Email & job nền (chỉ dựng interface)
Chưa chọn nhà cung cấp nên **không** có MailKit/SMTP trong đợt này. Dựng: `IEmailSender` (`SendAsync(EmailMessage)`, trả `BaseResponse`), `IEmailTemplateRenderer` (mẫu VI/EN theo ngôn ngữ người nhận), và `LoggingEmailSender` làm cài đặt mặc định (ghi log người nhận + loại email, **không** ghi nội dung/token). Hangfire + `Hangfire.PostgreSql`: Hangfire server chạy ngay trong `Portal.Api` (không có service riêng); job `SendInvitationEmailJob`, `SendPasswordResetEmailJob` nhận id (không nhận token thô), retry 5 lần backoff, gọi `IEmailSender`. Khi chọn nhà cung cấp chỉ cần thêm một lớp cài đặt `IEmailSender` và đổi đăng ký DI + mục `Email:*` trong `appsettings.json`. Vì chưa gửi được thật nên ở giai đoạn này liên kết mời/đặt lại mật khẩu chỉ lấy được qua log của `LoggingEmailSender` (ghi rõ cảnh báo, chỉ bật khi `Email:LogLinks=true`). *Chọn Hangfire thay Quartz:* chỉ có job "bắn rồi quên" + retry, dashboard sẵn.

### D2a. Menu & Permission lưu trong DB
Bảng `permissions` (khoá chính = mã quyền; nhóm, tài nguyên, tên/mô tả VI-EN, nhạy cảm, hỗ trợ phạm vi, thứ tự) và bảng `menus` (khoá, cha, nhóm hiển thị, tên VI-EN, icon, đường dẫn, `PermissionCode` null = ai đăng nhập cũng thấy, thứ tự, `IsActive`). Module vẫn khai báo bằng `IPermissionProvider` và `IMenuProvider` (nguồn sự thật nằm trong code, fail-fast khi trùng); `DatabaseSeeder` đồng bộ idempotent vào DB mỗi lần khởi động (quyền bỏ khai báo bị xoá, menu bỏ khai báo bị vô hiệu). `role_permissions.PermissionCode` là khoá ngoại tới `permissions`. `GET /api/permissions` đọc từ bảng `permissions`; `GET /me/menu` trả menu đã lọc theo quyền hiệu lực và đã dịch theo `Accept-Language` để sidebar dựng đúng như design.

### D2b. Phong cách code
Không viết tắt: `if`/`foreach` luôn có `{ }`; handler dùng `response.X(...); return response;` thay vì `return response.X(...)`; action controller luôn là block `{ var response = await Mediator.Send(...); return response.BuildObjectResult(); }`, không dùng expression-bodied cho logic.

### D8a. Swagger, localization, cấu hình
- **Swagger**: Swashbuckle như Payment (`SwaggerRegistration`, `SwaggerGroup` tách nhóm Auth/Me/Admin, khai báo security scheme Bearer, mô tả envelope), kèm `Microsoft.AspNetCore.OpenApi` + Scalar; bật ở mọi môi trường trừ khi `Swagger:Enabled=false`. OpenAPI JSON vẫn là nguồn sinh client FE.
- **Localization backend**: theo `BuildingBlocks/Localization` của Payment: `ErrorCode` enum → khoá, `IAppLocalizer`/`Localize()` đọc `.resx` (`vi` mặc định, `en`), `UseRequestLocalization` chọn ngôn ngữ theo `Accept-Language`, ưu tiên ngôn ngữ đã lưu của người dùng khi đã đăng nhập. `BaseResponse.errorMessage` là bản dịch, `errorMessageCode` là mã ổn định; validator FluentValidation dùng cùng cơ chế; tên/mô tả quyền trả cả khoá i18n lẫn bản dịch backend. Mọi mã lỗi mới bắt buộc có đủ VI + EN (test kiểm tra không thiếu khoá).
- **Cấu hình**: chỉ một `appsettings.json` cho mỗi project (Api, Jobs), **không** có `appsettings.Development/Local.json`. Khác biệt theo môi trường dùng biến môi trường (`Section__Key`) hoặc user-secrets/secret store; `appsettings.json` chứa giá trị mặc định chạy được với `docker-compose` (PostgreSQL, Redis) và để trống các secret (`Jwt:Key`, mật khẩu DB, `Seed:AdminPassword`) — thiếu secret thì fail-fast khi khởi động. Cấu hình đọc qua Options pattern (`AppOptions`, `JwtOptions`, `RedisOptions`, `EmailOptions`…).

### D8. Quan sát
Serilog (console JSON + file/Seq tuỳ cấu hình) với enricher `TraceId`, `UserId`; OpenTelemetry (ASP.NET Core, HttpClient, EF Core/Npgsql, Hangfire) xuất OTLP. Che dữ liệu nhạy cảm (`password`, `token`, `code`) trong log request, theo `LoggingMaskBehavior` của Payment.

### D9. Frontend
- **Stack**: Vite + React 19 + TS strict; **TanStack Router** (file-based, type-safe, `beforeLoad` làm guard) — chọn thay React Router vì guard theo route + search-param type-safe cho bảng lọc; TanStack Query; **fetch** tự bọc (nhẹ, dễ kiểm soát single-flight refresh) thay axios; **orval** sinh client + hook Query/DTO từ OpenAPI của backend, dùng `mutator` tuỳ biến chính là HTTP client trên; React Hook Form + Zod (schema form; có thể sinh một phần từ OpenAPI); TanStack Table; Radix Primitives (Dialog, DropdownMenu, Tooltip, Popover, Select khi cần) gắn class `ui-*`; i18next (+ `i18next-browser-languagedetector`); Vitest + Testing Library; Playwright; ESLint + Prettier.
- **Cấu trúc**: `src/{app (router, providers), features/{auth,users,roles,settings,me}, shared/{api, ui, i18n, lib, styles}}`. `shared/ui` chứa component UI Kit (Button, Input, Field, Select, Checkbox, Switch, Badge, Tag, Avatar, Seg, Card, Table, Alert, Toast, Dialog, Menu, Tooltip, Pager, EmptyState, Skeleton, Progress, OtpInput, BulkBar, SaveBar, PermGroup…). `ui-kit.css` đặt nguyên văn trong `shared/styles/ui-kit.css` (nguồn: asset `e017845aac6c7c0c1062c760a960abff` của canvas design), import 1 lần; **không** Tailwind/MUI; thêm style mới chỉ khi UI Kit chưa có và phải bổ sung vào kit + trang kit trước.
- **Bám sát design là bắt buộc**: màn nào cũng phải khớp bảng design tương ứng (cả sáng/tối); không tự đổi bố cục, chữ, icon, màu, khoảng cách. Thiếu trạng thái hoặc mâu thuẫn → hỏi người dùng, không tự thiết kế. Mỗi màn có bước đối chiếu trực quan (chụp 1440 px so với canvas) trước khi đánh dấu xong; có thể dùng thêm snapshot/visual regression của Playwright để giữ khớp.
- **Theme**: class `kt ui` ở thẻ gốc `<html>`/`#root`; bản tối thêm `dark`; lựa chọn Sáng/Tối/Theo hệ thống lưu `localStorage` + đồng bộ `/me/preferences`. Font Plus Jakarta Sans + Be Vietnam Pro.
- **HTTP client**: giữ access token trong bộ nhớ (module-level store); `credentials: 'include'`. Gặp 401 → `refreshOnce()` (promise dùng chung, hàng đợi request chờ) → thử lại request tối đa 1 lần; refresh lỗi → phát sự kiện `session-expired` mở hộp thoại "Phiên đăng nhập đã hết hạn" (design `ErrSession`) và chặn mọi request tiếp theo tới khi đăng nhập lại. Khi tải trang lần đầu: gọi `/auth/refresh` (cookie) để khôi phục phiên trước khi render route bảo vệ.
- **Guard route**: mỗi route khai báo `permission?: string | string[]`; `beforeLoad` chờ `/me`, thiếu quyền → render `ErrForbidden` **tại URL đó** (không redirect), chưa đăng nhập → `/login?redirect=…`. Route không tồn tại → 404 (admin dùng `ErrNotFound` có sidebar, staff dùng `ErrStaffNotFound`). Nav ẩn mục theo `permissions`; nút hành động ẩn/disable theo `permissions`.
- **Lỗi**: `ErrorBoundary` cấp app → `ErrServer` hiển thị `traceId` từ envelope lỗi (hoặc mã tự sinh khi lỗi phía client); cờ bảo trì (`503` + `errorMessageCode=MAINTENANCE`) → `ErrMaintenance`.
- **Bảng người dùng**: phân trang/lọc/sắp xếp **phía server**, trạng thái lọc nằm trong search params URL; chọn nhiều dòng giữ qua trang, "Chọn cả N" gửi bộ lọc thay vì danh sách id.
- **Màn Vai trò**: trạng thái nháp cục bộ (diff theo mã quyền) → `SaveBar` "có thay đổi chưa lưu" + cảnh báo rời trang; lưu bằng 1 request `PUT /roles/{id}/permissions`; vai trò hệ thống chỉ đọc (`is-locked`).
- **i18n**: namespace theo feature (`common`, `auth`, `users`, `roles`, `settings`, `errors`, `permissions`); tên/mô tả quyền lấy từ khoá i18n do backend trả (`nameKey`) với bản dịch ở FE; mã lỗi `errorMessageCode` map sang `errors:*`.

### D10. Kiểm thử
Backend: unit test handler (mock repository) cho nhánh lỗi/thành công; test tích hợp bằng `WebApplicationFactory` + **Testcontainers PostgreSQL + Redis** (migration thật) cho auth (lockout, rotation, reuse detection), `perm_version`, audit interceptor, rate limit. FE: Vitest cho http client (single-flight refresh), guard, form schema; Playwright cho luồng đăng nhập (+2FA), phân quyền (đổi quyền → mất nút/403), đăng xuất, hết phiên.

## Risks / Trade-offs

- [Lệch yêu cầu "ProblemDetails"] → Thống nhất envelope BaseResponse + `traceId` (D3); ghi rõ để người dùng xác nhận; nếu cần ProblemDetails thật, chỉ đổi `BuildObjectResult` + middleware, không đụng handler.
- [Cache quyền sai sau khi đổi vai trò] → mọi đường ghi vai trò/quyền đều đi qua `BumpAsync`; test tích hợp "đổi quyền → request kế tiếp bị 403 ngay"; TTL ngắn làm lưới an toàn.
- [Redis là phụ thuộc mới] → `PermVersion` nằm trong DB và được đọc lại khi cache miss; đã dùng Redis cho cache quyền; nếu Redis sập thì `IPermissionCache` fallback đọc DB (chậm hơn nhưng vẫn đúng) và log cảnh báo.
- [Cookie SameSite khi khác site] → mặc định cùng site; cấu hình khác site bật `SameSite=None` + CSRF header + kiểm tra Origin; có test cho cả hai chế độ.
- [Dùng lại refresh token hợp lệ do race hai tab] → cho phép "grace window" ngắn (vd 10 giây) cho token vừa bị thay thế trả lại **cùng** cặp token kế tiếp thay vì coi là tái sử dụng; ngoài cửa sổ đó thì thu hồi family. Cần chốt giá trị (Open Question).
- [Bản `ui-kit.css` ở asset của canvas có thể đổi] → chép vào repo kèm ghi nguồn/phiên bản; mọi thay đổi đi qua kit.
- [Khối lượng màn hình lớn] → làm theo thứ tự: UI Kit → khung/auth → admin (users → roles) → settings; mỗi chặng demo được.
- [Phiên bản gói: `Npgsql.EntityFrameworkCore.PostgreSQL` 10 còn rc ở Payment] → dùng bản ổn định mới nhất tại thời điểm dựng; khoá version trong `Directory.Packages.props`.

## Migration Plan

Dự án mới, không có dữ liệu cũ. Triển khai: (1) `dotnet ef database update` (hoặc cờ `Database:MigrateOnStartup`); (2) seeder idempotent tạo vai trò hệ thống, phòng ban mẫu và tài khoản quản trị đầu tiên từ cấu hình (`Seed:AdminEmail`, mật khẩu một lần buộc đổi) ; (3) deploy `Portal.Api` + static FE (reverse proxy cùng origin: `/` → SPA, `/api` & `/auth` → API). Rollback: migration có `Down`; FE là static nên rollback bằng bản trước.

## Open Questions

- Tên sản phẩm / tên công ty / logo thật (design dùng placeholder `[Tên công ty]`); tên project hiện đặt tạm là `Portal`.
- Hạn bắt buộc 2FA cho vai trò quản trị: cấu hình theo ngày cố định hay "N ngày sau khi được gán vai trò"? (design có "trước 20/12/2026").
- Grace window khi xoay vòng refresh token (đề xuất 10 giây) và thời gian/ngưỡng khoá (đề xuất 5 lần / 15 phút).
- Nhà cung cấp email (chưa chọn; cho tới lúc đó email chỉ được ghi log) và nơi chứa secret (user-secrets/Key Vault) ở môi trường thật.
- Có cần cho phép đăng nhập đồng thời nhiều thiết bị không giới hạn (đề xuất: có, hiển thị ở Phiên đăng nhập)?
