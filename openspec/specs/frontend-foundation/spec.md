# frontend-foundation Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: SPA Vite + React + TypeScript
Frontend SHALL là SPA dựng bằng Vite, React và TypeScript strict, có ESLint, Prettier, Vitest và Playwright; mọi script (`dev`, `build`, `lint`, `test`, `test:e2e`, `api:generate`) chạy được từ `frontend/`.

#### Scenario: Kiểm tra chất lượng
- **WHEN** chạy `npm run lint && npm run test && npm run build`
- **THEN** cả ba đều thành công không có lỗi kiểu

### Requirement: Client API sinh từ OpenAPI
Lớp gọi API SHALL được sinh từ OpenAPI của backend (orval) với DTO và hook TanStack Query; mutator dùng HTTP client chung; thư mục sinh ra MUST NOT sửa tay.

#### Scenario: Backend đổi DTO
- **WHEN** backend thêm một trường vào response và chạy `npm run api:generate`
- **THEN** kiểu TypeScript có trường mới, và nơi dùng sai kiểu báo lỗi biên dịch

### Requirement: HTTP client tự refresh một lần
HTTP client SHALL giữ access token trong bộ nhớ, gửi `credentials: include`, và khi gặp 401 SHALL gọi `/auth/refresh` **đúng một lần** dù nhiều request cùng lỗi, rồi thử lại các request đó; nếu refresh thất bại SHALL mở hộp thoại "Phiên đăng nhập đã hết hạn" và dừng các request kế tiếp.

#### Scenario: Nhiều request cùng 401
- **WHEN** 5 request song song nhận 401 do token hết hạn
- **THEN** chỉ có 1 lệnh gọi `/auth/refresh`, cả 5 request được thử lại với token mới

#### Scenario: Refresh thất bại
- **WHEN** `/auth/refresh` trả 401
- **THEN** hiện hộp thoại hết phiên với nút "Đăng nhập lại"; bấm nút đưa tới `/login?redirect=<đường dẫn hiện tại>`

#### Scenario: Tải lại trang
- **WHEN** người dùng F5 khi cookie refresh còn hạn
- **THEN** app khôi phục phiên (refresh + `/me`) mà không hiện màn đăng nhập

### Requirement: Router và guard quyền theo route
Mỗi route SHALL khai báo quyền cần có; truy cập trực tiếp bằng URL khi thiếu quyền SHALL hiện màn 403 tại chính URL đó (không chuyển hướng); chưa đăng nhập SHALL chuyển tới `/login` kèm `redirect`; đường dẫn không tồn tại hiện 404 (admin: có sidebar; staff: màn 404 site nhân viên).

#### Scenario: Mở link không có quyền
- **WHEN** người không có `roles.view` mở `/admin/roles`
- **THEN** thấy màn 403 trong khung admin, URL giữ nguyên, và nav không có mục "Vai trò & phân quyền"

#### Scenario: Chưa đăng nhập
- **WHEN** mở `/admin/users` khi chưa đăng nhập
- **THEN** chuyển tới `/login?redirect=/admin/users` và sau khi đăng nhập quay lại đúng trang

#### Scenario: Route không tồn tại
- **WHEN** mở `/admin/khong-co`
- **THEN** thấy màn 404 trong site quản trị

### Requirement: Ẩn/hiện điều hướng và hành động theo quyền
Sidebar, header và các nút hành động SHALL được ẩn hoặc vô hiệu theo `permissions` từ `/me`; FE chỉ phục vụ hiển thị, mọi quyết định cuối cùng thuộc backend.

#### Scenario: Thiếu quyền khoá
- **WHEN** người dùng có `users.view` nhưng không có `users.lock`
- **THEN** menu hàng không có "Khoá tài khoản" và thanh thao tác hàng loạt không có nút khoá

### Requirement: App shell và điều hướng
Site quản trị SHALL có sidebar (thương hiệu, mục điều hướng nhóm "Quản trị" và "Hệ thống", đếm số ở mục Người dùng, nút sang site nhân viên, user chip), topbar (breadcrumb, tìm kiếm nhanh, VI/EN, đổi sáng/tối, thông báo); sidebar SHALL thu gọn/mở rộng bằng nút và `Ctrl+B`, ở trạng thái thu gọn hiện tooltip tên mục khi hover/focus và nhớ lựa chọn. Site nhân viên SHALL có header ngang với menu trên.

#### Scenario: Thu gọn bằng phím tắt
- **WHEN** nhấn `Ctrl+B`
- **THEN** sidebar thu về 64px chỉ còn icon, tooltip hiện khi trỏ vào mục, và trạng thái giữ sau khi tải lại

### Requirement: Màn lỗi toàn cục
App SHALL có các màn: 404 (admin và staff), 403, 500 hiển thị "Mã sự cố" bằng `traceId` kèm nút sao chép, hết phiên đăng nhập, và bảo trì theo lịch; lỗi render không bắt được SHALL rơi vào ErrorBoundary hiện màn 500.

#### Scenario: Lỗi máy chủ
- **WHEN** một request trả 500 có `traceId=abc123`
- **THEN** màn/khối lỗi hiển thị "Mã sự cố: abc123" và có nút sao chép

#### Scenario: Bảo trì
- **WHEN** API trả 503 với mã `MAINTENANCE`
- **THEN** app hiện màn bảo trì thay vì giao diện chính

### Requirement: Đa ngôn ngữ VI/EN
Mọi chuỗi giao diện SHALL qua i18next với hai ngôn ngữ VI (mặc định) và EN; ngôn ngữ đổi được ngay không tải lại trang, lưu vào tuỳ chọn cá nhân; `errorMessageCode` từ backend SHALL được ánh xạ sang chuỗi đã dịch.

#### Scenario: Đổi ngôn ngữ
- **WHEN** bấm "EN" trên topbar
- **THEN** toàn bộ chữ đổi sang tiếng Anh và định dạng ngày/số theo `en`

#### Scenario: Mã lỗi chưa có bản dịch
- **WHEN** backend trả mã lỗi chưa có khoá i18n
- **THEN** hiển thị thông điệp chung và cảnh báo trong console dev

### Requirement: Giao diện phải đúng với design
Mọi màn và trạng thái của frontend SHALL khớp với design trong canvas "Internal app — core screens" (bố cục, thứ tự và nội dung khối, chữ, icon, class `ui-*`, token màu/cỡ chữ/khoảng cách, các trạng thái đã vẽ, cả bản sáng và tối). MUST NOT tự thêm, bớt hay đổi thiết kế; khi design thiếu trạng thái hoặc mâu thuẫn với yêu cầu, SHALL dừng và hỏi người dùng/bổ sung design trước khi dựng, thay vì tự quyết. Mỗi màn SHALL được đối chiếu trực quan với bảng design tương ứng trước khi coi là xong.

#### Scenario: Đối chiếu màn đã dựng
- **WHEN** hoàn thành một màn (ví dụ Người dùng · Đã chọn nhiều dòng)
- **THEN** ảnh chụp màn ở viewport 1440 px (sáng và tối) khớp bảng design tương ứng, mọi chênh lệch được sửa hoặc ghi lại kèm lý do được người dùng chấp thuận

#### Scenario: Design không có trạng thái cần thiết
- **WHEN** màn cần một trạng thái mà design chưa vẽ (ví dụ lỗi tải danh sách Vai trò)
- **THEN** chỉ dùng mẫu đã có trong bảng "Kit · Quy tắc trạng thái & bản tối"; nếu không có mẫu phù hợp thì hỏi người dùng, không tự thiết kế mới
