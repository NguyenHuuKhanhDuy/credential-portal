# frontend-auth-screens Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Màn đăng nhập theo design
`/login` SHALL dựng theo bố cục tách đôi của design (panel thương hiệu bên trái ẩn dưới 1024px, form dạng card bên phải) với email, mật khẩu (nút hiện/ẩn), "Ghi nhớ thiết bị", liên kết "Quên mật khẩu?", công cụ VI/EN và sáng/tối ở góc; form dùng React Hook Form + Zod.

#### Scenario: Đăng nhập thành công
- **WHEN** nhập đúng email/mật khẩu và bấm "Đăng nhập"
- **THEN** nút hiện spinner trong lúc chờ, rồi chuyển tới `redirect` hoặc trang mặc định theo quyền (admin → `/admin/users`, còn lại → trang chủ nhân viên)

#### Scenario: Sai mật khẩu
- **WHEN** backend trả `AUTH_INVALID_CREDENTIALS`
- **THEN** hiện alert lỗi đúng trạng thái "Sai mật khẩu" của design, trường mật khẩu `aria-invalid`, giữ email đã nhập và focus vào mật khẩu

#### Scenario: Tạm khoá
- **WHEN** backend trả `AUTH_TEMP_LOCKED` kèm `lockedUntil`
- **THEN** hiện trạng thái "Tạm khoá do nhập sai nhiều lần" với thời điểm mở khoá và nút đăng nhập bị vô hiệu tới lúc đó

#### Scenario: Validate phía client
- **WHEN** bỏ trống email hoặc nhập sai định dạng
- **THEN** hiện thông báo lỗi dưới trường bằng `ui-help--error` và không gọi API

### Requirement: Màn xác thực 2 lớp
`/login/2fa` SHALL nhận `challengeToken` từ bước đăng nhập và hiện ô nhập 6 số (`OtpInput`): tự chuyển ô, dán được cả chuỗi 6 số, tự gửi khi đủ 6 số, hỗ trợ nhập mã khôi phục, và nút quay lại đăng nhập.

#### Scenario: Dán mã
- **WHEN** dán `123456` vào ô đầu
- **THEN** 6 ô được điền và form tự gửi

#### Scenario: Mã sai
- **WHEN** backend từ chối mã
- **THEN** các ô chuyển trạng thái `aria-invalid`, xoá nội dung, focus về ô đầu và hiện thông báo

#### Scenario: Truy cập thẳng không có challenge
- **WHEN** mở `/login/2fa` mà không có `challengeToken`
- **THEN** chuyển về `/login`

### Requirement: Quên mật khẩu và trạng thái đã gửi
`/forgot-password` SHALL có ô email và nút gửi; sau khi gửi hiện màn "Đã gửi email" (luôn giống nhau dù email có tồn tại), có cách gửi lại sau thời gian chờ và liên kết quay về đăng nhập. `/reset-password?token=…` SHALL cho đặt mật khẩu mới với chỉ báo quy tắc mật khẩu.

#### Scenario: Gửi yêu cầu
- **WHEN** nhập email và bấm gửi
- **THEN** chuyển sang màn "Đã gửi email" nêu địa chỉ đã nhập

#### Scenario: Liên kết đặt lại hết hạn
- **WHEN** mở liên kết đã hết hạn và backend trả `AUTH_RESET_TOKEN_INVALID`
- **THEN** hiện thông báo kèm nút yêu cầu liên kết mới

### Requirement: Nhận lời mời
`/accept-invitation?token=…` SHALL cho người được mời đặt họ tên, mật khẩu và (nếu vai trò yêu cầu) hướng tới bật 2FA, dùng cùng kiểu bố cục auth.

#### Scenario: Nhận lời mời thành công
- **WHEN** gửi form hợp lệ
- **THEN** tài khoản thành `Active`, người dùng được đăng nhập và đưa tới trang phù hợp

#### Scenario: Lời mời hết hạn
- **WHEN** backend trả `INVITATION_EXPIRED`
- **THEN** hiện thông báo yêu cầu liên hệ quản trị viên để gửi lại
