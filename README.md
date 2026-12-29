# PhoneStore Pro — Website Quản Lý & Bán Điện Thoại Di Động

Đồ án cuối kỳ học phần **Lập trình Web (ASP.NET MVC 5)** — Nhóm 7, HUIT.

## Thành viên
- **Dương Thành Phát** (2001240353) — Nhóm trưởng
- **Cao Tấn Phát** (2001240352)
- **Lê Tấn Phát** (2001240356)

## Bản nâng cấp v4 (`frontend-design` × Motion `linear()` Springs × affectUI — `?v=2026v12`)
- **Typography & Thiết kế có chủ đích (`frontend-design`):**
  - Cặp 2 font chuẩn tiếng Việt **`Bricolage Grotesque`** (tiêu đề trưng bày, KPI Admin, giá tiền, mã voucher) × **`Be Vietnam Pro`** (nội dung, nhãn, form).
  - Phân cấp bo góc theo chất liệu: `14px` khung tường thương hiệu phẳng & thẻ sản phẩm, `12px` **vé voucher cắt răng cưa 2 bên** tự tiệp nền Sáng/Tối, `10px` ô ảnh & logo.
  - Lớp hạt kim loại siêu mịn (`SVG feTurbulence`, `opacity: 0.035`) và gradient chữ **titanium-ice** cho Hero, chuỗi xuất hiện mượt `.hero-stagger`, `:focus-visible` rõ nét và microcopy ngắn gọn active-voice.
- **Tầng chuyển động & tương tác AI (`Scripts/phonestore-motion-affect.js`):**
  - **Motion CSS `linear()` Springs:** 3 đường cong lò xo thực (`--ps-spring-snappy`, `--ps-spring-gentle`, `--ps-spring-bouncy`) kèm phản hồi nhấn `:active { scale(0.972) }`.
  - **Viên thuốc trượt `layoutId` (`.ps-spring-pill`):** trượt mượt giữa các nút trên thanh chọn mô hình 3D Hero và thanh kỳ biểu đồ Admin.
  - **Đèn rọi quang học theo con trỏ (Optical Spotlight Rim)** trên `.phone-card`, `.bento-3d-card`, `.admin-3d-kpi`.
  - **affectUI Odometer đếm số** khớp chính xác 100% dữ liệu server (`100%`, `0%`, `30 Ngày`, `đơn`, `mẫu`, `khách`).
  - **affectUI Morph SVG Checkmark** trên nút `Sao chép mã` voucher.
  - **affectUI Live AI Agent Reasoning Trace (`#aiChatWindow`):** hiển thị tiến trình 3 bước (`Đọc nhu cầu & ngân sách` → `Truy vấn kho máy SQL` → `Tổng hợp tư vấn Gemini AI`), tự thu gọn thành badge bấm mở lại được; thẻ gợi ý `.affect-product-card` chuẩn Dark Mode.
- **Hoàn thiện chi tiết hiển thị:** Sửa nhãn vàng Vòng quay may mắn (`.lucky-eyebrow-pill`), giữ `₫` và `"Đã bán ..."` trên 1 dòng, và tối ưu bảng doanh thu tháng Admin 5 cột (`.admin-monthly-table`) vừa khít không cắt chữ ở `1280×800`.

## Bản nâng cấp v3 (Dual-Theme Flagship, 3D 60fps & Hóa đơn Email tự động)
- **Hệ thống giao diện Dual-Theme phủ 31/31 View** (`DESIGN.md`, `Content/phonestore-next.css?v=2026v9`):
  - **Light Mode — Apple Pearl Titanium:** nền `#f5f5f7`, thẻ `#ffffff`, điểm nhấn Action Blue `#0066cc` / `#2563eb`.
  - **Dark Mode — Linear Obsidian × Raycast:** thang 4 bậc nền tối `#05070e` → `#0d111c` → `#131929` → `#1b243b`, viền hairline specular.
  - Sửa triệt để các điểm mù Dark Mode (`/TaiKhoan/DangNhap`, OTP, flyout menu cấp 3 Samsung, badge trả góp, so sánh, giỏ hàng), loại bỏ inline style rò rỉ, chống chớp trắng khi đổi theme (`data-theme-switching`), sửa mũi tên kép `<select>` trên Chromium, giữ nguyên `InHoaDon.cshtml` nền giấy trắng khi in.
  - Bổ sung bệ studio **titanium-mist** (`mix-blend-mode: multiply`) cho ảnh sản phẩm nền trắng và **pearl capsule** sáng cho logo thương hiệu tối trên nền Dark.
  - Định dạng `white-space: nowrap; font-variant-numeric: tabular-nums;` cho giá tiền và KPI tránh rớt dòng.
- **Khôi phục & nâng cấp toàn bộ hiệu ứng 3D & Chuyển động 60fps:**
  - Three.js Hero kết hợp **GLSL Aurora Dome**, **260 hạt sao bokeh**, **tinh thể Icosahedron wireframe xoay**, **vòng quỹ đạo Comet-Arc**, **lưới phối cảnh** và các badge lơ lửng.
  - Đồng bộ GSAP ScrollTrigger, 3D Hover Tilt, PixelFX, OTP orbit, drawer/dialog slide và biểu đồ sống Admin.
  - Điều khiển chuyển động bằng cờ ứng dụng `html[data-motion="on|off"]` (mặc định bật, cho phép opt-out qua `localStorage`) nên không bị đóng băng trên Windows tắt `MinAnimate` (`prefers-reduced-motion: reduce`).
- **Hóa đơn HTML gửi Email tự động sau khi đặt hàng:**
  - Tái cấu trúc `Models/SmtpConfigHelper.cs` với `SendHtmlEmail` và `SendOrderInvoiceEmail` (bảng HTML responsive, HTML-encode chống XSS, đính kèm VietQR).
  - `Controllers/GioHangController.cs` commit giao dịch DB (`BeginTransaction()`) trước rồi gửi mail **non-blocking** (lỗi SMTP không làm mất đơn hàng); bổ sung action `[HttpPost] GuiLaiHoaDonEmail` kèm nút gửi lại trên `DatHangThanhCong.cshtml` và `ChiTietDonHangKhach.cshtml`.
  - Cập nhật `/Admin/CauHinhEmail` hướng dẫn rõ cách tạo lại Gmail App Password 16 ký tự khi gặp lỗi `535-5.7.8` / `net_io_connectionclosed`.
- **Tài liệu kỹ thuật & Trí nhớ dự án:**
  - `DESIGN.md`: Đặc tả hệ thống thiết kế Sáng/Tối.
  - `.claude/napkin.md`: Sổ tay ghi nhớ các lỗi thực tế và quy ước bất biến.
  - `graphify-out/GRAPH_REPORT.md` & `graphify-out/graph.json`: Bản đồ kiến trúc & ma trận 31 View.

## Bản nâng cấp v2 (Ràng buộc chặt & Cảnh báo trực quan)
- **Sửa lỗi & ràng buộc Admin Thêm/Sửa Sản phẩm:** gán đầy đủ `NgayTao`/`NgayCapNhat`/mặc định, kiểm tra gốc `HinhChinh`, đồng bộ `GiaGoc` & kiểm tra `GiaBan <= GiaGoc` (clamp JS `% giảm` về `0`), giới hạn độ dài `TenMau`/`MoTaNgan`, kiểm tra đuôi & dung lượng upload ảnh (`.png/.jpg/.jpeg/.webp <= 5MB`) và file 3D (`.glb/.gltf <= 40MB`).
- **Quản lý đơn hàng an toàn:** chặn chuyển đơn đã giao ngược về `Chờ xác nhận`/`Đã hủy`; khi khôi phục đơn hủy phải kiểm tra đủ `SoLuongTon` của mọi sản phẩm trước khi trừ kho.
- **Ràng buộc khuyến mãi:** kiểm tra `GiaTriGiam > 0`, phần trăm `<= 100`, `SoLuongMa >= DaSuDung`, `NgayKetThuc >= NgayBatDau`.
- **Cảnh báo trực quan:** banner `TempData["Warning"]` (Amber) trên `_LayoutAdmin.cshtml` và cảnh báo inline trên `ThemSanPham.cshtml` khi `GiaBan > GiaGoc` hoặc tồn kho `<= 5`.

## Hướng dẫn chạy local
1. Restore CSDL từ `QL_CuaHangDienThoai.sql` vào SQL Server / `(localdb)\MSSQLLocalDB` (`QL_CuaHangDienThoai`).
2. Sao chép `Đồ án nhóm 7/App_Data/smtp-settings.example.json` thành `smtp-settings.json` hoặc cấu hình trực tiếp tại trang `/Admin/CauHinhEmail` (tuyệt đối không commit file chứa mật khẩu thật).
3. Mở solution bằng Visual Studio, build (Debug/Release **0 errors, 0 warnings**) và chạy IIS Express.
4. **Tài khoản demo:**
   - Quản trị viên: `admin` / `123456`
   - Khách hàng: `khachhang1` / `123456`
