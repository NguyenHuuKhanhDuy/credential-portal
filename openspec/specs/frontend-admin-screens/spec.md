# frontend-admin-screens Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Màn Người dùng — danh sách theo design
`/admin/users` SHALL hiện tiêu đề + mô tả, nút "Xuất CSV" và "Mời người dùng", bộ lọc (tìm kiếm, vai trò, phòng ban, trạng thái, 2FA) lưu trong search params URL, bảng TanStack Table với các cột chọn, Người dùng (avatar + tên + email), Vai trò, Phòng ban, Trạng thái (badge Hoạt động/Chờ chấp nhận/Bị khoá), Hoạt động gần nhất, 2FA, menu thao tác; kèm thanh phân trang "Hiển thị a–b trên N". Dữ liệu phân trang/lọc/sắp xếp phía server.

#### Scenario: Có dữ liệu
- **WHEN** mở trang với quyền `users.view`
- **THEN** hiện bảng đúng như trạng thái "Có dữ liệu" của design, hàng "Chờ chấp nhận" có liên kết "Gửi lại lời mời" và avatar nét đứt

#### Scenario: Đang tải và lỗi
- **WHEN** dữ liệu đang tải hoặc request lỗi
- **THEN** hiện skeleton theo bảng quy tắc trạng thái của kit; khi lỗi hiện alert có nút "Thử lại" và `traceId`

#### Scenario: Lọc không ra kết quả
- **WHEN** bộ lọc không khớp ai
- **THEN** hiện Empty state "lọc không ra" của design với nút "Xoá bộ lọc"

#### Scenario: Chưa có dữ liệu
- **WHEN** hệ thống chưa có người dùng nào ngoài bộ lọc
- **THEN** hiện Empty state "chưa có người dùng" với nút "Mời người dùng"

### Requirement: Chọn nhiều dòng và thao tác hàng loạt
Cột chọn SHALL hỗ trợ checkbox tổng ở trạng thái mixed; khi có dòng được chọn SHALL hiện `BulkBar` "Đã chọn N người dùng" với "Chọn cả {tổng}", "Đổi vai trò", "Khoá tài khoản", "Xuất", "Bỏ chọn"; dòng được chọn có `aria-selected`; nút chỉ hiện khi có quyền tương ứng; hành động nguy hiểm cần hộp thoại xác nhận.

#### Scenario: Chọn 3 dòng
- **WHEN** tick 3 dòng
- **THEN** thanh thao tác hiện "Đã chọn 3", các dòng có nền chọn, checkbox tổng ở trạng thái mixed

#### Scenario: Chọn cả bộ lọc
- **WHEN** bấm "Chọn cả 248"
- **THEN** hành động kế tiếp gửi bộ lọc hiện tại thay vì danh sách id và hộp thoại xác nhận nêu số lượng 248

#### Scenario: Khoá hàng loạt có lỗi từng phần
- **WHEN** backend trả 2 thành công 1 thất bại
- **THEN** hiện toast tóm tắt và danh sách dòng lỗi kèm lý do đã dịch

### Requirement: Mời người dùng và menu thao tác hàng
Nút "Mời người dùng" SHALL mở Dialog (email, họ tên, vai trò, phòng ban); menu "…" của hàng SHALL có Xem/Sửa, Đổi vai trò, Gửi lại lời mời (khi Pending), Khoá/Mở khoá, Đặt lại mật khẩu & 2FA, tuỳ quyền; hành động Khoá/Đặt lại dùng Dialog xác nhận với biểu tượng cảnh báo.

#### Scenario: Mời thành công
- **WHEN** gửi form mời hợp lệ
- **THEN** Dialog đóng, hiện toast thành công, bảng tải lại và có dòng "Chờ chấp nhận"

#### Scenario: Email đã tồn tại
- **WHEN** backend trả `USER_EMAIL_EXISTS`
- **THEN** lỗi hiện dưới trường email, Dialog giữ mở

### Requirement: Màn Vai trò & phân quyền — bố cục tách đôi
`/admin/roles` SHALL hiện cột trái danh sách vai trò (ký hiệu màu, tên, mô tả, số thành viên, nút "Tạo mới", mục đang chọn nổi bật) và cột phải chi tiết: tên, mô tả, "Nhân bản", menu thao tác thêm, tab Quyền hạn (đếm đã cấp/tổng) / Thành viên / Lịch sử, ô "Tìm quyền", công tắc "Chỉ quyền đã cấp".

#### Scenario: Chọn vai trò
- **WHEN** bấm "Quản lý" ở cột trái
- **THEN** URL cập nhật (`/admin/roles/<id>`), cột phải hiện đúng quyền của vai trò, mục được chọn nổi bật

#### Scenario: Tìm quyền
- **WHEN** gõ "khoá" vào ô tìm
- **THEN** chỉ còn các quyền khớp (không phân biệt dấu/hoa thường), nhóm không còn quyền khớp bị ẩn

### Requirement: Ma trận quyền theo nhóm module
Tab Quyền hạn SHALL hiển thị nhóm (có thể thu/mở, nhãn "Lõi"/"Ví dụ module nghiệp vụ", đếm "7/13 quyền", thanh tiến độ) → tài nguyên (checkbox chọn tất cả ở trạng thái mixed, badge đếm, chọn **Phạm vi dữ liệu** cho tài nguyên hỗ trợ) → lưới quyền 2 cột (tên, mô tả, badge "Nhạy cảm"/"Không hoàn tác"); dữ liệu lấy từ catalog của backend nên module mới tự xuất hiện.

#### Scenario: Chọn tất cả của tài nguyên
- **WHEN** bấm checkbox tổng ở "Người dùng"
- **THEN** mọi quyền của tài nguyên được bật, đếm và thanh tiến độ cập nhật

#### Scenario: Đổi phạm vi dữ liệu
- **WHEN** chọn "Toàn công ty" ở tài nguyên Người dùng
- **THEN** phạm vi thay đổi được đánh dấu là thay đổi chưa lưu

### Requirement: Thay đổi chưa lưu
Khi có thay đổi chưa lưu, quyền bị đổi SHALL được đánh dấu (`is-changed`), `SaveBar` hiện số thay đổi với "Huỷ" và "Lưu thay đổi"; rời trang/đổi vai trò khi chưa lưu SHALL hỏi xác nhận; lưu thành công hiện toast và xoá dấu thay đổi.

#### Scenario: Có thay đổi
- **WHEN** bật 2 quyền và tắt 1 quyền
- **THEN** SaveBar hiện "3 thay đổi chưa lưu", ba quyền được tô màu cảnh báo

#### Scenario: Rời trang
- **WHEN** bấm sang vai trò khác khi còn thay đổi chưa lưu
- **THEN** hiện hộp thoại "Bỏ thay đổi?" cho chọn ở lại hoặc bỏ

#### Scenario: Lưu lỗi tự khoá
- **WHEN** backend trả `SELF_LOCKOUT`
- **THEN** hiện alert lỗi giải thích, thay đổi vẫn còn để sửa

### Requirement: Vai trò hệ thống chỉ đọc
Với vai trò hệ thống, ma trận SHALL hiện ở trạng thái khoá (`is-locked`), ẩn SaveBar và các hành động sửa/xoá, kèm thông báo giải thích vai trò hệ thống không chỉnh sửa được; "Nhân bản" vẫn dùng được nếu có `roles.create`.

#### Scenario: Xem Quản trị viên
- **WHEN** chọn "Quản trị viên"
- **THEN** mọi quyền hiển thị bật nhưng không tương tác được và có chú thích "Toàn quyền"

### Requirement: Tab Thành viên và Lịch sử
Tab Thành viên SHALL liệt kê người dùng thuộc vai trò (có phân trang, nút gỡ nếu có quyền); tab Lịch sử SHALL liệt kê thay đổi từ nhật ký hoạt động theo thời gian giảm dần.

#### Scenario: Gỡ thành viên
- **WHEN** gỡ một người khỏi vai trò và xác nhận
- **THEN** người đó biến khỏi danh sách, số thành viên ở cột trái giảm
