# role-management Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Danh sách và chi tiết vai trò
`GET /admin/roles` SHALL trả các vai trò (tên, mô tả ngắn, nhãn phạm vi sử dụng như "Admin + Staff", `isSystem`, màu/ký hiệu, số thành viên); `GET /admin/roles/{id}` SHALL trả chi tiết kèm quyền đã cấp và phạm vi dữ liệu theo tài nguyên. Yêu cầu quyền `roles.view`.

#### Scenario: Xem danh sách
- **WHEN** người có `roles.view` gọi danh sách
- **THEN** mỗi vai trò có số thành viên đúng và vai trò hệ thống được đánh dấu

### Requirement: Catalog quyền theo nhóm cho màn phân quyền
`GET /admin/permissions/catalog` SHALL trả cây nhóm (module) → tài nguyên → quyền gồm khoá tên/mô tả, `isSensitive`, `isIrreversible`, `supportsScope`, nhãn nhóm ("Lõi", "Ví dụ module nghiệp vụ"), để FE dựng màn phân quyền mà không hardcode.

#### Scenario: Nhóm có nhãn
- **WHEN** gọi catalog
- **THEN** nhóm "Quản trị" có `tag="core"` và các quyền `users.assign_role`, `users.lock`, `users.reset_credentials` có `isSensitive=true`, `users.delete` có `isIrreversible=true`

### Requirement: Tạo, nhân bản, đổi tên, xoá vai trò
Hệ thống SHALL cho tạo vai trò mới (tên duy nhất không phân biệt hoa thường), nhân bản vai trò có sẵn kèm quyền, đổi tên/mô tả, và xoá vai trò chưa có thành viên. Yêu cầu quyền `roles.create`, `roles.edit`, `roles.delete` tương ứng. Vai trò hệ thống MUST NOT bị đổi tên, sửa quyền hay xoá.

#### Scenario: Nhân bản
- **WHEN** nhân bản vai trò "Quản lý"
- **THEN** có vai trò mới "Quản lý (bản sao)" với cùng tập quyền và phạm vi, 0 thành viên

#### Scenario: Tên trùng
- **WHEN** tạo vai trò tên "quản lý" khi đã có "Quản lý"
- **THEN** nhận HTTP 409 `errorMessageCode=ROLE_NAME_EXISTS`

#### Scenario: Xoá vai trò còn thành viên
- **WHEN** xoá vai trò đang có 14 thành viên
- **THEN** nhận HTTP 409 `errorMessageCode=ROLE_HAS_MEMBERS` và vai trò còn nguyên

#### Scenario: Sửa vai trò hệ thống
- **WHEN** gọi sửa quyền của "Quản trị viên"
- **THEN** nhận HTTP 403 `errorMessageCode=ROLE_IS_SYSTEM`

### Requirement: Cập nhật quyền và phạm vi của vai trò
`PUT /admin/roles/{id}/permissions` SHALL thay thế tập quyền và phạm vi dữ liệu của vai trò trong một giao dịch, kiểm tra mọi mã có trong catalog, tăng `perm_version` của mọi thành viên và ghi audit. Quyền chỉ phạm vi hợp lệ khi `supportsScope`. Yêu cầu `roles.edit`.

#### Scenario: Lưu thay đổi
- **WHEN** bật `users.assign_role` và đổi phạm vi Người dùng sang "Toàn công ty" rồi lưu
- **THEN** quyền được lưu, các thành viên nhận quyền mới ngay, và có bản ghi audit liệt kê quyền thêm/bớt

#### Scenario: Mã quyền không tồn tại
- **WHEN** gửi mã `foo.bar` không có trong catalog
- **THEN** nhận HTTP 400 `errorMessageCode=PERMISSION_UNKNOWN` và không lưu gì

#### Scenario: Tự khoá mình
- **WHEN** người dùng bỏ `roles.edit` khỏi vai trò duy nhất của chính mình và không còn đường lấy lại
- **THEN** hệ thống từ chối với HTTP 409 `errorMessageCode=SELF_LOCKOUT`

### Requirement: Thành viên và lịch sử của vai trò
`GET /admin/roles/{id}/members` SHALL liệt kê thành viên có phân trang; `GET /admin/roles/{id}/history` SHALL liệt kê thay đổi (ai, lúc nào, quyền thêm/bớt, đổi tên) lấy từ nhật ký hoạt động.

#### Scenario: Xem lịch sử
- **WHEN** mở tab "Lịch sử" của một vai trò đã được sửa quyền
- **THEN** thấy các mục theo thời gian giảm dần với người thực hiện và chi tiết thay đổi
