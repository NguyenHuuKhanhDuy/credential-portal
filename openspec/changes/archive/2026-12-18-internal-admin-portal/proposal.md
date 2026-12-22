## Why

Công ty chưa có trang nội bộ để quản lý tài khoản, vai trò và phân quyền; đây là nền tảng mà mọi module nghiệp vụ sau này (Đơn từ…) sẽ cắm vào. Design các màn cốt lõi (đăng nhập, 2FA, quên mật khẩu, lỗi hệ thống, Người dùng, Vai trò & phân quyền, Cài đặt cá nhân) và bộ UI Kit (`ui-kit.css`) đã vẽ xong, nên cần chốt kiến trúc và dựng bản đầu tiên chạy được cả backend lẫn frontend.

## What Changes

- Dựng mới solution **ASP.NET Core Web API (.NET 10)** theo cấu trúc của `WGD_DotNet/Services/Payment` (`Api / Application / Domain / Infrastructure / Jobs / UnitTests` + `BuildingBlocks`), MediatR + `Features/<Module>/<Tính năng>/{Commands|Queries}/<Tên>/{Command|Query, Handler, Response}`, EF Core + PostgreSQL, **modular monolith** (mỗi module tự khai báo quyền).
- Quy ước xử lý lỗi giống Payment: handler **chủ động trả lỗi qua `BaseResponse`** (không `throw`); `ExceptionMiddleware` chỉ là lưới an toàn cho lỗi không lường trước. Mọi phản hồi lỗi mang `traceId` (hiển thị là "Mã sự cố" ở màn 500).
- Xác thực: ASP.NET Core Identity (hash, khoá tạm, TOTP 2FA, token đặt lại mật khẩu) + JWT access token ngắn hạn (`sub`, vai trò, `perm_version`) + refresh token xoay vòng lưu hash trong DB, gửi bằng cookie HttpOnly; phát hiện dùng lại token cũ thì thu hồi cả chuỗi. Bảng refresh token chính là dữ liệu màn "Phiên đăng nhập".
- Phân quyền: catalog quyền do từng module khai báo, `[RequirePermission("users.lock")]`, cache bộ quyền theo `userId + perm_version`, `GET /me` trả hồ sơ + mã quyền, phạm vi dữ liệu (của bản thân / phòng ban / toàn công ty).
- Quản lý Người dùng (danh sách, lọc, mời, gửi lại lời mời, khoá/mở khoá, đổi vai trò, xuất CSV, thao tác hàng loạt) và Vai trò (tạo, nhân bản, sửa quyền, thành viên, lịch sử; vai trò hệ thống bất biến).
- Nhật ký hoạt động tự động bằng `SaveChangesInterceptor`; Serilog + OpenTelemetry; Rate Limiting cho `/auth/login`, `/auth/refresh`; Swagger (Swashbuckle, như Payment) + OpenAPI/Scalar; **localization phía backend** (thông điệp lỗi VI/EN theo `Accept-Language`); **Redis** làm cache (bộ quyền, `perm_version`); cấu hình chỉ trong `appsettings.json` (không tách Development/Local); test xUnit + Testcontainers (PostgreSQL + Redis thật).
- Email mời / đặt lại mật khẩu: **chỉ dựng interface `IEmailSender` + job nền Hangfire**, chưa chọn nhà cung cấp; dùng bản cài đặt tạm ghi log cho tới khi chọn xong (không có MailKit/SMTP trong đợt này).
- Dựng mới **SPA React + TypeScript (Vite)**: trước hết là bộ **UI Kit** (port `ui-kit.css` + component React bọc class `ui-*`, kèm trang xem kit), sau đó app shell (sidebar thu gọn, topbar, dark mode, VI/EN), router có guard quyền theo route (403/404), HTTP client tự refresh 401 một lần + hộp thoại "Phiên đăng nhập đã hết hạn", client API sinh từ OpenAPI.
- Dựng các màn theo design, **bám sát design**: Auth (đăng nhập + 3 trạng thái, 2FA, quên mật khẩu + đã gửi), Lỗi (404 admin, 403, 404 staff, 500, hết phiên, bảo trì), Người dùng (có dữ liệu / đã chọn nhiều dòng / lọc không ra), Vai trò (mặc định / chưa lưu / hệ thống), Cài đặt cá nhân (mặc định / chưa bật 2FA), điều hướng (mở rộng / thu gọn / hover).

## Capabilities

### New Capabilities
- `backend-foundation`: khung solution, quy ước `BaseResponse`/không throw, ExceptionMiddleware, FluentValidation, traceId, CORS, rate limiting, OpenAPI/Scalar, logging/tracing, cấu hình, migration.
- `authentication`: đăng nhập, khoá tạm, 2FA TOTP, quên/đặt lại mật khẩu, access + refresh token xoay vòng, cookie refresh, đăng xuất, quản lý phiên đăng nhập.
- `authorization`: catalog quyền theo module, `RequirePermission`, `perm_version` + cache, `GET /me`, phạm vi dữ liệu.
- `role-management`: CRUD vai trò, gán quyền + phạm vi, thành viên, lịch sử, vai trò hệ thống.
- `user-management`: danh sách/lọc/phân trang, mời & nhận lời mời, khoá/mở khoá, đổi vai trò, reset mật khẩu/2FA, xuất CSV, thao tác hàng loạt, phòng ban (đọc).
- `audit-logging`: ghi tự động ai sửa gì lúc nào, truy vấn lịch sử theo thực thể.
- `email-delivery`: interface gửi email + job nền Hangfire cho email mời và đặt lại mật khẩu; chưa gắn nhà cung cấp thật.
- `ui-kit`: `ui-kit.css`, token sáng/tối, component React không style riêng (Radix Primitives), trang xem kit.
- `frontend-foundation`: Vite SPA, router + guard quyền, TanStack Query, HTTP client + refresh interceptor, client API sinh từ OpenAPI, i18n VI/EN, theme, app shell & điều hướng, màn lỗi toàn cục.
- `frontend-auth-screens`: Đăng nhập, 2FA, quên mật khẩu, nhận lời mời / đặt mật khẩu.
- `frontend-admin-screens`: màn Người dùng và Vai trò & phân quyền.
- `frontend-account-settings`: Cài đặt cá nhân (giao diện, ngôn ngữ, múi giờ, 2FA, phiên đăng nhập) ở site nhân viên.

### Modified Capabilities
<!-- Chưa có spec nào trong openspec/specs/ -->

## Impact

- Repo hiện trống: thêm `backend/` (solution .NET) và `frontend/` (Vite). Không động tới repo `WGD_DotNet` (chỉ tham chiếu cấu trúc và quy ước).
- Hạ tầng cần có: PostgreSQL, Redis, OTLP collector (tuỳ chọn). Nhà cung cấp email: chưa chọn.
- Gói chính: ASP.NET Core Identity, JwtBearer, EF Core + Npgsql, MediatR, FluentValidation, Hangfire (+ PostgreSQL storage), StackExchange.Redis, Swashbuckle, Serilog, OpenTelemetry, Scalar, xUnit, Testcontainers; React, Vite, TanStack Router/Query/Table, React Hook Form, Zod, Radix Primitives, i18next, orval, Vitest, Playwright.
- **Ngoài phạm vi (non-goals)**: màn Phòng ban (chỉ có danh sách đọc để chọn/lọc), Nhật ký hoạt động (chỉ backend + tab "Lịch sử" của vai trò), Bảng điều khiển, Cài đặt chung, Ngôn ngữ & bản dịch, module Đơn từ thật (chỉ dùng làm ví dụ khai báo quyền), nhà cung cấp email thật, prototype/animation ngoài design.
