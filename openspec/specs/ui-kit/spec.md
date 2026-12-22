# ui-kit Specification

## Purpose
TBD - created by archiving change internal-admin-portal. Update Purpose after archive.

## Requirements

### Requirement: Dùng nguyên ui-kit.css của design
Frontend SHALL dùng `ui-kit.css` có sẵn (token `.kt`/`.kt.dark`, class `ui-*`) làm nguồn giao diện duy nhất; MUST NOT thêm MUI, Tailwind hay giá trị màu/cỡ chữ/bo góc/khoảng cách mới ngoài token. Style cần thêm SHALL được bổ sung vào kit (file CSS + trang kit) trước khi dùng trong màn.

#### Scenario: Kiểm tra phụ thuộc
- **WHEN** chạy `npm ls` và lint style
- **THEN** không có Tailwind/MUI, và không có màu hex/px tự đặt trong `src/features/**`

#### Scenario: Màn không có inline style
- **WHEN** rà soát JSX của các màn
- **THEN** chỉ còn inline style cho chiều rộng % (cột bảng, thanh tiến độ) và chiều cao khung bảng

### Requirement: Bản tối bằng class dark
Bản tối SHALL bật bằng cách thêm class `dark` vào thẻ gốc đã có `kt ui`; không có bảng token riêng ngoài kit.

#### Scenario: Chuyển giao diện
- **WHEN** người dùng chọn "Tối"
- **THEN** thẻ gốc có `kt ui dark`, mọi component đổi màu theo token và không còn phần tử nào giữ màu sáng cố định

#### Scenario: Theo hệ thống
- **WHEN** chọn "Theo hệ thống" và hệ điều hành đổi sang tối
- **THEN** giao diện tự đổi theo `prefers-color-scheme`

### Requirement: Component React bọc class ui-*
Bộ component trong `shared/ui` SHALL tái hiện các thành phần của kit — Button (primary/secondary/ghost/danger/soft, sm/md/lg/icon, loading), Field/Input/Textarea/Select, Checkbox (có trạng thái mixed), Radio, Switch, Badge, Tag, Avatar (+nhóm, pending), Segmented, Card, Table, Alert, Toast, Dialog, Menu, Tooltip, Pager, Empty state, Skeleton, OtpInput, BulkBar, SaveBar, Progress, PermGroup/PermRes/Perm, Role item, Device item, Option/Option card, Theme thumbnail, Sidebar/Nav/Topbar/Header — và SHALL dùng Radix Primitives không style cho Dialog, Menu, Tooltip, Popover, Select khi cần hành vi/trợ năng.

#### Scenario: Dialog trợ năng
- **WHEN** mở Dialog
- **THEN** focus bị giữ trong hộp thoại, `Esc` đóng được, focus trả về nút mở, và giao diện dùng class `ui-overlay`/`ui-dialog`

#### Scenario: Trạng thái control
- **WHEN** so sánh component với ma trận trạng thái của kit (default, hover, focus, disabled, invalid, loading)
- **THEN** mỗi trạng thái hiển thị đúng class/hiệu ứng tương ứng của kit

### Requirement: Trang xem UI Kit
Ứng dụng SHALL có trang `/_kit` (chỉ ở môi trường dev/staging) hiển thị các phần: Nền tảng (màu, chữ, khoảng cách, bo góc, đổ bóng), Control & ma trận trạng thái, Điều hướng/bố cục/phản hồi, Quy tắc trạng thái & bản tối, Dựng màn; kèm nút đổi sáng/tối.

#### Scenario: Xem kit
- **WHEN** mở `/_kit` ở môi trường dev
- **THEN** thấy mọi component với đủ trạng thái và có thể bật bản tối để so sánh

#### Scenario: Production
- **WHEN** truy cập `/_kit` ở production
- **THEN** nhận màn 404

### Requirement: Trợ năng và giảm chuyển động
Component SHALL dùng phần tử ngữ nghĩa (`button`, `a`, `input` + `label`), có `aria-label` cho nút chỉ có icon, focus ring theo `--focus-ring`, và tôn trọng `prefers-reduced-motion` (đã có trong kit).

#### Scenario: Bàn phím
- **WHEN** điều hướng chỉ bằng phím Tab/Enter/Space/Esc
- **THEN** mọi control tương tác được và thấy focus ring rõ
