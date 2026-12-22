# Điểm design còn thiếu / mâu thuẫn (gửi designer)

Danh sách này là những chỗ code đang tự chọn tạm vì design chưa có hoặc chưa rõ. Mỗi mục ghi rõ code đang làm gì.

## Thiếu board
- **Trang "Thông báo" đầy đủ** (`NotifPage` được link từ popover nhưng không có file). Đang dùng lại hàng thông báo của popover, nhóm "Hôm nay / Trước đó", `.ui-notif-list--boxed`, lọc Tất cả / Chưa đọc, phân trang 20/trang.
- **Menu tài khoản** (bấm chip người dùng): đang có "Tài khoản của tôi", "Thông báo", "Đăng xuất". Ở site quản trị menu mở lên trên (chip nằm đáy sidebar).
- **Tài khoản → "Giao diện & ngôn ngữ" và "Bảo mật"**: board chỉ có Hồ sơ và Thông báo. Hai mục này đang dẫn tới trang Cài đặt của site nhân viên (`/settings`), nên từ site quản trị bấm vào sẽ sang site nhân viên.
- **Palette**: chỉ có trạng thái có kết quả. Trạng thái trống đang là nhóm "Gần đây" (lưu ở trình duyệt, 5 mục) + "Thao tác" theo quyền; không kết quả dùng `.ui-cmdk__empty`; lỗi tìm kiếm có câu riêng.
- **Người dùng**: dropzone, file sai định dạng, import xong, tab hoạt động, trang tài khoản bị khoá. **Nhật ký**: danh sách có lọc / trống.

## Chưa rõ nội dung
- Thông báo "tự khoá sau 5 lần nhập sai" có trong design nhưng backend chưa tạo loại này (khoá do Identity lockout chưa phát thông báo); giao diện đã sẵn sàng hiển thị.
- Thông báo "Đăng nhập từ thiết bị mới" (bắt buộc) có trong bảng tuỳ chọn nhưng backend chưa phát sinh sự kiện.
- Thông báo bảo trì gửi ngay khi lưu lịch, chưa gửi đúng thời điểm "báo trước N giờ".
- Cài đặt chung: múi giờ chỉ có 4 lựa chọn (design chỉ vẽ một); nút "Huỷ lịch bảo trì" là thêm mới; vai trò được đăng nhập khi bảo trì đang là vai trò hệ thống Administrator.
- Tên công ty chưa áp dụng lên thương hiệu/nav/đăng nhập; các tuỳ chọn tự đăng xuất, ngôn ngữ bật, chặn dùng lại mật khẩu / mật khẩu bị lộ đã lưu nhưng chưa ép buộc.
- "Mở tất cả" (cây phòng ban) chưa rõ có lưu trạng thái không; CSV nhập người dùng cột `vai_tro` đang theo tên vai trò (hay mã?).
- Số điện thoại hồ sơ dùng trường PhoneNumber của Identity; ảnh đại diện lưu dạng data URL ≤ 250 KB (không có kho file).
