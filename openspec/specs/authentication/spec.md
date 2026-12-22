# authentication Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Đăng nhập bằng email và mật khẩu
`POST /auth/login` SHALL xác thực bằng ASP.NET Core Identity; thành công SHALL trả access token trong body và đặt refresh token trong cookie; sai thông tin SHALL trả HTTP 401 với thông điệp chung không tiết lộ email có tồn tại hay không. Tài khoản `Chờ chấp nhận` hoặc `Bị khoá` MUST NOT đăng nhập được.

#### Scenario: Đăng nhập thành công không 2FA
- **WHEN** người dùng đúng thông tin, chưa bật 2FA
- **THEN** nhận HTTP 200 với `accessToken`, `expiresIn`, và header `Set-Cookie` refresh token `HttpOnly; Secure; SameSite=Strict; Path=/auth`

#### Scenario: Sai mật khẩu
- **WHEN** gửi mật khẩu sai
- **THEN** nhận HTTP 401, `errorMessageCode=AUTH_INVALID_CREDENTIALS`, kèm số lần thử còn lại nếu sắp bị khoá

#### Scenario: Tài khoản bị khoá thủ công
- **WHEN** quản trị viên đã khoá tài khoản rồi người đó đăng nhập đúng mật khẩu
- **THEN** nhận HTTP 403 với `errorMessageCode=AUTH_ACCOUNT_LOCKED` và không có token

### Requirement: Khoá tạm khi nhập sai nhiều lần
Hệ thống SHALL khoá tạm tài khoản sau số lần nhập sai liên tiếp cấu hình được (mặc định 5) trong thời gian cấu hình được (mặc định 15 phút) và SHALL trả thời điểm mở khoá để FE hiển thị.

#### Scenario: Vượt số lần sai
- **WHEN** nhập sai 5 lần liên tiếp
- **THEN** lần thứ 5 trả HTTP 423 (hoặc 429 theo quy ước) với `errorMessageCode=AUTH_TEMP_LOCKED` và `lockedUntil`; đăng nhập đúng mật khẩu trong thời gian khoá vẫn bị từ chối

#### Scenario: Hết thời gian khoá
- **WHEN** qua thời điểm `lockedUntil` và nhập đúng mật khẩu
- **THEN** đăng nhập thành công và bộ đếm sai được đặt lại

### Requirement: Xác thực 2 lớp bằng TOTP
Tài khoản đã bật 2FA SHALL nhận `requiresTwoFactor=true` và `challengeToken` sống 5 phút ở bước đăng nhập; `POST /auth/2fa/verify` với mã TOTP 6 số hợp lệ (hoặc mã khôi phục dùng một lần) SHALL cấp access + refresh token. `challengeToken` MUST NOT dùng được để gọi API nghiệp vụ.

#### Scenario: Nhập đúng mã
- **WHEN** gửi `challengeToken` còn hạn và mã TOTP đúng
- **THEN** nhận cặp token như đăng nhập thành công

#### Scenario: Nhập sai mã nhiều lần
- **WHEN** nhập sai mã 2FA quá số lần cho phép
- **THEN** `challengeToken` bị vô hiệu và người dùng phải đăng nhập lại từ bước 1

#### Scenario: Bật 2FA từ Cài đặt
- **WHEN** người dùng gọi `/me/2fa/setup`, quét mã, rồi gửi mã đúng tới `/me/2fa/enable`
- **THEN** 2FA được bật, trả danh sách mã khôi phục hiển thị đúng một lần, và `/me` phản ánh `twoFactor.enabled=true`

### Requirement: Quên và đặt lại mật khẩu
`POST /auth/forgot-password` SHALL luôn trả cùng một phản hồi thành công bất kể email có tồn tại; nếu tồn tại, hệ thống SHALL xếp job gửi email chứa liên kết đặt lại (token Identity có hạn). `POST /auth/reset-password` SHALL đặt mật khẩu mới, vô hiệu token, thu hồi mọi refresh token của người dùng và tăng `perm_version`.

#### Scenario: Email không tồn tại
- **WHEN** gửi email chưa đăng ký tới forgot-password
- **THEN** nhận phản hồi giống hệt trường hợp tồn tại và không có email nào được gửi

#### Scenario: Token đã dùng hoặc hết hạn
- **WHEN** dùng lại liên kết đặt lại đã dùng
- **THEN** nhận HTTP 400 `errorMessageCode=AUTH_RESET_TOKEN_INVALID`

#### Scenario: Mật khẩu không đủ mạnh
- **WHEN** đặt mật khẩu không đạt chính sách (≥10 ký tự, có chữ và số)
- **THEN** nhận HTTP 400 với `errors` mô tả quy tắc vi phạm

### Requirement: Access token ngắn hạn, gọn
Access token SHALL là JWT ký HS256 hạn 15 phút, chỉ chứa `sub`, các `role`, `perm_version`, `jti`, `sid`; MUST NOT chứa danh sách quyền. Validation bằng `JwtBearer` với `ClockSkew` ≤ 30 giây.

#### Scenario: Token hết hạn
- **WHEN** gọi API với access token đã quá hạn
- **THEN** nhận HTTP 401 và FE có thể xử lý bằng refresh

### Requirement: Refresh token xoay vòng, lưu hash
`POST /auth/refresh` SHALL đọc refresh token từ cookie, cấp access token mới và refresh token mới, đồng thời thu hồi token cũ (xoay vòng). Refresh token SHALL chỉ được lưu dưới dạng hash cùng thiết bị, IP, thời điểm dùng cuối; hạn 7 ngày hoặc 30 ngày khi `rememberDevice=true`.

#### Scenario: Refresh thành công
- **WHEN** gọi `/auth/refresh` với cookie hợp lệ
- **THEN** nhận access token mới, cookie mới, và token cũ có `RevokedAt` + `ReplacedById`

#### Scenario: Ghi nhớ thiết bị
- **WHEN** đăng nhập với `rememberDevice=true`
- **THEN** cookie và bản ghi refresh token có hạn 30 ngày, ngược lại 7 ngày

### Requirement: Phát hiện dùng lại refresh token cũ
Khi một refresh token đã bị thay thế được gửi lại (ngoài cửa sổ ân hạn cấu hình, mặc định 10 giây), hệ thống SHALL thu hồi toàn bộ chuỗi (cùng `FamilyId`), ghi log bảo mật/audit và trả HTTP 401.

#### Scenario: Token bị đánh cắp
- **WHEN** kẻ tấn công dùng refresh token cũ sau khi người dùng thật đã xoay vòng
- **THEN** mọi token trong chuỗi bị thu hồi, request trả 401, và lần refresh kế tiếp của người dùng thật cũng thất bại (phải đăng nhập lại)

#### Scenario: Hai tab refresh gần như cùng lúc
- **WHEN** hai request refresh cùng token đến trong cửa sổ ân hạn
- **THEN** cả hai nhận phiên hợp lệ, không thu hồi chuỗi

### Requirement: Đăng xuất
`POST /auth/logout` SHALL thu hồi refresh token hiện tại (xoá cookie) và trả thành công kể cả khi cookie không còn hợp lệ.

#### Scenario: Đăng xuất
- **WHEN** người dùng gọi `/auth/logout`
- **THEN** refresh token bị thu hồi, cookie bị xoá, và `/auth/refresh` sau đó trả 401

### Requirement: Quản lý phiên đăng nhập
`GET /me/sessions` SHALL liệt kê các phiên đang hoạt động (mỗi chuỗi refresh token một dòng: thiết bị/trình duyệt, vị trí gần đúng, IP, lần dùng cuối, cờ `isCurrent`); `DELETE /me/sessions/{id}` SHALL thu hồi cả chuỗi tương ứng; người dùng chỉ thao tác được trên phiên của mình.

#### Scenario: Đăng xuất thiết bị khác
- **WHEN** người dùng thu hồi phiên "Safari · iPhone"
- **THEN** phiên đó biến mất khỏi danh sách và refresh của thiết bị đó trả 401

#### Scenario: Thu hồi phiên của người khác
- **WHEN** gọi DELETE với id phiên thuộc người dùng khác
- **THEN** nhận HTTP 404
