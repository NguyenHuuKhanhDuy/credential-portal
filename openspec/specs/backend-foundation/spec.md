# backend-foundation Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Cấu trúc solution theo Payment service
Backend SHALL gồm các project `Portal.Api`, `Portal.Application`, `Portal.Domain`, `Portal.Infrastructure`, `Portal.UnitTests` và `BuildingBlocks` trên .NET 10; mã nghiệp vụ SHALL nằm ở `Portal.Application/Features/<Module>/<Tính năng>/{Commands|Queries}/<Tên>/` với ba lớp `Command|Query`, `Handler`, `Response`.

#### Scenario: Thêm một tính năng mới
- **WHEN** lập trình viên thêm tính năng "khoá người dùng"
- **THEN** có thư mục `Features/Administration/Users/Commands/LockUser/` chứa `LockUserCommand`, `LockUserHandler`, `LockUserResponse` và controller chỉ gọi `IMediator.Send`

#### Scenario: Phụ thuộc giữa project
- **WHEN** build solution
- **THEN** `Domain` không tham chiếu project nào, `Application` chỉ tham chiếu `Domain` và `BuildingBlocks`, `Infrastructure` tham chiếu `Application`, `Api` và `Jobs` tham chiếu `Application` và `Infrastructure`

### Requirement: Handler trả lỗi qua BaseResponse, không throw
Mọi handler SHALL trả `BaseResponse` hoặc lớp con của nó và SHALL chủ động đặt trạng thái lỗi (`BadRequest`, `NotFound`, `Conflict`, `Unauthorized`, `TooManyRequest`) kèm mã lỗi; handler MUST NOT dùng `throw` để điều khiển luồng nghiệp vụ. Chỉ lỗi không lường trước được bắt bằng `catch` ngoài cùng của handler (ghi log, trả `InternalServerError`) hoặc bởi `ExceptionMiddleware`.

#### Scenario: Lỗi nghiệp vụ
- **WHEN** khoá một người dùng không tồn tại
- **THEN** handler trả response `success=false`, HTTP 404, `errorMessageCode` tương ứng, không có exception nào được ném

#### Scenario: Lỗi bất ngờ trong handler
- **WHEN** cơ sở dữ liệu ném exception trong handler
- **THEN** handler ghi log lỗi kèm `traceId`, trả HTTP 500 với mã `EXH_ERR_001` và thông điệp chung, không lộ nội dung exception

### Requirement: Kiểm tra dữ liệu bằng FluentValidation, trả lỗi không ném
Mỗi Command/Query có validator SHALL được kiểm tra bởi `ValidationBehavior` trong pipeline MediatR; khi không hợp lệ behavior SHALL trả response HTTP 400 với danh sách `errors[]` (trường + mã lỗi + thông điệp) mà không ném exception.

#### Scenario: Email sai định dạng
- **WHEN** gửi `POST /auth/login` với email `abc`
- **THEN** nhận HTTP 400, `success=false`, `errors` chứa phần tử cho trường `email`, handler không được chạy

### Requirement: ExceptionMiddleware là lưới an toàn cuối cùng
`ExceptionMiddleware` SHALL bắt mọi exception chưa được xử lý, ghi log, và trả HTTP 500 cùng envelope chuẩn với `traceId`; thông điệp trả về MUST NOT chứa nội dung/stack của exception. 401/403 phát sinh từ pipeline xác thực/phân quyền SHALL dùng cùng envelope.

#### Scenario: Exception lọt ra ngoài handler
- **WHEN** một thành phần ngoài handler ném `NullReferenceException`
- **THEN** client nhận HTTP 500, `success=false`, `errorMessageCode=EXH_ERR_001`, `traceId` có giá trị và không có thông điệp exception gốc

#### Scenario: Chưa đăng nhập gọi API bảo vệ
- **WHEN** gọi endpoint cần xác thực mà không có access token hợp lệ
- **THEN** nhận HTTP 401 với envelope chuẩn (không phải trang HTML/rỗng)

### Requirement: Envelope phản hồi và traceId
Mọi phản hồi từ controller SHALL có dạng `{ success, errorMessage, errorMessageCode, data, errors?, traceId? }` dựng bằng `BuildObjectResult()`; khi `success=false` phản hồi SHALL chứa `traceId` trùng với `traceId` trong log và header `X-Trace-Id`. Danh sách có phân trang SHALL dùng `BasePagingResponse<T>` với `paging { page, pageSize, totalItems, totalPages }`.

#### Scenario: Lỗi mang mã sự cố
- **WHEN** một request bị lỗi 500
- **THEN** body có `traceId` và log của request có cùng giá trị để tra cứu

### Requirement: CORS và cookie giữa FE và API
API SHALL chỉ cho phép origin của frontend cấu hình trong `Cors:AllowedOrigins`, bật `AllowCredentials`, và MUST NOT dùng `*` khi có credentials.

#### Scenario: Origin lạ
- **WHEN** trình duyệt gửi preflight từ origin không nằm trong danh sách
- **THEN** response không có header `Access-Control-Allow-Origin`

### Requirement: Rate limiting
API SHALL giới hạn tốc độ bằng Rate Limiting có sẵn của ASP.NET Core cho `/auth/login` (policy `auth-login`) và `/auth/refresh` (policy `auth-refresh`), vượt giới hạn trả HTTP 429 theo envelope và header `Retry-After`.

#### Scenario: Dò mật khẩu
- **WHEN** một IP gửi quá số lần cho phép tới `/auth/login` trong một phút
- **THEN** các request thừa nhận HTTP 429 `success=false` với `Retry-After`

### Requirement: Mô tả API bằng Swagger, OpenAPI và Scalar
API SHALL cung cấp Swagger UI (Swashbuckle, nhóm theo Auth/Me/Admin, có nút Authorize Bearer), tài liệu OpenAPI (Microsoft.AspNetCore.OpenApi) mô tả đúng envelope, tham số, mã lỗi, và giao diện Scalar; bật/tắt bằng `Swagger:Enabled` trong `appsettings.json`; tài liệu OpenAPI SHALL là nguồn để sinh client FE.

#### Scenario: Gọi thử có token
- **WHEN** mở Swagger UI, bấm Authorize với access token rồi chạy `GET /me`
- **THEN** nhận hồ sơ người dùng đúng envelope

#### Scenario: Sinh client
- **WHEN** chạy lệnh sinh client của FE với `openapi.json` mới
- **THEN** DTO request/response ở FE khớp với backend mà không sửa tay

### Requirement: Log, tracing và cấu hình
API và Jobs SHALL ghi log bằng Serilog kèm `traceId`/`userId`, xuất trace qua OpenTelemetry (OTLP), che các trường nhạy cảm (`password`, `token`, `code`) và có endpoint `GET /health` ẩn danh.

#### Scenario: Log không lộ mật khẩu
- **WHEN** một request đăng nhập được ghi log
- **THEN** giá trị `password` hiển thị đã che

### Requirement: Cơ sở dữ liệu và migration
Dữ liệu SHALL nằm trong PostgreSQL qua EF Core (Npgsql) với migration của EF; thời gian lưu UTC `timestamptz`; có seeder idempotent tạo vai trò hệ thống, phòng ban mẫu và tài khoản quản trị đầu tiên từ cấu hình.

#### Scenario: Khởi tạo môi trường mới
- **WHEN** chạy migration và seeder trên DB rỗng hai lần liên tiếp
- **THEN** lần hai không tạo bản ghi trùng và tài khoản quản trị đầu tiên có thể đăng nhập

### Requirement: Localization phía backend
Backend SHALL trả `errorMessage` đã dịch theo `Accept-Language` (VI mặc định, EN), hoặc theo ngôn ngữ đã lưu của người dùng khi đã đăng nhập; `errorMessageCode` SHALL ổn định và không phụ thuộc ngôn ngữ; mọi `ErrorCode` SHALL có đủ bản dịch VI và EN, thông điệp validator cũng được dịch.

#### Scenario: Yêu cầu tiếng Anh
- **WHEN** gọi `/auth/login` sai mật khẩu với `Accept-Language: en`
- **THEN** `errorMessage` bằng tiếng Anh và `errorMessageCode=AUTH_INVALID_CREDENTIALS`

#### Scenario: Thiếu bản dịch
- **WHEN** chạy test kiểm tra tài nguyên
- **THEN** test thất bại nếu có `ErrorCode` thiếu khoá ở VI hoặc EN

### Requirement: Cấu hình chỉ bằng appsettings.json
Mỗi project chạy được (Api, Jobs) SHALL chỉ có một `appsettings.json`, không có `appsettings.Development.json` hay `appsettings.Local.json`; khác biệt môi trường và secret SHALL đến từ biến môi trường/secret store; thiếu secret bắt buộc SHALL làm ứng dụng dừng khi khởi động với thông báo rõ.

#### Scenario: Thiếu khoá JWT
- **WHEN** khởi động mà `Jwt:Key` trống
- **THEN** ứng dụng dừng và log nêu rõ khoá cấu hình còn thiếu

### Requirement: PostgreSQL và Redis
Dữ liệu SHALL lưu ở PostgreSQL; cache (bộ quyền theo `userId+perm_version`, `perm_version` hiện tại) SHALL lưu ở Redis; khi Redis không khả dụng hệ thống SHALL quay về đọc DB, ghi log cảnh báo và không trả lỗi cho người dùng.

#### Scenario: Redis ngừng
- **WHEN** Redis không kết nối được lúc gọi API cần quyền
- **THEN** quyền vẫn được tính đúng từ DB và request thành công


### Requirement: Job nền chạy trong API
Hangfire server SHALL chạy ngay trong `Portal.Api`; hệ thống SHALL NOT có project/service worker riêng. Job mới viết trong `Portal.Infrastructure/Jobs` và đăng ký trong API.

#### Scenario: Gửi email chạy trong API
- **WHEN** API enqueue job gửi email
- **THEN** chính tiến trình API xử lý job đó

### Requirement: Menu và Permission trong cơ sở dữ liệu
Hệ thống SHALL có bảng `permissions` và `menus` được đồng bộ từ khai báo của các module khi khởi động; `GET /me/menu` SHALL trả đúng các mục menu mà người dùng có quyền.

#### Scenario: Menu lọc theo quyền
- **WHEN** người dùng chỉ có `users.view` gọi `GET /me/menu`
- **THEN** chỉ nhận mục Người dùng, không nhận mục Vai trò hay Nhật ký

### Requirement: Phong cách code tường minh
Mã backend SHALL dùng block `{ }` cho mọi `if`/`foreach`, handler SHALL gán `response` rồi `return response`, và action controller SHALL dùng thân block với `var response = await Mediator.Send(...)`.

#### Scenario: Review code
- **WHEN** reviewer mở một controller hoặc handler
- **THEN** không có `if (...) return ...;` một dòng hay action dạng `=> await mediator...`
