# PhoneStore Pro — Website Quản Lý & Bán Điện Thoại Di Động

Đồ án cuối kỳ học phần **Lập trình Web (ASP.NET MVC 5)** — Khoa Công nghệ Thông tin, Trường Đại học Công Thương TP.HCM (HUIT).

## Thành viên thực hiện (Nhóm 7)
- **Dương Thành Phát** (2001240353) — Nhóm trưởng
- **Cao Tấn Phát** (2001240352)
- **Lê Tấn Phát** (2001240356)

## Tính năng chính
### Phía Khách hàng
- Trang chủ, danh mục đa cấp, tìm kiếm tiếng Việt không dấu & lọc đa tiêu chí.
- Xem chi tiết sản phẩm kèm mô hình **3D tương tác (`.glb`)** và công cụ so sánh thông số kỹ thuật.
- Giỏ hàng không tải lại trang (AJAX), áp dụng mã khuyến mãi và thanh toán **VietQR / MoMo / COD**.
- Đăng ký, đăng nhập, quên mật khẩu & xác thực OTP qua Gmail SMTP.
- Trợ lý ảo tư vấn sản phẩm tích hợp **Gemini AI** (fallback thông minh theo dữ liệu CSDL khi chưa cấu hình API key).
- Tra cứu đơn hàng, góp ý hệ thống & trang thử nghiệm **RESTful Web API**.

### Phía Quản trị (Admin Dashboard)
- Thống kê doanh thu đa chỉ số (7 ngày, 30 ngày, theo tháng, theo loại sản phẩm).
- Quản lý CRUD đầy đủ cho Loại sản phẩm, Thương hiệu, Sản phẩm (upload ảnh + model 3D, radio/checkbox thuộc tính, kiểm tra ràng buộc khóa ngoại).
- Quản lý Đơn hàng, in hóa đơn, Khuyến mãi, Tài khoản nhân viên / phân quyền & cấu hình SMTP.

## Bản cập nhật sửa lỗi Admin Thêm/Sửa Sản phẩm
- Gán đầy đủ `NgayTao`, `NgayCapNhat`, `SoLuongDaBan`, `LuotXem`, `DiemDanhGia`, `NhanKhuyenMai`, `CongSac`, `TheSim` khi tạo mới `SanPham`.
- Sửa lỗi kiểm tra ảnh mặc định bằng thuộc tính gốc `HinhChinh` (không bị che khuất bởi getter `HinhAnh`).
- Bổ sung kiểm tra khóa ngoại `MaLoai`/`MaTH`, đồng bộ `GiaGoc` khi bỏ trống và kiểm tra ràng buộc `CK_SanPham_GiaBan` (`GiaBan <= GiaGoc`).
- Cắt an toàn `HinhAnhSanPham.TenMau` tối đa 50 ký tự và `MoTaNgan` tối đa 500 ký tự, kèm `try/catch` EF validation rõ ràng.
- Sửa định dạng giá tiền trên `ThemSanPham.cshtml` theo culture `vi-VN` và thêm `maxAllowedContentLength` trong `Web.config`.

## Công nghệ sử dụng
- **Backend:** C#, ASP.NET MVC 5, ASP.NET Web API 2, Entity Framework 6
- **Database:** SQL Server / LocalDB (`QL_CuaHangDienThoai.sql`)
- **Frontend:** Razor Views, Bootstrap 5, JavaScript/AJAX, Model-Viewer 3D (`.glb`)
- **Tích hợp:** Gemini API, Gmail SMTP OTP, VietQR

## Hướng dẫn chạy
1. Mở SQL Server Management Studio hoặc LocalDB (`(localdb)\MSSQLLocalDB`) và chạy file `QL_CuaHangDienThoai.sql`.
2. Sao chép `Đồ án nhóm 7/App_Data/smtp-settings.example.json` thành `smtp-settings.json` nếu muốn thử gửi mail OTP.
3. Điền `GeminiApiKey` của bạn vào `Đồ án nhóm 7/Web.config` (nếu muốn dùng trợ lý AI trực tuyến).
4. Mở `Đồ án nhóm 7.slnx` bằng Visual Studio, khôi phục NuGet packages (`packages.config`) và nhấn `F5` để chạy.

> **Lưu ý về file 3D lớn:** Hai file mẫu lớn (`iphone18promax.glb`, `iphoneduo.glb` > 22MB) không đưa trực tiếp vào Git commit để giữ repository gọn nhẹ; repository vẫn giữ sẵn `s26ultra.glb` (1.65MB).