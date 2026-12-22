# email-delivery Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Interface gửi email độc lập nhà cung cấp
Hệ thống SHALL có `IEmailSender` và `IEmailTemplateRenderer` làm ranh giới duy nhất để gửi email; chưa có nhà cung cấp thật nên cài đặt mặc định là `LoggingEmailSender`, chỉ ghi log loại email và người nhận, MUST NOT ghi nội dung hay token. Thêm nhà cung cấp mới chỉ cần thêm một lớp cài đặt và đổi đăng ký DI/`Email:*` trong `appsettings.json`.

#### Scenario: Chưa cấu hình nhà cung cấp
- **WHEN** gửi email mời với cài đặt mặc định
- **THEN** job hoàn tất thành công, log ghi "email invitation → <người nhận>" và không có kết nối mạng ra ngoài

#### Scenario: Thay nhà cung cấp
- **WHEN** đăng ký một `IEmailSender` khác trong DI
- **THEN** các job gửi email dùng cài đặt mới mà không sửa handler

### Requirement: Gửi email qua job nền
Email mời người dùng và đặt lại mật khẩu SHALL được xếp job Hangfire (PostgreSQL) thay vì gửi trong request; `Portal.Api` vừa enqueue vừa chạy Hangfire server (không có service worker riêng).

#### Scenario: Request không bị chặn
- **WHEN** quản trị viên mời người dùng
- **THEN** request trả về ngay và job email được xếp

#### Scenario: Lỗi tạm thời
- **WHEN** `IEmailSender` trả lỗi ở lần đầu
- **THEN** job được thử lại theo backoff

### Requirement: Mẫu email theo ngôn ngữ người nhận
`IEmailTemplateRenderer` SHALL chọn mẫu VI hoặc EN theo ngôn ngữ ưu tiên của người nhận (mặc định VI).

#### Scenario: Người nhận chọn tiếng Anh
- **WHEN** dựng email đặt lại mật khẩu cho người có ngôn ngữ `en`
- **THEN** tiêu đề và nội dung bằng tiếng Anh

### Requirement: Không để lộ token trong job và log
Tham số job MUST NOT chứa token thô; liên kết được dựng trong job; log MUST NOT ghi liên kết hay token, ngoại trừ khi `Email:LogLinks=true` (chỉ để thử nghiệm khi chưa có nhà cung cấp, kèm cảnh báo khi khởi động).

#### Scenario: Xem dashboard Hangfire
- **WHEN** xem chi tiết job đã chạy
- **THEN** tham số job chỉ gồm id người dùng và loại email

#### Scenario: Thử nghiệm luồng mời khi chưa có email
- **WHEN** `Email:LogLinks=true` và mời một người dùng
- **THEN** liên kết mời xuất hiện trong log của `Portal.Api` để tester dùng
