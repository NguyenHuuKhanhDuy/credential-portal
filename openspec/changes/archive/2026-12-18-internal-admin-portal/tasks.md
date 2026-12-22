## 1. Khởi tạo repo & công cụ

- [x] 1.1 Tạo `backend/Portal.sln`, `Directory.Build.props` (net10.0, nullable, implicit usings), `Directory.Packages.props` (khoá version), `.editorconfig`
- [x] 1.2 Tạo `frontend/` bằng Vite (React + TS), bật `strict`, cấu hình ESLint, Prettier, Vitest, Playwright, alias `@/`
- [x] 1.3 Tạo `docker-compose.dev.yml` (PostgreSQL, Redis, OTLP collector tuỳ chọn) và `README.md` hướng dẫn chạy
- [x] 1.4 Cấu hình proxy dev của Vite (`/api`, `/auth` → API) để FE/API cùng origin; tạo `.env.example` cho cả hai phía

## 2. UI Kit (làm trước, theo trang "UI Kit" của design)

- [x] 2.1 Lấy `ui-kit.css` từ asset `e017845aac6c7c0c1062c760a960abff` của canvas design, đặt vào `frontend/src/shared/styles/ui-kit.css` kèm ghi chú nguồn/phiên bản; nạp font Plus Jakarta Sans + Be Vietnam Pro
- [x] 2.2 Dựng provider theme: class `kt ui` ở thẻ gốc, thêm `dark`, chế độ Sáng/Tối/Theo hệ thống, lưu `localStorage`
- [x] 2.3 Component nền tảng: Button (variant/size/icon/loading), Field + Label + Help, Input/Textarea/Select (`ui-input-wrap`), Checkbox (mixed), Radio, Switch, Badge, Tag, Avatar (+group/pending)
- [x] 2.4 Component dữ liệu & phản hồi: Segmented, Card, Table (compact/wide/selected), Pager + PagerBar, Alert, Toast (provider + hàng đợi), EmptyState, Skeleton, Progress, Kbd
- [x] 2.5 Component Radix không style: Dialog (`ui-overlay`/`ui-dialog`), DropdownMenu (`ui-menu`), Tooltip, Popover; kiểm tra focus trap, Esc, trả focus
- [x] 2.6 Component khung: Sidebar (mở/thu gọn + tooltip), Nav item, Topbar + Breadcrumb, Header + TopNav (site nhân viên), UserChip, Page/PageHead/Toolbar, Split layout, SettingsLayout
- [x] 2.7 Component nghiệp vụ dùng lại: OtpInput, BulkBar, SaveBar, PermGroup/PermResource/Perm, RoleItem, DeviceItem, Option/OptionCard, ThemeThumb, ErrorPage
- [x] 2.8 Trang `/_kit` (chỉ dev/staging) với các phần Nền tảng, Control & ma trận trạng thái, Điều hướng/bố cục/phản hồi, Quy tắc trạng thái & bản tối, Dựng màn; nút đổi sáng/tối
- [x] 2.9 Đối chiếu từng component với trang kit của design (so ảnh/DOM), sửa lệch; thêm lint rule chặn Tailwind/MUI và style inline ngoài danh sách ngoại lệ
- [x] 2.10 Test Vitest + Testing Library cho Dialog, Checkbox mixed, OtpInput (tự chuyển ô, dán), Table selection

## 3. Backend — nền tảng (theo Payment)

- [x] 3.1 Tạo các project `BuildingBlocks`, `Portal.Domain`, `Portal.Application`, `Portal.Infrastructure`, `Portal.Api`, `Portal.UnitTests` và quan hệ tham chiếu đúng spec
- [x] 3.2 Chép/điều chỉnh từ WGD vào `BuildingBlocks`: `BaseResponse`/`BaseResponse<T>`/`BasePagingResponse<T>`, `BuildObjectResult` (thêm `errors`, `traceId`), `TraceIdMiddleware`, `ErrorCode` + localization, `ConfigurationExtensions`, `LogError`, `CorsRegistration`, `CustomLogging`
- [x] 3.3 Viết `ExceptionMiddleware` mới: envelope chuẩn + `traceId`, không lộ nội dung exception; handler 401/403 của auth pipeline dùng cùng envelope
- [x] 3.4 Viết `ValidationBehavior` trả `BadRequest` + `errors[]` (không throw), đăng ký FluentValidation validators theo assembly; thêm `LoggingMaskBehavior`
- [x] 3.5 `Program.cs` + `StartupRegistrations` (Controllers, Cors, RateLimiter `auth-login`/`auth-refresh`, Swagger (Swashbuckle, nhóm Auth/Me/Admin, Bearer) + OpenAPI + Scalar, TraceId, Localization, Redis, Health) theo mẫu Payment
- [x] 3.5a `appsettings.json` duy nhất cho Api và Jobs (không Development/Local), Options (`AppOptions`, `JwtOptions`, `RedisOptions`, `EmailOptions`, `SeedOptions`), fail-fast khi thiếu secret
- [x] 3.5b Localization backend: `.resx` VI/EN, `ErrorCode` + `Localize()`, `UseRequestLocalization` (`Accept-Language` / ngôn ngữ đã lưu), dịch thông điệp FluentValidation, test không thiếu khoá
- [x] 3.5c Redis: `BuildingBlocks/Caching/Redis` (StackExchange.Redis), `RedisOptions`, health check, fallback khi Redis lỗi
- [x] 3.5d Phong cách code tường minh: block `{ }` cho mọi `if`/`foreach`, handler `response.X(); return response;`, controller `var response = await Mediator.Send(...); return response.BuildObjectResult();` (design D2b)
- [x] 3.6 Serilog + OpenTelemetry (ASP.NET Core, HttpClient, EF Core/Npgsql) và enricher `TraceId`/`UserId`
- [x] 3.7 Test kiến trúc: mọi action của controller quản trị có `RequirePermission`/`Authorize`; mọi Command/Query response kế thừa `BaseResponse`

## 4. Backend — domain, persistence, audit

- [x] 4.1 Entities & enums: `AppUser`, `AppRole`, `UserRole`, `RolePermission`, `Department`, `RefreshToken`, `Invitation`, `AuditLog`, `UserStatus`, `PermissionScope`; `AuditableEntity` + `[AuditIgnore]`
- [x] 4.1a Bảng `permissions` và `menus` (+ `IMenuProvider`, đồng bộ idempotent trong seeder, `GET /me/menu`, `GET /api/permissions` đọc từ DB); `role_permissions` có khoá ngoại tới `permissions`
- [x] 4.2 `AppDbContext` (Identity `Guid`), `IEntityTypeConfiguration` cho từng entity, snake_case, `timestamptz`, chỉ mục (email, `token_hash`, `family_id`, `audit_logs(entity_type, entity_id, at)`)
- [x] 4.3 Repository + `IUnitOfWork` (`User`, `Role`, `RefreshToken`, `Invitation`, `AuditLog`, `Department`) theo mẫu Payment
- [x] 4.4 `AuditSaveChangesInterceptor` (+ điền CreatedAt/By, UpdatedAt/By), `ICurrentUser`, `IAuditWriter`
- [x] 4.5 Migration khởi tạo + seeder idempotent (vai trò hệ thống, phòng ban mẫu, quản trị viên đầu tiên từ `Seed:*`)
- [x] 4.6 Test tích hợp interceptor bằng Testcontainers PostgreSQL + Redis (ghi diff, bỏ `[AuditIgnore]`, rollback không để lại audit)

## 5. Backend — xác thực

- [x] 5.1 Cấu hình Identity (`UserManager`, `SignInManager`, lockout 5 lần/15 phút, chính sách mật khẩu, TOTP provider), không dùng cookie auth của Identity
- [x] 5.2 `IJwtTokenService`: phát access token 15 phút (`sub`, `role`, `perm_version`, `jti`, `sid`), cấu hình `JwtBearer` + `ClockSkew`
- [x] 5.3 `IRefreshTokenService`: sinh token 256-bit, lưu SHA-256, thiết bị/IP/UA, hạn 7/30 ngày, xoay vòng, `FamilyId`, ân hạn 10 giây, phát hiện dùng lại → thu hồi family + audit
- [x] 5.4 Features/Auth: `Login`, `VerifyTwoFactor`, `Refresh`, `Logout`, `ForgotPassword`, `ResetPassword`, `AcceptInvitation` (Command + Handler + Response + Validator, lỗi qua BaseResponse)
- [x] 5.5 `AuthController`: cookie `refresh_token` (`HttpOnly; Secure; SameSite=Strict; Path=/auth`), chế độ khác site (`SameSite=None` + header chống CSRF + kiểm tra Origin), rate limit policy
- [x] 5.6 Features/Me: `GetMe`, `UpdatePreferences`, `SetupTwoFactor`, `EnableTwoFactor`, `DisableTwoFactor`, `RegenerateRecoveryCodes`, `GetSessions`, `RevokeSession`
- [x] 5.7 Chính sách 2FA bắt buộc cho vai trò quản trị (hạn `TwoFactorRequiredBy`, claim `scope=staff` khi quá hạn)
- [x] 5.8 Test tích hợp: đăng nhập, lockout, 2FA, rotation, reuse detection, hai tab trong ân hạn, logout, thu hồi phiên, rate limit 429

## 6. Backend — phân quyền

- [x] 6.1 `IPermissionProvider`, `PermissionGroup/Resource/Definition`, `PermissionCatalog` (kiểm tra trùng mã, fail-fast), mã quyền hằng số theo module
- [x] 6.2 Provider cho module `Administration` (users, roles, departments, audit) và module ví dụ `LeaveRequests` đúng nội dung màn Vai trò của design
- [x] 6.3 `RequirePermissionAttribute`, `PermissionPolicyProvider`, `PermissionHandler`, `IAuthorizationMiddlewareResultHandler` (403 theo envelope)
- [x] 6.4 `IPermissionService` + `IPermissionCache` (Redis theo `userId+perm_version`, fallback đọc DB khi Redis lỗi), `IPermissionVersionService.BumpAsync`, `IDataScope` từ `ICurrentUser`
- [x] 6.5 Vai trò "Quản trị viên" tự có toàn quyền; ràng buộc luôn còn ≥1 quản trị viên hoạt động
- [x] 6.6 Test: gỡ quyền có hiệu lực ngay ở request kế tiếp, nhiều vai trò lấy phạm vi rộng nhất, endpoint thiếu quyền → 403

## 7. Backend — nghiệp vụ quản trị, email, job

- [x] 7.1 Features/Administration/Roles: `GetRoles`, `GetRole`, `GetPermissionCatalog`, `CreateRole`, `DuplicateRole`, `UpdateRole`, `DeleteRole`, `UpdateRolePermissions`, `GetRoleMembers`, `GetRoleHistory`
- [x] 7.2 Features/Administration/Users: `GetUsers` (lọc/sắp xếp/phân trang/phạm vi), `InviteUser`, `ResendInvitation`, `UpdateUser`, `AssignRoles`, `LockUser`, `UnlockUser`, `ResetCredentials`, `BulkUserAction`, `ExportUsers` (CSV UTF-8 BOM)
- [x] 7.3 `GetDepartments`, `GetAuditLogs` (lọc, phân trang, `audit.view`)
- [x] 7.4 `AdminControllers` mỏng (`IMediator.Send` → `BuildObjectResult`), `ProducesResponseType`, nhóm Swagger/OpenAPI
- [x] 7.5 `IEmailSender` + `IEmailTemplateRenderer` + `LoggingEmailSender` mặc định (không MailKit/SMTP), mẫu email VI/EN (mời, đặt lại mật khẩu), `Email:*` và `Email:LogLinks`
- [x] 7.6 Hangfire (PostgreSQL storage): Hangfire server chạy ngay trong `Portal.Api` (enqueue + worker); `SendInvitationEmailJob`, `SendPasswordResetEmailJob` (retry 5 lần, không để token trong tham số, gọi `IEmailSender`)
- [x] 7.7 Test handler (mock repository) cho nhánh thành công/lỗi + test tích hợp: mời → job gọi `IEmailSender` giả, khoá thu hồi phiên, bulk từng phần, export, `LAST_ADMIN`, `SELF_LOCKOUT`

## 8. Frontend — nền tảng

- [x] 8.1 Xuất `openapi.json` từ backend, cấu hình orval (`api:generate`) với mutator là HTTP client chung; commit thư mục sinh ra, cấm sửa tay
- [x] 8.2 HTTP client: access token trong bộ nhớ, `credentials: include`, envelope parser (`ApiError` có `code`, `traceId`, `errors`), single-flight `refreshOnce()`, thử lại 1 lần, sự kiện `session-expired`, xử lý 503 `MAINTENANCE`
- [x] 8.3 Auth store + `useMe()` (TanStack Query), khôi phục phiên khi tải trang (`/auth/refresh` → `/me`), đăng xuất (`/auth/logout` rồi xoá token)
- [x] 8.4 TanStack Router: route tree (`/login`, `/login/2fa`, `/forgot-password`, `/reset-password`, `/accept-invite`, `/admin/*`, `/settings`, `/`), `beforeLoad` guard quyền, redirect có `redirect`, 403 tại chỗ, 404 theo site
- [x] 8.5 i18next VI/EN (namespaces), map `errorMessageCode` → `errors:*`, `Intl` format theo ngôn ngữ/múi giờ, `LanguageSwitch`
- [x] 8.6 App shell admin (Sidebar mở/thu gọn + `Ctrl+B` + nhớ trạng thái, Topbar, nav ẩn theo quyền) và shell staff (Header + TopNav)
- [x] 8.7 Màn lỗi: `ErrNotFound`, `ErrForbidden`, `ErrStaffNotFound`, `ErrServer` (Mã sự cố + sao chép), `ErrSession` (dialog), `ErrMaintenance`, `ErrorBoundary`
- [x] 8.8a Quy tắc làm FE: mọi màn buộc phải đúng design (đối chiếu canvas từng bảng, sáng + tối); thiếu/mâu thuẫn thì hỏi người dùng, không tự thiết kế
- [x] 8.8 Test Vitest: single-flight refresh (5 request song song → 1 refresh), guard quyền, envelope parser; Playwright khung: đăng nhập → thấy nav đúng quyền

## 9. Frontend — màn Auth

- [x] 9.1 `/login` dựng đúng bố cục tách đôi của design + 3 trạng thái (mặc định, sai mật khẩu, tạm khoá có đếm giờ), RHF + Zod, "Ghi nhớ thiết bị", hiện/ẩn mật khẩu
- [x] 9.2 `/login/2fa` với `OtpInput` (dán, tự gửi, mã khôi phục, lỗi), bảo vệ truy cập thiếu `challengeToken`
- [x] 9.3 `/forgot-password` + màn "Đã gửi email" (gửi lại sau thời gian chờ), `/reset-password`, `/accept-invite`
- [x] 9.4 Đối chiếu từng màn/trạng thái với design (so ảnh) cho sáng + tối, VI + EN
- [x] 9.5 Playwright: đăng nhập thành công, sai mật khẩu, 2FA, quên mật khẩu (lấy liên kết từ log khi `Email:LogLinks=true`), redirect sau đăng nhập

## 10. Frontend — màn Quản trị

- [x] 10.1 `/admin/users`: bảng TanStack Table (server-side), bộ lọc trong search params, skeleton/lỗi/empty (chưa có dữ liệu, lọc không ra), phân trang, "Hiển thị a–b trên N"
- [x] 10.2 Chọn nhiều dòng (mixed, giữ qua trang), `BulkBar`, "Chọn cả N" theo bộ lọc, Dialog xác nhận, kết quả từng phần
- [x] 10.3 Dialog mời người dùng, menu thao tác hàng (đổi vai trò, gửi lại lời mời, khoá/mở khoá, reset mật khẩu & 2FA), xuất CSV
- [x] 10.4 `/admin/roles` + `/admin/roles/$roleId`: cột danh sách (tạo mới, nhân bản, đổi tên/xoá), tab Quyền hạn / Thành viên / Lịch sử
- [x] 10.5 Ma trận quyền từ catalog: nhóm thu/mở, tiến độ, chọn tất cả (mixed), phạm vi dữ liệu, badge Nhạy cảm/Không hoàn tác, tìm quyền (bỏ dấu), "Chỉ quyền đã cấp"
- [x] 10.6 Diff nháp + `SaveBar` + `is-changed` + chặn rời trang + lưu `PUT /roles/{id}/permissions` + xử lý `SELF_LOCKOUT`; vai trò hệ thống chỉ đọc (`is-locked`)
- [x] 10.7 Đối chiếu từng màn/trạng thái với design (Người dùng ×3, Vai trò ×3, Điều hướng ×3) ở sáng + tối
- [x] 10.8 Playwright: phân quyền — gỡ `users.lock` của vai trò → người đó mất nút khoá và nhận 403 khi gọi trực tiếp; mở URL thiếu quyền → 403

## 11. Frontend — Cài đặt cá nhân

- [x] 11.1 `/settings` (shell staff): menu trái + khối Giao diện (Chủ đề với thumbnail, Mật độ), Ngôn ngữ & khu vực (ngôn ngữ, múi giờ, định dạng, xem trước), lưu qua `/me/preferences`
- [x] 11.2 Khối Bảo mật: trạng thái 2FA, alert hạn chót, luồng bật 2FA (QR/secret → mã → mã khôi phục), tắt/tạo lại mã
- [x] 11.3 Danh sách Phiên đăng nhập (thẻ thiết bị, "Phiên này", đăng xuất thiết bị khác có xác nhận)
- [x] 11.4 Đối chiếu với design (Cài đặt mặc định, Chưa bật 2FA) ở sáng + tối

## 12. Hoàn thiện & bàn giao

- [x] 12.0 Playwright visual snapshot (1440 px, sáng + tối) cho mọi màn/trạng thái đã vẽ, so với ảnh chuẩn lấy từ design; rà soát cuối cùng không còn chênh lệch chưa được chấp thuận

- [x] 12.1 Playwright luồng đầy đủ: đăng nhập → mời người dùng → nhận lời mời → phân quyền → đăng xuất / hết phiên
- [x] 12.2 Rà soát bảo mật: cookie flags, CORS, rate limit, không lộ token/exception trong log và phản hồi, header bảo mật (CSP cho SPA)
- [x] 12.3 Dockerfile cho `Portal.Api` và FE static + cấu hình reverse proxy mẫu; tài liệu triển khai (migration, seed, secret qua biến môi trường, Redis, OTLP, cách thêm nhà cung cấp email)
- [x] 12.4 Cập nhật README: cấu trúc, cách thêm module mới + `IPermissionProvider`, quy ước BaseResponse/không throw, cách sinh client API
