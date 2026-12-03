# Fox Noodle Bar — Unity edition (v2.0)

Bản Unity của Fox Noodle Bar, cùng luật chơi và design system với bản web v2.0
(xem `../fox-noodle-bar/docs/GDD.md`).

**Không có asset ảnh/âm thanh nào.** Mọi thứ được tạo bằng code lúc chạy:
- `Art.cs`: vẽ sprite kiểu sticker (cáo đầu bếp, 9 con thú × 4 biểu cảm, nồi, bát, topping, UI bo tròn có viền nâu).
- `Sfx.cs`: tự tổng hợp âm thanh (tap, mì chín, xu theo combo, sai, cháy, fanfare) + rung trên điện thoại.
- `UI.cs`: helper dựng uGUI bằng code, nút "viên kẹo" phản hồi ngay khi chạm.
- `FoxNoodleGame.cs`: toàn bộ game (hướng dẫn tương tác, combo ×3, 1–3★, khách có tên/thoại, cửa hàng nâng cấp, tạm dừng, lưu tiến độ).
- `Editor/FoxSetup.cs`: tự tạo scene, cấu hình Player Settings, menu build 1 chạm.

## Yêu cầu
- **Unity 6 (6000.0 LTS)** — khuyến nghị. Dùng Unity 2022.3 LTS thì sửa `Packages/manifest.json`: `"com.unity.ugui": "1.0.0"`.
- Module: **Android Build Support** (kèm OpenJDK + Android SDK/NDK) và/hoặc **WebGL Build Support**.

## Cách chạy
1. Unity Hub → **Add project from disk** → chọn thư mục `fox-noodle-bar-unity`.
2. Mở project. Lần đầu Unity tự chạy **Fox Noodle › 1. Setup Project** (tạo `Assets/Scenes/Main.unity`).
   Nếu không thấy, bấm menu đó bằng tay.
3. Bấm **Play** để chơi thử trong Editor. Ở tab Game, chọn tỉ lệ dọc (ví dụ 1080×1920).

## Build
- **Android APK:** menu **Fox Noodle › 2. Build Android APK** → `Builds/Android/FoxNoodleBar.apk`.
  Cài lên emulator/điện thoại:
  ```bash
  ~/Library/Android/sdk/platform-tools/adb install -r Builds/Android/FoxNoodleBar.apk
  ```
- **WebGL:** menu **Fox Noodle › 3. Build WebGL** → `Builds/WebGL/` (không nén, đẩy thẳng lên Cloudflare được).

Build bằng dòng lệnh (không mở Editor):
```bash
"/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity" -batchmode -quit -projectPath . -executeMethod FoxNoodle.EditorTools.FoxSetup.CI_Android -logFile build.log
```

## Lưu ý
- Code được viết khi máy chưa có Unity nên **chưa được biên dịch thử**. Nếu Console báo lỗi, gửi lại nội dung lỗi để sửa.
- Font dùng `LegacyRuntime.ttf` có sẵn của Unity (hỗ trợ tiếng Việt). Muốn đẹp hơn có thể thay bằng font bo tròn (Nunito) qua TextMeshPro.
