# PhoneStore Pro — Website Quản Lý & Bán Điện Thoại Di Động

Đồ án cuối kỳ học phần **Lập trình Web (ASP.NET MVC 5)** — Nhóm 7, HUIT.

## Thành viên
- **Dương Thành Phát** (2001240353) — Nhóm trưởng
- **Cao Tấn Phát** (2001240352)
- **Lê Tấn Phát** (2001240356)

## Bản nâng cấp v2 (Ràng buộc chặt & Cảnh báo trực quan)
- **Sửa lỗi & ràng buộc Admin Thêm/Sửa Sản phẩm:** gán đầy đủ `NgayTao`/`NgayCapNhat`/mặc định, kiểm tra gốc `HinhChinh`, đồng bộ `GiaGoc` & kiểm tra `GiaBan <= GiaGoc`, giới hạn độ dài `TenMau`/`MoTaNgan`, kiểm tra đuôi & dung lượng upload ảnh (`.png/.jpg/.jpeg/.webp <= 5MB`) và file 3D (`.glb/.gltf <= 40MB`).
- **Quản lý đơn hàng an toàn:** chặn chuyển đơn đã giao ngược về `Chờ xác nhận`/`Đã hủy`; khi khôi phục đơn hủy phải kiểm tra đủ `SoLuongTon` của mọi sản phẩm trước khi trừ kho.
- **Ràng buộc khuyến mãi:** kiểm tra `GiaTriGiam > 0`, phần trăm `<= 100`, `SoLuongMa >= DaSuDung`, `NgayKetThuc >= NgayBatDau`.
- **Cảnh báo trực quan:** bổ sung banner `TempData["Warning"]` (Amber) trên `_LayoutAdmin.cshtml` và cảnh báo inline trên `ThemSanPham.cshtml` khi `GiaBan > GiaGoc` hoặc tồn kho `<= 5`.