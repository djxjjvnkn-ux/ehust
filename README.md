# eHUST v2 — Bản Windows (.EXE) & iOS (iPhone) — Học kỳ 2026.2

Gói trọn bộ ứng dụng thời khóa biểu **eHUST v2** (giao diện 70 năm HUST 1956–2026, hiển thị theo **Thứ & Tuần 22, 25–41**, tích hợp đầy đủ **18 lớp chính thức / 23 TC + 3 lớp học ké cố định + 23 lớp linh hoạt** kèm thang điểm ưu tiên 0–100).

## 1. Tạo & Chạy file `.exe` trên Laptop Windows (mất ~2 giây, không cần cài thêm gì)
Giải nén gói `.zip` vào thư mục bất kỳ (ví dụ `C:\Apps\eHUST_v2`), mở PowerShell tại thư mục đó và chạy:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\build-ehust-exe.ps1 -CreateDesktopShortcut -LaunchAfterBuild
```

- Tự biên dịch `eHUST_v2.exe` (~190 KB) bằng trình biên dịch `.NET Framework 4.x` (`csc.exe`) có sẵn trên Windows 10/11, nhúng trọn giao diện & icon HUST đỏ, sắc nét PerMonitorV2 DPI, **0 nhấp nháy cửa sổ đen**.
- Tự lưu toàn bộ tên giảng viên, phòng học, điểm danh theo tuần và lịch thi vào `%LOCALAPPDATA%\eHUST_v2_20262\user_state.json`.

## 2. Cài App lên iPhone (iOS)

### Cách A — App Offline 100% Không Bao Giờ Hết Hạn (PWA qua GitHub Pages — Khuyên dùng)
1. Tạo 1 repo GitHub mới (có thể để Public để dùng GitHub Pages miễn phí), tải toàn bộ nội dung trong thư mục `ios_pwa/` lên nhánh `main` → bật **Settings → Pages → Branch: main**.
2. Mở link `https://<ten-github>.github.io/<ten-repo>/` trên **Safari** iPhone.
3. Bấm nút **Chia sẻ (↑) → Thêm vào Màn hình chính**.
4. Từ đó app có icon đỏ HUST 70 năm, mở toàn màn hình không thanh địa chỉ và chạy **100% offline kể cả khi tắt Wi-Fi/4G**, không bao giờ bị Apple khóa sau 7 ngày.

### Cách B — Biên dịch file `.ipa` Native Swift (Không cần máy Mac)
1. Đẩy toàn bộ thư mục gốc này (gồm `ios_xcode/` và `.github/workflows/build-ios-ipa.yml`) lên GitHub.
2. Vào tab **Actions → Build eHUST v2 iOS (.ipa) → Run workflow** để máy chủ macOS miễn phí của GitHub tự đóng gói tệp `eHUST_v2_unsigned.ipa`.
3. Tải `eHUST_v2_unsigned.ipa` về và cài lên iPhone bằng **SideStore / AltStore / Sideloadly**.
