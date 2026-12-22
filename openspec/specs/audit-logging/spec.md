# audit-logging Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Tự động ghi nhật ký thay đổi dữ liệu
Hệ thống SHALL dùng EF Core `SaveChangesInterceptor` để ghi một `AuditLog` cho mỗi entity `IAuditable` được thêm/sửa/xoá, gồm thời điểm UTC, người thực hiện, hành động, loại + id thực thể, danh sách thay đổi `{field, old, new}` và `traceId`; nhật ký SHALL được lưu cùng giao dịch với thay đổi gốc.

#### Scenario: Sửa vai trò
- **WHEN** đổi tên vai trò từ "Quản lý" sang "Quản lý vùng"
- **THEN** có audit `Update` của `Role` với thay đổi `name: Quản lý → Quản lý vùng` và người thực hiện đúng

#### Scenario: Giao dịch thất bại
- **WHEN** `SaveChanges` thất bại và bị rollback
- **THEN** không có bản ghi audit nào được lưu

### Requirement: Loại trừ trường nhạy cảm
Thuộc tính gắn `[AuditIgnore]` (mật khẩu hash, security stamp, token, secret 2FA) MUST NOT xuất hiện trong nhật ký; các trường `CreatedAt/By`, `UpdatedAt/By` được điền tự động nhưng không tạo thay đổi riêng.

#### Scenario: Đổi mật khẩu
- **WHEN** người dùng đổi mật khẩu
- **THEN** audit chỉ ghi rằng mật khẩu đã đổi, không chứa giá trị hash

### Requirement: Ghi hành động không đi qua EF
Các hành động bảo mật không tạo thay đổi dữ liệu trực tiếp (đăng nhập thành công/thất bại, thu hồi phiên, phát hiện dùng lại refresh token, xuất CSV, reset credentials) SHALL được ghi tường minh qua `IAuditWriter`.

#### Scenario: Phát hiện tái sử dụng token
- **WHEN** hệ thống thu hồi một chuỗi refresh token do dùng lại token cũ
- **THEN** có audit mức cảnh báo ghi người dùng, IP và `FamilyId`

### Requirement: Truy vấn nhật ký
`GET /admin/audit-logs` SHALL trả nhật ký phân trang, lọc theo người thực hiện, loại/id thực thể, hành động, khoảng thời gian; yêu cầu `audit.view`; bản ghi nhật ký MUST NOT sửa/xoá được qua API.

#### Scenario: Lịch sử một thực thể
- **WHEN** lọc theo `entityType=Role&entityId=…`
- **THEN** nhận các thay đổi của vai trò đó theo thời gian giảm dần

#### Scenario: Không có quyền
- **WHEN** người không có `audit.view` gọi endpoint
- **THEN** nhận HTTP 403
