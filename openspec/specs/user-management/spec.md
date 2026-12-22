# user-management Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Danh sách người dùng có lọc, sắp xếp, phân trang phía server
`GET /admin/users` SHALL trả danh sách phân trang gồm tên, email, avatar, vai trò, phòng ban, trạng thái (`Active`, `Pending`, `Locked`), lần hoạt động gần nhất, trạng thái 2FA; hỗ trợ tìm theo tên/email và lọc theo vai trò, phòng ban, trạng thái, 2FA; sắp xếp theo cột; tuân theo phạm vi dữ liệu của `users.view`.

#### Scenario: Lọc nhiều điều kiện
- **WHEN** lọc vai trò "Kế toán" và trạng thái "Hoạt động" trang 1, 20 dòng
- **THEN** nhận đúng các dòng thoả điều kiện và `paging.totalItems` khớp

#### Scenario: Lọc không ra kết quả
- **WHEN** bộ lọc không khớp ai
- **THEN** nhận `success=true`, `data=[]`, `totalItems=0`

### Requirement: Mời người dùng
`POST /admin/users/invitations` SHALL tạo tài khoản trạng thái `Pending` (email duy nhất, vai trò, phòng ban) và xếp job gửi email mời có liên kết hạn 7 ngày; `POST /admin/users/{id}/invitations/resend` SHALL gửi lại và vô hiệu liên kết cũ. Yêu cầu `users.invite`.

#### Scenario: Mời thành công
- **WHEN** mời `lan.vo@congty.vn` với vai trò "Nhân viên"
- **THEN** có người dùng `Pending`, một job email được xếp, và audit ghi người mời

#### Scenario: Email đã tồn tại
- **WHEN** mời email đã có tài khoản
- **THEN** nhận HTTP 409 `errorMessageCode=USER_EMAIL_EXISTS`

### Requirement: Nhận lời mời và đặt mật khẩu
`POST /auth/accept-invitation` SHALL nhận token mời + mật khẩu + họ tên, chuyển người dùng sang `Active`; token hết hạn hoặc đã dùng bị từ chối.

#### Scenario: Liên kết hết hạn
- **WHEN** dùng liên kết mời quá 7 ngày
- **THEN** nhận HTTP 400 `errorMessageCode=INVITATION_EXPIRED` và người quản trị có thể gửi lại

### Requirement: Khoá và mở khoá tài khoản
`POST /admin/users/{id}/lock` và `/unlock` SHALL chặn/cho phép đăng nhập; khoá SHALL thu hồi mọi refresh token và tăng `perm_version`. Yêu cầu `users.lock`. Không được khoá chính mình.

#### Scenario: Khoá
- **WHEN** khoá một người đang có 2 phiên
- **THEN** trạng thái thành `Locked`, cả hai phiên bị thu hồi

#### Scenario: Tự khoá
- **WHEN** người dùng cố khoá chính mình
- **THEN** nhận HTTP 409 `errorMessageCode=CANNOT_LOCK_SELF`

### Requirement: Đổi vai trò và sửa thông tin
`PUT /admin/users/{id}` SHALL sửa tên, phòng ban, chức danh (`users.edit`); `PUT /admin/users/{id}/roles` SHALL gán/gỡ vai trò (`users.assign_role`, quyền nhạy cảm) và tăng `perm_version`.

#### Scenario: Gán vai trò
- **WHEN** gán "Trưởng nhóm" cho một nhân viên
- **THEN** `/admin/users` hiển thị vai trò mới và audit ghi thay đổi

### Requirement: Đặt lại mật khẩu và 2FA cho người khác
`POST /admin/users/{id}/reset-credentials` SHALL buộc người dùng đặt lại mật khẩu và/hoặc tắt 2FA để thiết lập lại, thu hồi phiên, ghi audit (`users.reset_credentials`).

#### Scenario: Reset 2FA
- **WHEN** quản trị viên chọn đặt lại 2FA cho một người mất điện thoại
- **THEN** 2FA của người đó bị tắt, mọi phiên bị thu hồi, lần đăng nhập sau được nhắc bật lại nếu vai trò bắt buộc

### Requirement: Thao tác hàng loạt
`POST /admin/users/bulk` SHALL nhận danh sách id **hoặc** bộ lọc ("chọn cả N") và hành động (`assign_role`, `lock`, `unlock`) và trả kết quả từng dòng (thành công/lỗi + mã); thao tác từng phần được phép, và hành động tuân theo quyền tương ứng của hành động.

#### Scenario: Chọn cả 248 theo bộ lọc
- **WHEN** gửi bộ lọc thay vì danh sách id với hành động `lock`
- **THEN** hệ thống áp dụng cho mọi dòng khớp (trừ người gọi và quản trị viên cuối), trả số thành công/thất bại

#### Scenario: Một phần thất bại
- **WHEN** trong 3 dòng có 1 dòng là quản trị viên cuối cùng
- **THEN** 2 dòng thành công, 1 dòng trả `LAST_ADMIN`, HTTP 200 với chi tiết từng dòng

### Requirement: Xuất CSV
`GET /admin/users/export` SHALL xuất CSV theo bộ lọc hiện tại (hoặc danh sách id), UTF-8 có BOM, chỉ gồm các cột hiển thị, yêu cầu `users.export` và ghi audit hành động xuất.

#### Scenario: Xuất theo bộ lọc
- **WHEN** xuất khi đang lọc "Bị khoá"
- **THEN** file chỉ chứa người dùng bị khoá và đúng thứ tự cột của bảng

### Requirement: Danh sách phòng ban để lọc/chọn
`GET /admin/departments` SHALL trả danh sách phòng ban (id, tên) đủ cho bộ lọc và form mời; CRUD phòng ban nằm ngoài phạm vi.

#### Scenario: Form mời
- **WHEN** mở hộp thoại mời người dùng
- **THEN** ô phòng ban lấy dữ liệu từ endpoint này
