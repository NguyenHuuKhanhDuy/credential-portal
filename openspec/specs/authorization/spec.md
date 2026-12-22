# authorization Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Mỗi module tự khai báo quyền
Mỗi module SHALL cung cấp một `IPermissionProvider` khai báo nhóm → tài nguyên → quyền (mã `<resource>.<action>`, khoá tên/mô tả i18n, cờ `isSensitive`, `isIrreversible`, `supportsScope`). `PermissionCatalog` SHALL gom mọi provider đã đăng ký lúc khởi động và MUST fail-fast nếu có mã quyền trùng.

#### Scenario: Thêm module mới
- **WHEN** đăng ký thêm provider của module "Đơn từ"
- **THEN** `GET /admin/permissions/catalog` trả thêm nhóm quyền của module đó mà không sửa code module khác

#### Scenario: Trùng mã quyền
- **WHEN** hai provider cùng khai báo `users.lock`
- **THEN** ứng dụng không khởi động và log chỉ rõ hai provider trùng

### Requirement: Kiểm tra quyền bằng RequirePermission
Endpoint SHALL được bảo vệ bằng `[RequirePermission("<mã>")]` (policy-based); người dùng không có quyền SHALL nhận HTTP 403 với envelope chuẩn; không có token SHALL nhận 401. Endpoint không có attribute phân quyền hoặc `[AllowAnonymous]` MUST bị test kiến trúc phát hiện.

#### Scenario: Có quyền
- **WHEN** người dùng có `users.lock` gọi endpoint khoá tài khoản
- **THEN** request được xử lý

#### Scenario: Thiếu quyền
- **WHEN** người dùng không có `users.lock` gọi endpoint đó
- **THEN** nhận HTTP 403 `errorMessageCode=FORBIDDEN`

#### Scenario: Endpoint quên gắn quyền
- **WHEN** chạy test kiến trúc trên các controller quản trị
- **THEN** test thất bại nếu có action thiếu `RequirePermission`/`Authorize` mà không được liệt kê ngoại lệ

### Requirement: perm_version và cache bộ quyền
Bộ quyền hiệu lực của mỗi người SHALL được cache theo `userId + perm_version`. Mọi thay đổi vai trò của người dùng, quyền của vai trò, hoặc trạng thái tài khoản SHALL tăng `perm_version` của những người bị ảnh hưởng và làm mất cache cũ, để quyền mới có hiệu lực ngay ở request kế tiếp mà không chờ access token hết hạn.

#### Scenario: Gỡ quyền có hiệu lực ngay
- **WHEN** quản trị viên bỏ quyền `users.lock` khỏi vai trò "Quản lý" khi một người thuộc vai trò đó còn access token chưa hết hạn
- **THEN** request kế tiếp của người đó tới endpoint khoá tài khoản trả HTTP 403

#### Scenario: Đổi vai trò người dùng
- **WHEN** một người được gán vai trò khác
- **THEN** `perm_version` của người đó tăng và `/me` trả bộ quyền mới

### Requirement: Endpoint GET /me
`GET /me` SHALL trả hồ sơ (tên, email, avatar, phòng ban), danh sách vai trò, mảng mã quyền hiệu lực, phạm vi dữ liệu theo mã quyền, `permVersion`, trạng thái 2FA (bật/hạn bắt buộc) và tuỳ chọn cá nhân (ngôn ngữ, giao diện, mật độ, múi giờ).

#### Scenario: FE ẩn/hiện nav
- **WHEN** FE gọi `/me` sau đăng nhập
- **THEN** có đủ dữ liệu để quyết định hiển thị từng mục điều hướng và nút hành động

### Requirement: Phạm vi dữ liệu
Quyền hỗ trợ phạm vi SHALL được gán một trong `Own` (của bản thân), `Department` (phòng ban của mình), `Company` (toàn công ty) cho từng (vai trò, tài nguyên); handler truy vấn dữ liệu SHALL áp điều kiện lọc theo phạm vi hiệu lực. Khi người dùng có nhiều vai trò, phạm vi rộng nhất được áp dụng.

#### Scenario: Phạm vi phòng ban
- **WHEN** người dùng có `users.view` với phạm vi `Department` gọi danh sách người dùng
- **THEN** chỉ thấy người cùng phòng ban

#### Scenario: Nhiều vai trò
- **WHEN** người dùng có vai trò A (Department) và B (Company) cho cùng quyền
- **THEN** phạm vi hiệu lực là `Company`

### Requirement: Vai trò Quản trị viên luôn đủ quyền
Vai trò hệ thống "Quản trị viên" SHALL tự động có mọi quyền trong catalog (kể cả quyền của module thêm sau) với phạm vi `Company`, và hệ thống SHALL luôn giữ ít nhất một Quản trị viên hoạt động.

#### Scenario: Gỡ quản trị viên cuối cùng
- **WHEN** quản trị viên cố khoá hoặc đổi vai trò của Quản trị viên hoạt động duy nhất
- **THEN** nhận HTTP 409 `errorMessageCode=LAST_ADMIN`
