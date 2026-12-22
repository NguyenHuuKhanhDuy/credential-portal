# frontend-account-settings Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Trang Cài đặt cá nhân ở site nhân viên
`/settings` SHALL dựng theo design: header site nhân viên, tiêu đề "Cài đặt", menu trái (Hồ sơ, Giao diện & ngôn ngữ, Bảo mật, Thông báo) và các khối `ui-settings` bên phải; mọi người dùng đã đăng nhập đều truy cập được (không đòi quyền đặc biệt).

#### Scenario: Mở trang
- **WHEN** người dùng mở `/settings`
- **THEN** thấy các khối Giao diện, Ngôn ngữ & khu vực, Bảo mật với giá trị hiện tại từ `/me`

### Requirement: Giao diện, ngôn ngữ, múi giờ
Người dùng SHALL chọn Chủ đề (Sáng/Tối/Theo hệ thống với thumbnail), Mật độ (Thoải mái/Gọn), Ngôn ngữ (VI/EN), Múi giờ và Định dạng ngày kèm dòng "Xem trước"; thay đổi áp dụng ngay và lưu vào tuỳ chọn cá nhân trên server để dùng ở mọi thiết bị.

#### Scenario: Chọn Tối
- **WHEN** bấm thẻ "Tối"
- **THEN** giao diện chuyển tối ngay, thẻ được đánh dấu chọn, và tuỳ chọn được lưu lên server

#### Scenario: Mật độ Gọn
- **WHEN** chọn "Gọn"
- **THEN** các bảng dùng biến thể compact (nhiều dòng hơn) trên cả hai site

#### Scenario: Xem trước định dạng
- **WHEN** đổi múi giờ hoặc ngôn ngữ
- **THEN** dòng "Xem trước" cập nhật ngày giờ và số tiền theo lựa chọn

### Requirement: Bật xác thực 2 lớp
Khối Bảo mật SHALL hiện trạng thái 2FA; khi chưa bật SHALL hiện badge "Chưa bật", hạn chót (nếu bắt buộc) và nút "Bật xác thực 2 lớp" mở luồng: quét mã QR/nhập secret → nhập mã xác nhận → hiện mã khôi phục một lần; khi đã bật có "Tạo lại mã khôi phục" và "Tắt" (xác nhận bằng mật khẩu/mã). Người có vai trò quản trị mà chưa bật SHALL thấy alert cảnh báo kèm hạn như design.

#### Scenario: Chưa bật 2FA và có hạn
- **WHEN** người có vai trò quản trị chưa bật 2FA mở trang
- **THEN** hiện alert cảnh báo "Bạn cần bật xác thực 2 lớp trước {ngày}" với nút "Bật ngay"

#### Scenario: Hoàn tất bật
- **WHEN** nhập mã xác nhận đúng
- **THEN** hiện mã khôi phục kèm nhắc lưu lại, sau khi đóng badge đổi thành "Đã bật" và alert biến mất

### Requirement: Phiên đăng nhập
Khối Bảo mật SHALL liệt kê phiên từ `/me/sessions` dưới dạng thẻ thiết bị (biểu tượng, trình duyệt · hệ điều hành, vị trí · thời gian, badge "Phiên này") và nút "Đăng xuất" ở các phiên khác; có hộp thoại xác nhận trước khi thu hồi.

#### Scenario: Đăng xuất thiết bị khác
- **WHEN** bấm "Đăng xuất" ở phiên "Safari · iPhone" và xác nhận
- **THEN** phiên biến khỏi danh sách và hiện toast thành công

#### Scenario: Phiên hiện tại
- **WHEN** xem danh sách
- **THEN** phiên hiện tại có badge "Phiên này" và không có nút đăng xuất riêng
