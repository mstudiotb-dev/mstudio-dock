# MStudio Dock v2 — Dock thứ hai kiểu CoolDock cho Windows 11

Phần mềm Windows thật viết bằng C# .NET 8 (WPF), đóng gói thành 1 file cài đặt duy nhất.
Dock nổi ở đáy màn hình (hoặc trái/phải), kính Liquid Glass nhiều màu, chạy cạnh taskbar gốc của Windows 11.

## Cài đặt

1. Tải file `MStudioDock-Setup-v2.0.0.exe` từ trang Releases của kho mã nguồn.
2. Bấm đúp file cài đặt, làm theo các bước: Welcome → License (đọc Thỏa thuận sử dụng MSTUDIOTB, chọn *I accept the agreement*) → Destination (mặc định `C:\Program Files\MstudioTB\MStudio Dock`, đổi được) → Additional Tasks (tạo lối tắt Desktop đã tick sẵn; khởi động cùng Windows tuỳ chọn) → Ready to Install → Completing (tick sẵn *Launch MStudio Dock*).
3. Dock hiện ở đáy màn hình. Biểu tượng MStudio Dock cũng nằm ở khay hệ thống góc phải taskbar — bấm đúp để hiện/ẩn, chuột phải để vào Cài đặt hoặc Thoát.

Cần quyền quản trị (Admin) khi cài vì thư mục đích nằm trong Program Files. Máy không cần cài thêm .NET — bản cài đã đóng gói sẵn toàn bộ.

## Tính năng

- **Nhóm app mở nhanh:** 4 nhóm Thu âm / Ảnh-Video / 3D-In / Web-AI, bấm nhóm để mở danh sách app bên trong; app lẻ nằm trực tiếp trên Dock. Rê chuột icon phóng to mượt kiểu macOS, chấm trắng dưới icon = app đang chạy, kéo-thả để đổi vị trí, chuột phải icon để mở hoặc xoá khỏi Dock, chuột phải nền Dock để thêm ứng dụng.
- **Đồng hồ + lịch:** giờ, ngày dương và âm lịch Việt Nam.
- **Thời tiết Thái Bình:** nhiệt độ và tình trạng trời, tự cập nhật mỗi 30 phút (cần Internet; mất mạng thì giữ số cũ).
- **Nhạc đang phát:** hiện bài đang nghe từ Spotify, trình duyệt, MstudioTB Music… bấm dừng/phát, chuyển bài trước/sau ngay trên Dock.
- **CPU / RAM / GPU:** số phần trăm cập nhật mỗi giây.
- **Hẹn giờ tập trung:** 25 phút làm việc, 5 phút nghỉ; bấm để chạy/dừng, chuột phải để đặt lại; hết giờ có thông báo ở khay hệ thống.
- **Tìm file / app:** gõ chữ để lọc app trong Start Menu và file ở Desktop, Documents, Downloads, Pictures; bấm đúp để mở.
- **Clipboard:** nhớ 30 đoạn chữ đã copy gần nhất, bấm đúp để copy lại.
- **Chụp màn hình:** chụp toàn màn hình, lưu PNG vào `Pictures\MStudio Dock`, có thông báo đường dẫn file.
- **Cài đặt:** cỡ icon, độ phóng to, độ đục kính, bật mờ kính thật (DWM), tự ẩn Dock, vị trí đáy/trái/phải, bật/tắt từng widget, khởi động cùng Windows.

## Cấu hình và nhật ký

- Cấu hình: `%AppData%\MstudioTB\MStudio Dock\config.json` — sửa tay bằng Notepad được (danh sách app, đường dẫn, nhóm), tắt mở lại Dock là áp dụng.
- Nhật ký lỗi: `%AppData%\MstudioTB\MStudio Dock\log.txt`.
- Ảnh chụp màn hình: thư mục `Pictures\MStudio Dock`.

## Gỡ cài đặt

Vào **Settings → Apps → Installed apps → MStudio Dock → Uninstall**, hoặc chạy `unins000.exe` trong thư mục cài đặt. Cấu hình trong `%AppData%\MstudioTB\MStudio Dock` được giữ lại để cài lại không mất tuỳ chỉnh; muốn xoá sạch thì xoá tay thư mục đó.

## Lưu ý

- Mờ kính thật (DWM Acrylic) **tắt mặc định** để tránh xung đột với các mod chỉnh giao diện Windows; muốn bật thì vào Cài đặt của Dock.
- Chỉ chạy 1 bản Dock cùng lúc; mở lần thứ hai sẽ có thông báo nhắc kiểm tra khay hệ thống.
