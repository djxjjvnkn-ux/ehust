# eHUST v2 (v1.3 — Đủ tuần 22–41 & Ma trận Lịch giống eHUST) — Bản Windows (.EXE) & iPhone 100% Offline — Học kỳ 2026.2

Trọn bộ ứng dụng thời khóa biểu **eHUST v2** (giao diện 70 năm HUST 1956–2026, hiển thị **Thứ & Tuần 22, 25–41**, tích hợp đầy đủ **14 lớp chính thức / 17 TC + 4 lớp học ké cố định (IT3160, MI2020 LT/BT, IT3190) + 24 lớp linh hoạt**, bảng TN xoay vòng, điểm danh & ghi chú).

## 1. Bản Windows `.exe` trên Laptop (chạy 100% offline)
Mở PowerShell tại thư mục giải nén và chạy:
```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\build-ehust-exe.ps1 -CreateDesktopShortcut -LaunchAfterBuild
```

## 2. Bản iPhone 100% Offline — 3 cách lưu thẳng trên iPhone

### Cách 1 (Khuyên dùng — 10 giây, vĩnh viễn không hết hạn 7 ngày): PWA Offline lưu thẳng trong iPhone
1. Vào https://app.netlify.com/drop (hoặc bật GitHub Pages) rồi kéo thả thư mục **`ios_pwa/`** vào để lấy link HTTPS miễn phí.
2. Mở link đó **đúng 1 lần duy nhất** trên **Safari** iPhone → bấm **Chia sẻ (↑) → Thêm vào Màn hình chính**.
3. Sau bước này, Service Worker đã tải và **lưu toàn bộ mã nguồn + dữ liệu + icon vào bộ nhớ iPhone** (`CacheStorage + IndexedDB + localStorage`). Bạn có thể **tắt Wi-Fi/4G hoàn toàn**, mở icon đỏ eHUST ngoài màn hình chính dùng mượt mãi mãi, không bao giờ bị Apple khóa sau 7 ngày.

### Cách 2 (Không cần web, gửi thẳng vào máy ngay lập tức): Tệp đơn `eHUST_v2_iPhone_Offline_v1.3.html`
- Gửi duy nhất 1 tệp **`eHUST_v2_iPhone_Offline_v1.3.html`** (đã nhúng toàn bộ dữ liệu + icon vào bên trong) sang iPhone → chọn **Lưu vào Tệp → Trên iPhone**.
- Tắt mạng hoàn toàn, mở trực tiếp trong ứng dụng **Tệp (Files)** để tra cứu mọi tuần, thứ, phòng học và bản đồ TN xoay vòng.

### Cách 3 (App `.ipa` Native Swift thật cài vào máy, lưu dữ liệu ra `user_state.json`):
- Đẩy toàn bộ thư mục này lên GitHub → vào tab **Actions → Build eHUST v2 iOS (.ipa) → Run workflow** để máy chủ macOS miễn phí tự đóng gói tệp **`eHUST_v2_unsigned.ipa`**.
- Cài `.ipa` lên iPhone qua **SideStore / AltStore / Sideloadly**. Mọi thay đổi được Swift lưu thẳng vào **`Tệp → Trên iPhone → eHUST v2 → user_state.json`** (không cần máy Mac, 100% offline).
