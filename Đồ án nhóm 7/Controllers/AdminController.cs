using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using Đồ_án_nhóm_7.Models;

namespace Đồ_án_nhóm_7.Controllers
{
    public class AdminController : Controller
    {
        private readonly QL_CuaHangDienThoaiEntities db = new QL_CuaHangDienThoaiEntities();

        private bool KiemTraAdmin()
        {
            return Session["NhanVien"] != null;
        }

        private NhanVien NhanVienHienTai()
        {
            return Session["NhanVien"] as NhanVien;
        }

        private bool LaQuanTriVien()
        {
            var nv = NhanVienHienTai();
            return nv != null && nv.MaQuyen == 1;
        }

        private ActionResult KhongDuQuyenAdmin()
        {
            TempData["Error"] = "Chức năng này chỉ dành cho Quản trị viên (Admin)!";
            return RedirectToAction("Index");
        }

        private ActionResult ChuyenHuongDangNhap()
        {
            TempData["Error"] = "Vui lòng đăng nhập bằng tài khoản Quản trị / Nhân viên bán hàng!";
            return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Request.RawUrl });
        }

        private string TaoBiDanh(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "item-" + DateTime.Now.Ticks;
            string s = input.Trim().ToLower();
            s = Regex.Replace(s, "[áàảãạăắằẳẵặâấầẩẫậ]", "a");
            s = Regex.Replace(s, "[éèẻẽẹêếềểễệ]", "e");
            s = Regex.Replace(s, "[iíìỉĩị]", "i");
            s = Regex.Replace(s, "[óòỏõọôốồổỗộơớờởỡợ]", "o");
            s = Regex.Replace(s, "[úùủũụưứừửữự]", "u");
            s = Regex.Replace(s, "[ýỳỷỹỵ]", "y");
            s = Regex.Replace(s, "[đ]", "d");
            s = Regex.Replace(s, @"[^a-z0-9\s-]", "");
            s = Regex.Replace(s, @"\s+", "-").Trim('-');
            return s;
        }

        // =========================================================================
        // 1. DASHBOARD & THỐNG KÊ DOANH THU (0.5đ - CLO2)
        // =========================================================================
        public ActionResult Index(int? nam)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            int namThongKe = nam ?? DateTime.Now.Year;
            var donHangHopLe = db.DonHangs
                .Where(d => d.TrangThaiDonHang != "Đã hủy")
                .ToList();
            Func<DonHang, bool> laHoanTat = d => d.TrangThaiDonHang == "Đã giao" || d.TrangThaiDonHang == "Đã giao thành công";
            var donHangDaGiao = donHangHopLe.Where(laHoanTat).ToList();

            ViewBag.TongDoanhThu = donHangDaGiao.Any() ? donHangDaGiao.Sum(d => d.TongThanhToan) : 0m;
            ViewBag.TongDonHang = db.DonHangs.Count();
            ViewBag.DonChoXacNhan = db.DonHangs.Count(d => d.TrangThaiDonHang == "Chờ xác nhận");
            ViewBag.DonDaGiao = donHangDaGiao.Count;
            ViewBag.DonDaHuy = db.DonHangs.Count(d => d.TrangThaiDonHang == "Đã hủy");
            ViewBag.TongSanPham = db.SanPhams.Count();
            ViewBag.TongKhachHang = db.KhachHangs.Count();
            ViewBag.TongPhanHoi = db.PhanHoiGopies.Count();
            ViewBag.NamThongKe = namThongKe;

            // Thống kê doanh thu theo tháng
            var tkTheoThang = donHangHopLe
                .GroupBy(d => new { d.NgayDat.Year, d.NgayDat.Month })
                .Select(g => new ThongKeDoanhThuThangVM
                {
                    Nam = g.Key.Year,
                    Thang = g.Key.Month,
                    TongSoDonHang = g.Count(),
                    DonThanhCong = g.Count(laHoanTat),
                    DonDaHuy = 0,
                    DoanhThuThucTe = g.Where(laHoanTat).Sum(x => x.TongThanhToan),
                    TongGiaTriDatHang = g.Sum(x => x.TongThanhToan)
                })
                .OrderBy(x => x.Nam)
                .ThenBy(x => x.Thang)
                .ToList();

            ViewBag.ThongKeThang = tkTheoThang;

            // Đa chỉ số cho biểu đồ động (7 ngày qua, 30 ngày qua, Theo tháng)
            DateTime homNay = DateTime.Today;
            DateTime maxOrderDate = donHangHopLe.Any() ? donHangHopLe.Max(d => d.NgayDat).Date : homNay;

            DateTime anchor7 = donHangHopLe.Any(d => d.NgayDat.Date >= homNay.AddDays(-6) && d.NgayDat.Date <= homNay)
                ? homNay
                : maxOrderDate;
            DateTime anchor30 = donHangHopLe.Any(d => d.NgayDat.Date >= homNay.AddDays(-29) && d.NgayDat.Date <= homNay)
                ? homNay
                : maxOrderDate;

            var labels7 = new List<string>();
            var hoanTat7 = new List<decimal>();
            var tongDat7 = new List<decimal>();
            var dangXuLy7 = new List<decimal>();
            for (int i = 6; i >= 0; i--)
            {
                DateTime day = anchor7.AddDays(-i);
                var dayOrders = donHangHopLe.Where(d => d.NgayDat.Date == day).ToList();
                decimal tong = dayOrders.Sum(d => d.TongThanhToan);
                decimal done = dayOrders.Where(laHoanTat).Sum(d => d.TongThanhToan);
                labels7.Add(day.ToString("dd/MM"));
                hoanTat7.Add(done);
                tongDat7.Add(tong);
                dangXuLy7.Add(Math.Max(0m, tong - done));
            }
            decimal avg7 = tongDat7.Any() ? Math.Round(tongDat7.Average(), 0) : 0m;
            var trungBinh7 = Enumerable.Repeat(avg7, labels7.Count).ToList();

            var labels30 = new List<string>();
            var hoanTat30 = new List<decimal>();
            var tongDat30 = new List<decimal>();
            var dangXuLy30 = new List<decimal>();
            DateTime start30 = anchor30.AddDays(-29);
            for (int b = 0; b < 10; b++)
            {
                DateTime bStart = start30.AddDays(b * 3);
                DateTime bEnd = bStart.AddDays(2);
                var bucketOrders = donHangHopLe.Where(d => d.NgayDat.Date >= bStart && d.NgayDat.Date <= bEnd).ToList();
                decimal tong = bucketOrders.Sum(d => d.TongThanhToan);
                decimal done = bucketOrders.Where(laHoanTat).Sum(d => d.TongThanhToan);
                labels30.Add(bEnd.ToString("dd/MM"));
                hoanTat30.Add(done);
                tongDat30.Add(tong);
                dangXuLy30.Add(Math.Max(0m, tong - done));
            }
            decimal avg30 = tongDat30.Any() ? Math.Round(tongDat30.Average(), 0) : 0m;
            var trungBinh30 = Enumerable.Repeat(avg30, labels30.Count).ToList();

            var labelsThang = tkTheoThang.Select(x => x.Thang.ToString("00") + "/" + x.Nam).ToList();
            var hoanTatThang = tkTheoThang.Select(x => x.DoanhThuThucTe).ToList();
            var tongDatThang = tkTheoThang.Select(x => x.TongGiaTriDatHang).ToList();
            var dangXuLyThang = tkTheoThang.Select(x => Math.Max(0m, x.TongGiaTriDatHang - x.DoanhThuThucTe)).ToList();
            decimal avgThang = tongDatThang.Any() ? Math.Round(tongDatThang.Average(), 0) : 0m;
            var trungBinhThang = Enumerable.Repeat(avgThang, labelsThang.Count).ToList();

            ViewBag.ChartSeriesPayload = new Dictionary<string, object>
            {
                { "d7", new Dictionary<string, object>
                    {
                        { "labels", labels7 },
                        { "hoanTat", hoanTat7 },
                        { "tongDat", tongDat7 },
                        { "dangXuLy", dangXuLy7 },
                        { "trungBinh", trungBinh7 },
                        { "kpiTotal", tongDat7.Sum() },
                        { "eyebrow", "BIỂU ĐỒ DOANH THU 7 NGÀY QUA" },
                        { "badge", "7 ngày • Đa chỉ số" }
                    }
                },
                { "d30", new Dictionary<string, object>
                    {
                        { "labels", labels30 },
                        { "hoanTat", hoanTat30 },
                        { "tongDat", tongDat30 },
                        { "dangXuLy", dangXuLy30 },
                        { "trungBinh", trungBinh30 },
                        { "kpiTotal", tongDat30.Sum() },
                        { "eyebrow", "BIỂU ĐỒ DOANH THU 30 NGÀY QUA" },
                        { "badge", "30 ngày • Đa chỉ số" }
                    }
                },
                { "month", new Dictionary<string, object>
                    {
                        { "labels", labelsThang },
                        { "hoanTat", hoanTatThang },
                        { "tongDat", tongDatThang },
                        { "dangXuLy", dangXuLyThang },
                        { "trungBinh", trungBinhThang },
                        { "kpiTotal", tongDatThang.Sum() },
                        { "eyebrow", "BIỂU ĐỒ DOANH THU THEO THÁNG" },
                        { "badge", "Theo tháng • Đa chỉ số" }
                    }
                }
            };

            // Thống kê doanh thu theo loại sản phẩm (từ View v_ThongKeDoanhThuTheoLoai)
            var tkTheoLoai = db.v_ThongKeDoanhThuTheoLoai
                .OrderByDescending(v => v.TongDoanhThu)
                .ToList();
            ViewBag.ThongKeLoai = tkTheoLoai;

            // Top sản phẩm bán chạy
            ViewBag.TopSanPham = db.SanPhams
                .Include(s => s.ThuongHieu)
                .Include(s => s.LoaiSanPham)
                .OrderByDescending(s => s.SoLuongDaBan)
                .Take(6)
                .ToList();

            // Sản phẩm sắp hết hàng (SoLuongTon <= 10)
            ViewBag.SanPhamSapHet = db.SanPhams
                .Where(s => s.SoLuongTon <= 10)
                .OrderBy(s => s.SoLuongTon)
                .Take(6)
                .ToList();

            // Đơn hàng mới nhất
            ViewBag.DonHangMoi = db.DonHangs
                .Include(d => d.KhachHang)
                .OrderByDescending(d => d.NgayDat)
                .Take(6)
                .ToList();

            return View();
        }

        // =========================================================================
        // 2. QUẢN LÝ BẢNG LOẠI SẢN PHẨM (0.5đ - CLO1: Thêm, xóa, sửa, hiển thị, chi tiết, tìm kiếm, sắp xếp A-Z/Z-A)
        // =========================================================================
        public ActionResult DanhSachLoai(string txt_Search = "", string sortBy = "")
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            string key = (txt_Search ?? "").Trim();
            var query = db.LoaiSanPhams
                .Include(l => l.LoaiSanPham2)
                .Include(l => l.SanPhams)
                .AsQueryable();

            if (!string.IsNullOrEmpty(key))
            {
                query = query.Where(l => l.TenLoai.Contains(key) || l.BiDanh.Contains(key) || (l.MoTa != null && l.MoTa.Contains(key)));
            }

            switch (sortBy)
            {
                case "name_asc":
                    query = query.OrderBy(l => l.TenLoai);
                    break;
                case "name_desc":
                    query = query.OrderByDescending(l => l.TenLoai);
                    break;
                case "count_desc":
                    query = query.OrderByDescending(l => l.SanPhams.Count);
                    break;
                default:
                    query = query.OrderBy(l => l.MaLoaiCha ?? l.MaLoai).ThenBy(l => l.ThuTuHienThi);
                    break;
            }

            ViewBag.SearchKeyword = key;
            ViewBag.CurrentSort = sortBy;
            return View(query.ToList());
        }

        public ActionResult ChiTietLoai(int id, string sortBy = "")
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var loai = db.LoaiSanPhams
                .Include(l => l.LoaiSanPham1)
                .Include(l => l.LoaiSanPham2)
                .Include(l => l.SanPhams.Select(s => s.ThuongHieu))
                .FirstOrDefault(l => l.MaLoai == id);

            if (loai == null)
            {
                return HttpNotFound();
            }

            // Lấy cả sản phẩm thuộc danh mục con nếu đây là danh mục cha
            var ids = loai.LoaiSanPham1 != null ? loai.LoaiSanPham1.Select(c => c.MaLoai).ToList() : new List<int>();
            ids.Add(loai.MaLoai);

            var dsSP = db.SanPhams
                .Include(s => s.ThuongHieu)
                .Include(s => s.LoaiSanPham)
                .Where(s => ids.Contains(s.MaLoai))
                .AsQueryable();

            switch (sortBy)
            {
                case "name_asc":
                    dsSP = dsSP.OrderBy(s => s.TenSP);
                    break;
                case "name_desc":
                    dsSP = dsSP.OrderByDescending(s => s.TenSP);
                    break;
                case "price_asc":
                    dsSP = dsSP.OrderBy(s => s.GiaBan);
                    break;
                case "price_desc":
                    dsSP = dsSP.OrderByDescending(s => s.GiaBan);
                    break;
                default:
                    dsSP = dsSP.OrderByDescending(s => s.MaSP);
                    break;
            }

            ViewBag.CurrentSort = sortBy;
            ViewBag.SanPhamThuocLoai = dsSP.ToList();
            return View(loai);
        }

        [HttpGet]
        public ActionResult ThemLoai()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            ViewBag.MaLoaiCha = new SelectList(
                db.LoaiSanPhams.Where(l => l.MaLoaiCha == null).OrderBy(l => l.ThuTuHienThi).ToList(),
                "MaLoai", "TenLoai");
            return View(new LoaiSanPham { TrangThai = true, ThuTuHienThi = 1, IconClass = "fa-solid fa-mobile-screen" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemLoai(LoaiSanPham model)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            if (string.IsNullOrWhiteSpace(model.TenLoai))
            {
                ViewBag.Error = "Tên loại sản phẩm không được để trống!";
                ViewBag.MaLoaiCha = new SelectList(db.LoaiSanPhams.Where(l => l.MaLoaiCha == null), "MaLoai", "TenLoai", model.MaLoaiCha);
                return View(model);
            }

            string tenTrim = model.TenLoai.Trim();
            // Kiểm tra trùng tên loại (theo chuẩn Tuan08_DuongThanhPhat)
            int dem = db.LoaiSanPhams.Count(l => l.TenLoai.ToLower() == tenTrim.ToLower());
            if (dem >= 1)
            {
                ViewBag.Error = "Tên loại sản phẩm \"" + tenTrim + "\" đã tồn tại!";
                ViewBag.ThongBao = "Tên loại sản phẩm \"" + tenTrim + "\" đã tồn tại!";
                ViewBag.MaLoaiCha = new SelectList(db.LoaiSanPhams.Where(l => l.MaLoaiCha == null), "MaLoai", "TenLoai", model.MaLoaiCha);
                return View(model);
            }

            model.TenLoai = tenTrim;
            string biDanhGoc = string.IsNullOrWhiteSpace(model.BiDanh) ? TaoBiDanh(tenTrim) : TaoBiDanh(model.BiDanh);
            if (db.LoaiSanPhams.Any(l => l.BiDanh == biDanhGoc))
            {
                biDanhGoc += "-" + DateTime.Now.ToString("mmss");
            }
            model.BiDanh = biDanhGoc;
            model.IconClass = string.IsNullOrWhiteSpace(model.IconClass) ? "fa-solid fa-mobile-screen" : model.IconClass.Trim();

            db.LoaiSanPhams.Add(model);
            db.SaveChanges();

            TempData["Success"] = "Đã thêm loại sản phẩm \"" + model.TenLoai + "\" thành công!";
            return RedirectToAction("DanhSachLoai");
        }

        [HttpGet]
        public ActionResult SuaLoai(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var loai = db.LoaiSanPhams.Find(id);
            if (loai == null)
            {
                TempData["Error"] = "Không tìm thấy loại sản phẩm!";
                return RedirectToAction("DanhSachLoai");
            }

            ViewBag.MaLoaiCha = new SelectList(
                db.LoaiSanPhams.Where(l => l.MaLoaiCha == null && l.MaLoai != id).OrderBy(l => l.ThuTuHienThi).ToList(),
                "MaLoai", "TenLoai", loai.MaLoaiCha);

            return View(loai);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaLoai(LoaiSanPham model)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var loai = db.LoaiSanPhams.Find(model.MaLoai);
            if (loai == null)
            {
                TempData["Error"] = "Không tìm thấy loại sản phẩm!";
                return RedirectToAction("DanhSachLoai");
            }

            if (string.IsNullOrWhiteSpace(model.TenLoai))
            {
                ViewBag.Error = "Tên loại sản phẩm không được để trống!";
                ViewBag.MaLoaiCha = new SelectList(db.LoaiSanPhams.Where(l => l.MaLoaiCha == null && l.MaLoai != model.MaLoai), "MaLoai", "TenLoai", model.MaLoaiCha);
                return View(model);
            }

            string tenTrim = model.TenLoai.Trim();
            // Kiểm tra trùng tên loại với loại khác (theo chuẩn Tuan08_DuongThanhPhat)
            int dem = db.LoaiSanPhams.Count(l => l.MaLoai != model.MaLoai && l.TenLoai.ToLower() == tenTrim.ToLower());
            if (dem >= 1)
            {
                ViewBag.Error = "Tên loại sản phẩm \"" + tenTrim + "\" đã tồn tại!";
                ViewBag.ThongBao = "Tên loại sản phẩm \"" + tenTrim + "\" đã tồn tại!";
                ViewBag.MaLoaiCha = new SelectList(db.LoaiSanPhams.Where(l => l.MaLoaiCha == null && l.MaLoai != model.MaLoai), "MaLoai", "TenLoai", model.MaLoaiCha);
                return View(model);
            }

            if (model.MaLoaiCha == model.MaLoai)
            {
                model.MaLoaiCha = null;
            }

            loai.TenLoai = tenTrim;
            loai.BiDanh = string.IsNullOrWhiteSpace(model.BiDanh) ? TaoBiDanh(tenTrim) : TaoBiDanh(model.BiDanh);
            loai.MaLoaiCha = model.MaLoaiCha;
            loai.IconClass = model.IconClass;
            loai.MoTa = model.MoTa;
            loai.ThuTuHienThi = model.ThuTuHienThi;
            loai.TrangThai = model.TrangThai;

            db.SaveChanges();
            TempData["Success"] = "Đã cập nhật loại sản phẩm \"" + loai.TenLoai + "\" thành công!";
            return RedirectToAction("DanhSachLoai");
        }

        // Hỗ trợ cả GET (link Delete trực tiếp như Tuan08_DuongThanhPhat) và POST
        public ActionResult XoaLoai(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var loai = db.LoaiSanPhams.Find(id);
            if (loai == null)
            {
                TempData["Error"] = "Không tìm thấy loại sản phẩm cần xóa!";
                TempData["TB"] = "Không tìm thấy loại sản phẩm cần xóa!";
                return RedirectToAction("DanhSachLoai");
            }

            // Kiểm tra còn danh mục con không
            int soDanhMucCon = db.LoaiSanPhams.Count(l => l.MaLoaiCha == id);
            if (soDanhMucCon > 0)
            {
                string msgCon = "Xóa thất bại, ràng buộc khóa ngoại: Danh mục \"" + loai.TenLoai + "\" đang có " + soDanhMucCon + " danh mục con trực thuộc!";
                TempData["Error"] = msgCon;
                TempData["TB"] = msgCon;
                return RedirectToAction("DanhSachLoai");
            }

            // Kiểm tra còn sản phẩm thuộc loại này không (Khi xóa hết sản phẩm thuộc loại này -> dem == 0 -> cho phép xóa loại)
            int dem = db.SanPhams.Where(s => s.MaLoai == id).Count();
            if (dem == 0)
            {
                string tenDaXoa = loai.TenLoai;
                db.LoaiSanPhams.Remove(loai);
                db.SaveChanges();

                TempData["Success"] = "Xóa thành công loại sản phẩm \"" + tenDaXoa + "\"!";
                TempData["TB"] = "Xóa thành công loại sản phẩm " + tenDaXoa + "!";
            }
            else
            {
                string msgFK = "Xóa thất bại, ràng buộc khóa ngoại: Đang có " + dem + " sản phẩm thuộc loại \"" + loai.TenLoai + "\". Hãy xóa hết sản phẩm thuộc loại này trước!";
                TempData["Error"] = msgFK;
                TempData["TB"] = msgFK;
            }

            return RedirectToAction("DanhSachLoai");
        }

        // =========================================================================
        // 3. QUẢN LÝ THƯƠNG HIỆU (HÃNG ĐIỆN THOẠI)
        // =========================================================================
        public ActionResult DanhSachThuongHieu()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dsTH = db.ThuongHieux
                .Include(t => t.SanPhams)
                .OrderBy(t => t.ThuTuHienThi)
                .ToList();
            return View(dsTH);
        }

        [HttpGet]
        public ActionResult ThemThuongHieu()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            return View(new ThuongHieu { TrangThai = true, ThuTuHienThi = 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemThuongHieu(ThuongHieu model, HttpPostedFileBase LogoUpload)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            if (string.IsNullOrWhiteSpace(model.TenTH))
            {
                ViewBag.Error = "Tên thương hiệu không được để trống!";
                return View(model);
            }

            string tenTrim = model.TenTH.Trim();
            if (db.ThuongHieux.Any(t => t.TenTH.ToLower() == tenTrim.ToLower()))
            {
                ViewBag.Error = "Thương hiệu \"" + tenTrim + "\" đã tồn tại!";
                return View(model);
            }

            model.TenTH = tenTrim;
            model.BiDanh = string.IsNullOrWhiteSpace(model.BiDanh) ? TaoBiDanh(tenTrim) : TaoBiDanh(model.BiDanh);

            if (LogoUpload != null && LogoUpload.ContentLength > 0)
            {
                string ext = Path.GetExtension(LogoUpload.FileName);
                string fileName = model.BiDanh + "-" + DateTime.Now.ToString("HHmmss") + ext;
                string folder = Server.MapPath("~/Images/brand");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                LogoUpload.SaveAs(Path.Combine(folder, fileName));
                model.HinhLogo = fileName;
            }

            db.ThuongHieux.Add(model);
            db.SaveChanges();

            TempData["Success"] = "Đã thêm thương hiệu \"" + model.TenTH + "\" thành công!";
            return RedirectToAction("DanhSachThuongHieu");
        }

        [HttpGet]
        public ActionResult SuaThuongHieu(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            var th = db.ThuongHieux.Find(id);
            if (th == null) return RedirectToAction("DanhSachThuongHieu");
            return View(th);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaThuongHieu(ThuongHieu model, HttpPostedFileBase LogoUpload)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            var th = db.ThuongHieux.Find(model.MaTH);
            if (th == null) return RedirectToAction("DanhSachThuongHieu");

            string tenTrim = (model.TenTH ?? "").Trim();
            if (string.IsNullOrWhiteSpace(tenTrim))
            {
                ViewBag.Error = "Tên thương hiệu không được để trống!";
                return View(model);
            }

            if (db.ThuongHieux.Any(t => t.MaTH != model.MaTH && t.TenTH.ToLower() == tenTrim.ToLower()))
            {
                ViewBag.Error = "Tên thương hiệu \"" + tenTrim + "\" đã trùng với thương hiệu khác!";
                return View(model);
            }

            th.TenTH = tenTrim;
            th.BiDanh = string.IsNullOrWhiteSpace(model.BiDanh) ? TaoBiDanh(tenTrim) : TaoBiDanh(model.BiDanh);
            th.QuocGia = model.QuocGia;
            th.MoTa = model.MoTa;
            th.ThuTuHienThi = model.ThuTuHienThi;
            th.TrangThai = model.TrangThai;

            if (LogoUpload != null && LogoUpload.ContentLength > 0)
            {
                string ext = Path.GetExtension(LogoUpload.FileName);
                string fileName = th.BiDanh + "-" + DateTime.Now.ToString("HHmmss") + ext;
                string folder = Server.MapPath("~/Images/brand");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                LogoUpload.SaveAs(Path.Combine(folder, fileName));
                th.HinhLogo = fileName;
            }

            db.SaveChanges();
            TempData["Success"] = "Cập nhật thương hiệu \"" + th.TenTH + "\" thành công!";
            return RedirectToAction("DanhSachThuongHieu");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaThuongHieu(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            var th = db.ThuongHieux.Find(id);
            if (th == null) return RedirectToAction("DanhSachThuongHieu");

            int soSP = db.SanPhams.Count(s => s.MaTH == id);
            if (soSP > 0)
            {
                TempData["Error"] = "Không thể xóa thương hiệu \"" + th.TenTH + "\" vì đang có " + soSP + " sản phẩm thuộc hãng này!";
                return RedirectToAction("DanhSachThuongHieu");
            }

            string ten = th.TenTH;
            db.ThuongHieux.Remove(th);
            db.SaveChanges();
            TempData["Success"] = "Đã xóa thương hiệu \"" + ten + "\" thành công!";
            return RedirectToAction("DanhSachThuongHieu");
        }

        // =========================================================================
        // 4. QUẢN LÝ BẢNG SẢN PHẨM (1.0đ - CLO2: Thêm, xóa, sửa, Hình, Loại, Radio, Checkbox, Sắp xếp A-Z/Z-A)
        // =========================================================================
        public ActionResult DanhSachSanPham(string tuKhoa, int? maLoai, int? maTH, string sortBy = "")
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var query = db.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(s =>
                    s.TenSP.ToLower().Contains(kw) ||
                    s.MaSKU.ToLower().Contains(kw) ||
                    (s.LoaiSanPham != null && s.LoaiSanPham.TenLoai.ToLower().Contains(kw)) ||
                    (s.ThuongHieu != null && s.ThuongHieu.TenTH.ToLower().Contains(kw)));
            }

            if (maLoai.HasValue && maLoai.Value > 0)
            {
                var loaiCon = db.LoaiSanPhams.Where(l => l.MaLoaiCha == maLoai.Value).Select(l => l.MaLoai).ToList();
                loaiCon.Add(maLoai.Value);
                query = query.Where(s => loaiCon.Contains(s.MaLoai));
            }

            if (maTH.HasValue && maTH.Value > 0)
            {
                query = query.Where(s => s.MaTH == maTH.Value);
            }

            switch (sortBy)
            {
                case "name_asc":
                    query = query.OrderBy(s => s.TenSP);
                    break;
                case "name_desc":
                    query = query.OrderByDescending(s => s.TenSP);
                    break;
                case "cat_asc":
                    query = query.OrderBy(s => s.LoaiSanPham.TenLoai);
                    break;
                case "cat_desc":
                    query = query.OrderByDescending(s => s.LoaiSanPham.TenLoai);
                    break;
                case "price_asc":
                    query = query.OrderBy(s => s.GiaBan);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(s => s.GiaBan);
                    break;
                default:
                    query = query.OrderByDescending(s => s.MaSP);
                    break;
            }

            ViewBag.TuKhoa = (tuKhoa ?? "").Trim();
            ViewBag.CurrentSort = sortBy;
            ViewBag.SelectedMaLoai = maLoai;
            ViewBag.SelectedMaTH = maTH;
            ViewBag.MaLoai = new SelectList(db.LoaiSanPhams.OrderBy(l => l.ThuTuHienThi), "MaLoai", "TenLoai", maLoai);
            ViewBag.MaTH = new SelectList(db.ThuongHieux.OrderBy(t => t.ThuTuHienThi), "MaTH", "TenTH", maTH);

            var dsSP = query.ToList();
            return View(dsSP);
        }

        private void NapDanhMucChoSanPham(int? maLoai = null, int? maTH = null)
        {
            // Hiển thị rõ phân cấp Cha » Con trong Dropdown Loại sản phẩm
            var allCats = db.LoaiSanPhams.OrderBy(l => l.MaLoaiCha ?? l.MaLoai).ThenBy(l => l.ThuTuHienThi).ToList();
            var items = allCats.Select(c => new
            {
                MaLoai = c.MaLoai,
                TenHienThi = c.MaLoaiCha == null
                    ? "📁 " + c.TenLoai
                    : "   ↳ " + c.TenLoai
            }).ToList();

            ViewBag.MaLoai = new SelectList(items, "MaLoai", "TenHienThi", maLoai);
            ViewBag.MaTH = new SelectList(db.ThuongHieux.OrderBy(t => t.ThuTuHienThi).ToList(), "MaTH", "TenTH", maTH);
        }

        [HttpGet]
        public ActionResult ThemSanPham()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            NapDanhMucChoSanPham();
            var model = new SanPham
            {
                HeDieuHanh = "Android 14",
                RAM = "8GB",
                BoNhoTrong = "256GB",
                BaoHanh = "12 tháng chính hãng",
                SoLuongTon = 25,
                SanPhamMoi = true,
                SanPhamHot = false,
                TraGop0PhanTram = true,
                HoTro5G = true,
                TrangThai = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult ThemSanPham(SanPham model, HttpPostedFileBase HinhAnhUpload, HttpPostedFileBase Model3DUpload, string[] TinhNangExtra)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            if (string.IsNullOrWhiteSpace(model.TenSP) || string.IsNullOrWhiteSpace(model.MaSKU))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Tên sản phẩm và Mã SKU!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (!db.LoaiSanPhams.Any(l => l.MaLoai == model.MaLoai))
            {
                ViewBag.Error = "Loại sản phẩm được chọn không hợp lệ hoặc không tồn tại!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (!db.ThuongHieux.Any(t => t.MaTH == model.MaTH))
            {
                ViewBag.Error = "Thương hiệu được chọn không hợp lệ hoặc không tồn tại!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            string tenTrim = model.TenSP.Trim();
            string skuTrim = model.MaSKU.Trim().ToUpper();
            if (tenTrim.Length > 200) tenTrim = tenTrim.Substring(0, 200);
            if (skuTrim.Length > 50) skuTrim = skuTrim.Substring(0, 50);

            // Kiểm tra trùng Tên sản phẩm
            if (db.SanPhams.Any(s => s.TenSP.ToLower() == tenTrim.ToLower()))
            {
                ViewBag.Error = "Tên sản phẩm \"" + tenTrim + "\" đã tồn tại trong CSDL! Không được thêm trùng tên.";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            // Kiểm tra trùng Mã SKU
            if (db.SanPhams.Any(s => s.MaSKU.ToUpper() == skuTrim))
            {
                ViewBag.Error = "Mã SKU \"" + skuTrim + "\" đã tồn tại! Vui lòng nhập mã SKU khác.";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (model.GiaBan < 0 || model.GiaGoc < 0)
            {
                ViewBag.Error = "Giá bán và giá gốc không được âm!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (model.GiaGoc == 0 && model.GiaBan > 0)
            {
                model.GiaGoc = model.GiaBan;
            }

            if (model.GiaBan > model.GiaGoc)
            {
                ViewBag.Error = "Giá bán ưu đãi không được lớn hơn giá gốc niêm yết!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (model.SoLuongTon < 0)
            {
                ViewBag.Error = "Số lượng tồn kho không được âm!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (model.DiemAnTuTu < 0)
            {
                model.DiemAnTuTu = 0;
            }

            model.TenSP = tenTrim;
            model.MaSKU = skuTrim;

            string biDanh = TaoBiDanh(tenTrim);
            if (biDanh.Length > 190) biDanh = biDanh.Substring(0, 190);
            if (db.SanPhams.Any(s => s.BiDanh == biDanh))
            {
                biDanh += "-" + DateTime.Now.ToString("mmss");
            }
            if (biDanh.Length > 200) biDanh = biDanh.Substring(0, 200);
            model.BiDanh = biDanh;

            // Upload hình ảnh sản phẩm (lưu vào ~/Images/product) — kiểm tra định dạng & dung lượng
            if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
            {
                string ext = (Path.GetExtension(HinhAnhUpload.FileName) ?? "").ToLowerInvariant();
                var allowedImg = new[] { ".png", ".jpg", ".jpeg", ".webp" };
                if (!allowedImg.Contains(ext))
                {
                    ViewBag.Error = "Định dạng ảnh không hợp lệ! Chỉ chấp nhận .png, .jpg, .jpeg, .webp.";
                    NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                    return View(model);
                }
                if (HinhAnhUpload.ContentLength > 5 * 1024 * 1024)
                {
                    ViewBag.Error = "Dung lượng ảnh vượt quá 5MB! Vui lòng nén hoặc chọn ảnh nhẹ hơn.";
                    NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                    return View(model);
                }
                string fileName = biDanh + "-" + DateTime.Now.ToString("HHmmss") + ext;
                string folder = Server.MapPath("~/Images/product");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                string fullPath = Path.Combine(folder, fileName);
                HinhAnhUpload.SaveAs(fullPath);

                model.HinhChinh = fileName;
            }
            else if (string.IsNullOrWhiteSpace(model.HinhChinh))
            {
                // Kiểm tra trực tiếp HinhChinh (không dùng getter HinhAnh vì getter luôn trả về ảnh mặc định)
                model.HinhChinh = "iphone-16-pro-max.png";
            }
            else
            {
                model.HinhChinh = model.HinhAnh.Trim();
            }

            // Upload file mô hình 3D (.glb / .gltf) vào ~/Content/Models3D — kiểm tra định dạng & dung lượng
            if (Model3DUpload != null && Model3DUpload.ContentLength > 0)
            {
                string ext3d = (Path.GetExtension(Model3DUpload.FileName) ?? "").ToLowerInvariant();
                if (ext3d != ".glb" && ext3d != ".gltf")
                {
                    ViewBag.Error = "Định dạng mô hình 3D không hợp lệ! Chỉ chấp nhận .glb hoặc .gltf.";
                    NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                    return View(model);
                }
                if (Model3DUpload.ContentLength > 40 * 1024 * 1024)
                {
                    ViewBag.Error = "File mô hình 3D vượt quá 40MB!";
                    NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                    return View(model);
                }
                string file3dName = biDanh + ext3d;
                string folder3d = Server.MapPath("~/Content/Models3D");
                if (!Directory.Exists(folder3d)) Directory.CreateDirectory(folder3d);
                Model3DUpload.SaveAs(Path.Combine(folder3d, file3dName));
                model.Model3D_Path = "/Content/Models3D/" + file3dName;
            }
            else if (string.IsNullOrWhiteSpace(model.Model3D_Path))
            {
                model.Model3D_Path = "/Content/Models3D/iphone18promax.glb";
            }

            // Ghép các checkbox tính năng nổi bật bổ sung vào mô tả ngắn nếu có chọn (giới hạn 500 ký tự)
            if (TinhNangExtra != null && TinhNangExtra.Length > 0)
            {
                string extraStr = " [Tính năng: " + string.Join(", ", TinhNangExtra) + "]";
                if (string.IsNullOrWhiteSpace(model.MoTaNgan))
                    model.MoTaNgan = extraStr.Trim();
                else if (!model.MoTaNgan.Contains("[Tính năng:"))
                    model.MoTaNgan = model.MoTaNgan.Trim() + extraStr;
            }
            if (model.MoTaNgan != null && model.MoTaNgan.Length > 500)
            {
                model.MoTaNgan = model.MoTaNgan.Substring(0, 500);
            }

            // Khởi tạo đầy đủ các cột NOT NULL / mặc định cho bảng SanPham
            model.NgayTao = DateTime.Now;
            model.NgayCapNhat = DateTime.Now;
            model.SoLuongDaBan = 0;
            model.LuotXem = 0;
            model.DiemDanhGia = 5.00m;
            model.SoLuotDanhGia = 0;
            if (string.IsNullOrWhiteSpace(model.NhanKhuyenMai))
                model.NhanKhuyenMai = model.SanPhamHot ? "giamgia" : "moiramat";
            if (string.IsNullOrWhiteSpace(model.CongSac))
                model.CongSac = "USB-C";
            if (string.IsNullOrWhiteSpace(model.TheSim))
                model.TheSim = "2 SIM 5G";

            try
            {
                db.SanPhams.Add(model);
                db.SaveChanges();

                // Lấy màu sắc đầu tiên và cắt <= 50 ký tự để tránh lỗi tràn cột HinhAnhSanPham.TenMau (nvarchar(50))
                string mauChinh = "Mặc định";
                if (!string.IsNullOrWhiteSpace(model.MauSac))
                {
                    var dau = model.MauSac.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(m => m.Trim())
                        .FirstOrDefault(m => !string.IsNullOrEmpty(m));
                    if (!string.IsNullOrEmpty(dau))
                        mauChinh = dau;
                }
                if (mauChinh.Length > 50)
                    mauChinh = mauChinh.Substring(0, 50);

                // Tự động thêm 1 bản ghi vào HinhAnhSanPham
                db.HinhAnhSanPhams.Add(new HinhAnhSanPham
                {
                    MaSP = model.MaSP,
                    DuongDan = model.HinhChinh,
                    TenMau = mauChinh,
                    LaAnhChinh = true,
                    ThuTu = 1
                });
                db.SaveChanges();

                TempData["Success"] = "Đã thêm sản phẩm \"" + model.TenSP + "\" thành công!";
                if (model.SoLuongTon <= 5)
                {
                    TempData["Warning"] = "Cảnh báo tồn kho thấp: Sản phẩm \"" + model.TenSP + "\" chỉ có " + model.SoLuongTon + " máy trong kho.";
                }
                return RedirectToAction("DanhSachSanPham");
            }
            catch (DbEntityValidationException ex)
            {
                var errs = ex.EntityValidationErrors
                    .SelectMany(e => e.ValidationErrors)
                    .Select(e => e.PropertyName + ": " + e.ErrorMessage);
                ViewBag.Error = "Dữ liệu sản phẩm không hợp lệ: " + string.Join("; ", errs);
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }
            catch (Exception ex)
            {
                var inner = ex;
                while (inner.InnerException != null) inner = inner.InnerException;
                ViewBag.Error = "Không thể lưu sản phẩm vào CSDL: " + inner.Message;
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult SuaSanPham(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var sp = db.SanPhams.Find(id);
            if (sp == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm!";
                return RedirectToAction("DanhSachSanPham");
            }

            NapDanhMucChoSanPham(sp.MaLoai, sp.MaTH);
            return View(sp);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult SuaSanPham(SanPham model, HttpPostedFileBase HinhAnhUpload, HttpPostedFileBase Model3DUpload, string[] TinhNangExtra)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var sp = db.SanPhams.Find(model.MaSP);
            if (sp == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm!";
                return RedirectToAction("DanhSachSanPham");
            }

            if (string.IsNullOrWhiteSpace(model.TenSP) || string.IsNullOrWhiteSpace(model.MaSKU))
            {
                ViewBag.Error = "Tên sản phẩm và Mã SKU không được để trống!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            string tenTrim = model.TenSP.Trim();
            string skuTrim = model.MaSKU.Trim().ToUpper();
            if (tenTrim.Length > 200) tenTrim = tenTrim.Substring(0, 200);
            if (skuTrim.Length > 50) skuTrim = skuTrim.Substring(0, 50);

            if (!db.LoaiSanPhams.Any(l => l.MaLoai == model.MaLoai))
            {
                ViewBag.Error = "Loại sản phẩm được chọn không hợp lệ hoặc không tồn tại!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (!db.ThuongHieux.Any(t => t.MaTH == model.MaTH))
            {
                ViewBag.Error = "Thương hiệu được chọn không hợp lệ hoặc không tồn tại!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (model.GiaBan < 0 || model.GiaGoc < 0)
            {
                ViewBag.Error = "Giá bán và giá gốc không được âm!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (model.GiaGoc == 0 && model.GiaBan > 0)
            {
                model.GiaGoc = model.GiaBan;
            }

            if (model.GiaBan > model.GiaGoc)
            {
                ViewBag.Error = "Giá bán ưu đãi không được lớn hơn giá gốc niêm yết!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            if (model.SoLuongTon < 0)
            {
                ViewBag.Error = "Số lượng tồn kho không được âm!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            // Kiểm tra trùng Tên SP với sản phẩm khác
            if (db.SanPhams.Any(s => s.MaSP != model.MaSP && s.TenSP.ToLower() == tenTrim.ToLower()))
            {
                ViewBag.Error = "Tên sản phẩm \"" + tenTrim + "\" đã bị trùng với sản phẩm khác!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            // Kiểm tra trùng Mã SKU với sản phẩm khác
            if (db.SanPhams.Any(s => s.MaSP != model.MaSP && s.MaSKU.ToUpper() == skuTrim))
            {
                ViewBag.Error = "Mã SKU \"" + skuTrim + "\" đã bị trùng với sản phẩm khác!";
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }

            sp.TenSP = tenTrim;
            sp.MaSKU = skuTrim;
            sp.MaLoai = model.MaLoai;
            sp.MaTH = model.MaTH;
            sp.GiaGoc = model.GiaGoc;
            sp.GiaBan = model.GiaBan;
            sp.PhanTramGiam = model.PhanTramGiam;
            sp.SoLuongTon = model.SoLuongTon;
            sp.ManHinh = model.ManHinh;
            sp.HeDieuHanh = model.HeDieuHanh;
            sp.Chipset = model.Chipset;
            sp.RAM = model.RAM;
            sp.BoNhoTrong = model.BoNhoTrong;
            sp.CameraSau = model.CameraSau;
            sp.CameraTruoc = model.CameraTruoc;
            sp.Pin = model.Pin;
            sp.MauSac = model.MauSac;
            sp.TrongLuong = model.TrongLuong;
            sp.ChatLieu = model.ChatLieu;
            sp.ChongNuoc = model.ChongNuoc;
            sp.BaoHanh = model.BaoHanh;
            sp.DiemAnTuTu = model.DiemAnTuTu < 0 ? 0 : model.DiemAnTuTu;
            sp.SanPhamMoi = model.SanPhamMoi;
            sp.SanPhamHot = model.SanPhamHot;
            sp.TraGop0PhanTram = model.TraGop0PhanTram;
            sp.HoTro5G = model.HoTro5G;
            sp.MoTaNgan = model.MoTaNgan;
            sp.MoTaChiTiet = model.MoTaChiTiet;
            sp.TrangThai = model.TrangThai;
            sp.NgayCapNhat = DateTime.Now;

            if (TinhNangExtra != null && TinhNangExtra.Length > 0)
            {
                string extraStr = " [Tính năng: " + string.Join(", ", TinhNangExtra) + "]";
                if (string.IsNullOrWhiteSpace(sp.MoTaNgan))
                    sp.MoTaNgan = extraStr.Trim();
                else if (!sp.MoTaNgan.Contains("[Tính năng:"))
                    sp.MoTaNgan = sp.MoTaNgan.Trim() + extraStr;
            }
            if (sp.MoTaNgan != null && sp.MoTaNgan.Length > 500)
            {
                sp.MoTaNgan = sp.MoTaNgan.Substring(0, 500);
            }

            if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
            {
                string ext = Path.GetExtension(HinhAnhUpload.FileName);
                string fileName = TaoBiDanh(tenTrim) + "-" + DateTime.Now.ToString("HHmmss") + ext;
                string folder = Server.MapPath("~/Images/product");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                string fullPath = Path.Combine(folder, fileName);
                HinhAnhUpload.SaveAs(fullPath);

                sp.HinhChinh = fileName;
            }
            else if (!string.IsNullOrWhiteSpace(model.HinhChinh))
            {
                sp.HinhChinh = model.HinhAnh.Trim();
            }
            else if (string.IsNullOrWhiteSpace(sp.HinhChinh))
            {
                sp.HinhChinh = "iphone-16-pro-max.png";
            }

            if (Model3DUpload != null && Model3DUpload.ContentLength > 0)
            {
                string ext3d = Path.GetExtension(Model3DUpload.FileName);
                string file3dName = TaoBiDanh(tenTrim) + ext3d;
                string folder3d = Server.MapPath("~/Content/Models3D");
                if (!Directory.Exists(folder3d)) Directory.CreateDirectory(folder3d);
                Model3DUpload.SaveAs(Path.Combine(folder3d, file3dName));
                sp.Model3D_Path = "/Content/Models3D/" + file3dName;
            }
            else if (!string.IsNullOrWhiteSpace(model.Model3D_Path))
            {
                sp.Model3D_Path = model.Model3D_Path.Trim();
            }

            try
            {
                db.SaveChanges();
                TempData["Success"] = "Đã cập nhật sản phẩm \"" + sp.TenSP + "\" thành công!";
                if (sp.SoLuongTon <= 5)
                {
                    TempData["Warning"] = "Cảnh báo tồn kho thấp: Sản phẩm \"" + sp.TenSP + "\" chỉ còn " + sp.SoLuongTon + " máy.";
                }
                return RedirectToAction("DanhSachSanPham");
            }
            catch (DbEntityValidationException ex)
            {
                var errs = ex.EntityValidationErrors
                    .SelectMany(e => e.ValidationErrors)
                    .Select(e => e.PropertyName + ": " + e.ErrorMessage);
                ViewBag.Error = "Dữ liệu cập nhật không hợp lệ: " + string.Join("; ", errs);
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }
            catch (Exception ex)
            {
                var inner = ex;
                while (inner.InnerException != null) inner = inner.InnerException;
                ViewBag.Error = "Không thể cập nhật sản phẩm trong CSDL: " + inner.Message;
                NapDanhMucChoSanPham(model.MaLoai, model.MaTH);
                return View(model);
            }
        }

        public ActionResult XoaSanPham(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var sp = db.SanPhams.Find(id);
            if (sp == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm cần xóa!";
                TempData["TB"] = "Không tìm thấy sản phẩm cần xóa!";
                return RedirectToAction("DanhSachSanPham");
            }

            // Kiểm tra xem sản phẩm có nằm trong ChiTietDonHang nào không
            int demDon = db.ChiTietDonHangs.Where(ct => ct.MaSP == id).Count();
            if (demDon > 0)
            {
                string msgErr = "Xóa thất bại, ràng buộc khóa ngoại: Sản phẩm \"" + sp.TenSP + "\" đang có trong " + demDon + " chi tiết đơn hàng! Hãy xóa đơn hàng chứa sản phẩm này trước nếu muốn xóa hẳn.";
                TempData["Error"] = msgErr;
                TempData["TB"] = msgErr;
                return RedirectToAction("DanhSachSanPham");
            }

            // Xóa các bảng phụ thuộc (HinhAnhSanPham, DanhGia) trước khi xóa SanPham
            var dsAnh = db.HinhAnhSanPhams.Where(h => h.MaSP == id).ToList();
            if (dsAnh.Any()) db.HinhAnhSanPhams.RemoveRange(dsAnh);

            var dsDanhGia = db.DanhGias.Where(d => d.MaSP == id).ToList();
            if (dsDanhGia.Any()) db.DanhGias.RemoveRange(dsDanhGia);

            string tenSP = sp.TenSP;
            db.SanPhams.Remove(sp);
            db.SaveChanges();

            TempData["Success"] = "Xóa thành công sản phẩm \"" + tenSP + "\"!";
            TempData["TB"] = "Xóa thành công sản phẩm " + tenSP + "!";
            return RedirectToAction("DanhSachSanPham");
        }

        // =========================================================================
        // 5. QUẢN LÝ CẬP NHẬT ĐƠN HÀNG (0.5đ - CLO2)
        // =========================================================================
        public ActionResult DanhSachDonHang(string trangThai = "", string tuKhoa = "")
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var query = db.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.KhuyenMai)
                .Include(d => d.ChiTietDonHangs)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                if (trangThai == "Đã giao")
                    query = query.Where(d => d.TrangThaiDonHang == "Đã giao" || d.TrangThaiDonHang == "Đã giao thành công");
                else if (trangThai == "Đang giao")
                    query = query.Where(d => d.TrangThaiDonHang == "Đang giao" || d.TrangThaiDonHang == "Đang giao hàng");
                else
                    query = query.Where(d => d.TrangThaiDonHang == trangThai);
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(d =>
                    d.MaDonHangCode.ToLower().Contains(kw) ||
                    d.HoTenNguoiNhan.ToLower().Contains(kw) ||
                    d.SoDienThoaiNhan.Contains(kw));
            }

            ViewBag.TrangThai = trangThai;
            ViewBag.TuKhoa = tuKhoa;

            var dsDon = query.OrderByDescending(d => d.NgayDat).ToList();
            return View(dsDon);
        }

        public ActionResult ChiTietDonHang(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dh = db.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.KhuyenMai)
                .Include(d => d.NhanVien)
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .FirstOrDefault(d => d.MaDH == id);

            if (dh == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction("DanhSachDonHang");
            }

            return View(dh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatTrangThaiDon(int maDH, string trangThaiDonHang, string trangThaiThanhToan, string lyDoHuy)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefault(d => d.MaDH == maDH);

            if (dh == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction("DanhSachDonHang");
            }

            string trangThaiCu = dh.TrangThaiDonHang;
            bool daGiaoCu = trangThaiCu == "Đã giao" || trangThaiCu == "Đã giao thành công";
            bool muonHuy = trangThaiDonHang == "Đã hủy";
            if (daGiaoCu && (trangThaiDonHang == "Chờ xác nhận" || muonHuy))
            {
                TempData["Error"] = "Không thể chuyển đơn hàng đã giao thành công ngược về \"" + trangThaiDonHang + "\"!";
                return RedirectToAction("ChiTietDonHang", new { id = maDH });
            }

            var nv = Session["NhanVien"] as NhanVien;
            if (nv != null) dh.MaNVXuLy = nv.MaNV;

            // Nếu chuyển từ trạng thái khác sang "Đã hủy" -> Hoàn lại tồn kho
            if (trangThaiCu != "Đã hủy" && muonHuy)
            {
                foreach (var ct in dh.ChiTietDonHangs)
                {
                    var sp = db.SanPhams.Find(ct.MaSP);
                    if (sp != null)
                    {
                        sp.SoLuongTon += ct.SoLuong;
                        sp.SoLuongDaBan = Math.Max(0, sp.SoLuongDaBan - ct.SoLuong);
                    }
                }
                dh.LyDoHuy = string.IsNullOrWhiteSpace(lyDoHuy) ? "Cửa hàng hủy đơn theo yêu cầu" : lyDoHuy.Trim();
            }
            // Nếu khôi phục đơn từ "Đã hủy" sang trạng thái hoạt động -> Kiểm tra đủ tồn kho trước khi trừ!
            else if (trangThaiCu == "Đã hủy" && !muonHuy)
            {
                var thieu = new List<string>();
                foreach (var ct in dh.ChiTietDonHangs)
                {
                    var sp = db.SanPhams.Find(ct.MaSP);
                    if (sp == null || sp.SoLuongTon < ct.SoLuong)
                    {
                        thieu.Add((sp != null ? sp.TenSP : ("#" + ct.MaSP)) + " (còn " + (sp != null ? sp.SoLuongTon : 0) + ", cần " + ct.SoLuong + ")");
                    }
                }
                if (thieu.Any())
                {
                    TempData["Error"] = "Không thể khôi phục đơn hàng vì thiếu tồn kho: " + string.Join("; ", thieu);
                    return RedirectToAction("ChiTietDonHang", new { id = maDH });
                }
                foreach (var ct in dh.ChiTietDonHangs)
                {
                    var sp = db.SanPhams.Find(ct.MaSP);
                    sp.SoLuongTon -= ct.SoLuong;
                    sp.SoLuongDaBan += ct.SoLuong;
                }
            }

            dh.TrangThaiDonHang = trangThaiDonHang;
            if (!string.IsNullOrWhiteSpace(trangThaiThanhToan))
            {
                dh.TrangThaiThanhToan = trangThaiThanhToan;
            }

            if (trangThaiDonHang == "Đã giao")
            {
                dh.NgayGiaoThucTe = DateTime.Now;
                dh.TrangThaiThanhToan = "Đã thanh toán";
            }

            db.SaveChanges();
            TempData["Success"] = "Đã cập nhật đơn hàng #" + dh.MaDonHangCode + " sang trạng thái \"" + dh.TrangThaiDonHang + "\"!";
            return RedirectToAction("ChiTietDonHang", new { id = maDH });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaDonHang(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefault(d => d.MaDH == id);

            if (dh == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction("DanhSachDonHang");
            }

            // Nếu đơn chưa hủy thì hoàn lại tồn kho trước khi xóa
            if (dh.TrangThaiDonHang != "Đã hủy")
            {
                foreach (var ct in dh.ChiTietDonHangs)
                {
                    var sp = db.SanPhams.Find(ct.MaSP);
                    if (sp != null)
                    {
                        sp.SoLuongTon += ct.SoLuong;
                        sp.SoLuongDaBan = Math.Max(0, sp.SoLuongDaBan - ct.SoLuong);
                    }
                }
            }

            string maCode = dh.MaDonHangCode;
            db.ChiTietDonHangs.RemoveRange(dh.ChiTietDonHangs);
            db.DonHangs.Remove(dh);
            db.SaveChanges();

            TempData["Success"] = "Đã xóa đơn hàng #" + maCode + " thành công!";
            return RedirectToAction("DanhSachDonHang");
        }

        // In hóa đơn / Xuất PDF
        public ActionResult InHoaDon(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dh = db.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.KhuyenMai)
                .Include(d => d.NhanVien)
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .FirstOrDefault(d => d.MaDH == id);

            if (dh == null) return RedirectToAction("DanhSachDonHang");
            return View(dh);
        }

        // =========================================================================
        // 6. QUẢN LÝ KHUYẾN MÃI (0.5đ - CLO2)
        // =========================================================================
        public ActionResult DanhSachKhuyenMai()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dsKM = db.KhuyenMais
                .OrderByDescending(k => k.NgayKetThuc)
                .ToList();
            return View(dsKM);
        }

        [HttpGet]
        public ActionResult ThemKhuyenMai()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var model = new KhuyenMai
            {
                LoaiGiamGia = "PhanTram",
                GiaTriGiam = 10,
                DonHangToiThieu = 5000000,
                GiamToiDa = 1000000,
                SoLuongMa = 100,
                DaSuDung = 0,
                NgayBatDau = DateTime.Now.Date,
                NgayKetThuc = DateTime.Now.Date.AddMonths(2),
                TrangThai = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemKhuyenMai(KhuyenMai model)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            if (string.IsNullOrWhiteSpace(model.TenKM) || string.IsNullOrWhiteSpace(model.MaCode))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Tên chương trình khuyến mãi và Mã Code!";
                return View(model);
            }

            string codeTrim = model.MaCode.Trim().ToUpper();
            if (db.KhuyenMais.Any(k => k.MaCode.ToUpper() == codeTrim))
            {
                ViewBag.Error = "Mã khuyến mãi \"" + codeTrim + "\" đã tồn tại! Vui lòng chọn mã khác.";
                return View(model);
            }

            if (model.GiaTriGiam <= 0)
            {
                ViewBag.Error = "Giá trị giảm giá phải lớn hơn 0!";
                return View(model);
            }
            if ((model.LoaiGiamGia == "PhanTram" || model.LoaiGiamGia == "PHAN_TRAM") && model.GiaTriGiam > 100)
            {
                ViewBag.Error = "Phần trăm giảm giá không được vượt quá 100%!";
                return View(model);
            }
            if (model.DonHangToiThieu < 0 || model.SoLuongMa < 0)
            {
                ViewBag.Error = "Đơn hàng tối thiểu và số lượng mã không được âm!";
                return View(model);
            }
            if (model.NgayKetThuc < model.NgayBatDau)
            {
                ViewBag.Error = "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu!";
                return View(model);
            }

            model.TenKM = model.TenKM.Trim();
            model.MaCode = codeTrim;
            model.DaSuDung = 0;
            try
            {
                db.KhuyenMais.Add(model);
                db.SaveChanges();
                TempData["Success"] = "Đã thêm mã khuyến mãi \"" + model.MaCode + "\" thành công!";
                return RedirectToAction("DanhSachKhuyenMai");
            }
            catch (Exception ex)
            {
                var inner = ex;
                while (inner.InnerException != null) inner = inner.InnerException;
                ViewBag.Error = "Không thể thêm khuyến mãi: " + inner.Message;
                return View(model);
            }
        }

        [HttpGet]
        public ActionResult SuaKhuyenMai(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            var km = db.KhuyenMais.Find(id);
            if (km == null) return RedirectToAction("DanhSachKhuyenMai");
            return View(km);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaKhuyenMai(KhuyenMai model)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var km = db.KhuyenMais.Find(model.MaKM);
            if (km == null) return RedirectToAction("DanhSachKhuyenMai");

            string codeTrim = (model.MaCode ?? "").Trim().ToUpper();
            if (string.IsNullOrWhiteSpace(model.TenKM) || string.IsNullOrWhiteSpace(codeTrim))
            {
                ViewBag.Error = "Tên khuyến mãi và Mã Code không được để trống!";
                return View(model);
            }

            if (db.KhuyenMais.Any(k => k.MaKM != model.MaKM && k.MaCode.ToUpper() == codeTrim))
            {
                ViewBag.Error = "Mã Code \"" + codeTrim + "\" đã bị trùng với chương trình khuyến mãi khác!";
                return View(model);
            }

            if (model.GiaTriGiam <= 0)
            {
                ViewBag.Error = "Giá trị giảm giá phải lớn hơn 0!";
                return View(model);
            }
            if ((model.LoaiGiamGia == "PhanTram" || model.LoaiGiamGia == "PHAN_TRAM") && model.GiaTriGiam > 100)
            {
                ViewBag.Error = "Phần trăm giảm giá không được vượt quá 100%!";
                return View(model);
            }
            if (model.DonHangToiThieu < 0 || model.SoLuongMa < km.DaSuDung)
            {
                ViewBag.Error = "Số lượng mã không được nhỏ hơn số lượt đã sử dụng (" + km.DaSuDung + ") và đơn tối thiểu không được âm!";
                return View(model);
            }
            if (model.NgayKetThuc < model.NgayBatDau)
            {
                ViewBag.Error = "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu!";
                return View(model);
            }

            km.TenKM = model.TenKM.Trim();
            km.MaCode = codeTrim;
            km.MoTa = model.MoTa;
            km.LoaiGiamGia = model.LoaiGiamGia;
            km.GiaTriGiam = model.GiaTriGiam;
            km.DonHangToiThieu = model.DonHangToiThieu;
            km.GiamToiDa = model.GiamToiDa;
            km.SoLuongMa = model.SoLuongMa;
            km.NgayBatDau = model.NgayBatDau;
            km.NgayKetThuc = model.NgayKetThuc;
            km.TrangThai = model.TrangThai;

            try
            {
                db.SaveChanges();
                TempData["Success"] = "Đã cập nhật mã khuyến mãi \"" + km.MaCode + "\" thành công!";
                return RedirectToAction("DanhSachKhuyenMai");
            }
            catch (Exception ex)
            {
                var inner = ex;
                while (inner.InnerException != null) inner = inner.InnerException;
                ViewBag.Error = "Không thể cập nhật khuyến mãi: " + inner.Message;
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaKhuyenMai(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var km = db.KhuyenMais.Find(id);
            if (km == null) return RedirectToAction("DanhSachKhuyenMai");

            if (db.DonHangs.Any(d => d.MaKM == id))
            {
                TempData["Error"] = "Mã khuyến mãi \"" + km.MaCode + "\" đã được áp dụng trong đơn hàng nên không thể xóa (hãy chuyển sang Tạm ngưng)!";
                return RedirectToAction("DanhSachKhuyenMai");
            }

            string code = km.MaCode;
            db.KhuyenMais.Remove(km);
            db.SaveChanges();
            TempData["Success"] = "Đã xóa mã khuyến mãi \"" + code + "\" thành công!";
            return RedirectToAction("DanhSachKhuyenMai");
        }

        // =========================================================================
        // 7. QUẢN LÝ PHẢN HỒI / GÓP Ý NGƯỜI DÙNG (MINH CHỨNG HOSTING THỰC TẾ)
        // =========================================================================
        public ActionResult DanhSachPhanHoi()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var ds = db.PhanHoiGopies
                .Include(p => p.KhachHang)
                .OrderByDescending(p => p.NgayGui)
                .ToList();
            return View(ds);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PhucDapPhanHoi(int maPH, string phanHoiAdmin)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var ph = db.PhanHoiGopies.Find(maPH);
            if (ph != null)
            {
                ph.PhanHoiAdmin = phanHoiAdmin;
                ph.DaXuLy = true;
                db.SaveChanges();
                TempData["Success"] = "Đã lưu phản hồi cho góp ý của \"" + ph.HoTen + "\"!";
            }
            return RedirectToAction("DanhSachPhanHoi");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaPhanHoi(int id)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var ph = db.PhanHoiGopies.Find(id);
            if (ph != null)
            {
                db.PhanHoiGopies.Remove(ph);
                db.SaveChanges();
                TempData["Success"] = "Đã xóa bản ghi góp ý thành công!";
            }
            return RedirectToAction("DanhSachPhanHoi");
        }

        // =========================================================================
        // 8. XUẤT BÁO CÁO EXCEL (.XLS CHUẨN UTF-8) CHO BÁO CÁO THỐNG KÊ
        // =========================================================================
        public ActionResult XuatExcelDoanhThu()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dsDon = db.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.KhuyenMai)
                .OrderByDescending(d => d.NgayDat)
                .ToList();

            var sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8' /></head><body>");
            sb.Append("<h2 style='color:#1e40af;'>BÁO CÁO THỐNG KÊ DOANH THU & ĐƠN HÀNG - PHONESTORE PRO</h2>");
            sb.Append("<p>Ngày xuất báo cáo: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + "</p>");
            sb.Append("<table border='1' cellspacing='0' cellpadding='6' style='border-collapse:collapse;font-family:Arial,sans-serif;font-size:13px;'>");
            sb.Append("<tr style='background:#1e3a8a;color:#ffffff;font-weight:bold;'>");
            sb.Append("<th>STT</th><th>Mã Đơn</th><th>Ngày Đặt</th><th>Khách Hàng</th><th>SĐT Nhận</th><th>PT Thanh Toán</th><th>Trạng Thái Đơn</th><th>Tiền Hàng</th><th>Giảm Giá</th><th>Phí Ship</th><th>Tổng Thanh Toán</th>");
            sb.Append("</tr>");

            int stt = 1;
            int soDonHopLe = 0;
            int soDonDaGiao = 0;

            decimal tongTienHangTatCa = 0m;
            decimal tongGiamGiaTatCa = 0m;
            decimal tongShipTatCa = 0m;
            decimal tongThanhToanTatCa = 0m;

            decimal tongTienHangDaGiao = 0m;
            decimal tongGiamGiaDaGiao = 0m;
            decimal tongShipDaGiao = 0m;
            decimal tongDoanhThuDaGiao = 0m;

            const string numFormat = "mso-number-format:'\\#\\,\\#\\#0';text-align:right;";

            foreach (var d in dsDon)
            {
                bool isDaGiao = d.TrangThaiDonHang == "Đã giao" || d.TrangThaiDonHang == "Đã giao thành công";
                bool isDaHuy = d.TrangThaiDonHang == "Đã hủy";

                if (!isDaHuy)
                {
                    soDonHopLe++;
                    tongTienHangTatCa += d.TongTienHang;
                    tongGiamGiaTatCa += d.SoTienGiam;
                    tongShipTatCa += d.PhiGiaoHang;
                    tongThanhToanTatCa += d.TongThanhToan;
                }

                if (isDaGiao)
                {
                    soDonDaGiao++;
                    tongTienHangDaGiao += d.TongTienHang;
                    tongGiamGiaDaGiao += d.SoTienGiam;
                    tongShipDaGiao += d.PhiGiaoHang;
                    tongDoanhThuDaGiao += d.TongThanhToan;
                }

                sb.Append("<tr>");
                sb.AppendFormat("<td align='center'>{0}</td>", stt++);
                sb.AppendFormat("<td>{0}</td>", d.MaDonHangCode);
                sb.AppendFormat("<td>{0:dd/MM/yyyy HH:mm}</td>", d.NgayDat);
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(d.HoTenNguoiNhan));
                sb.AppendFormat("<td style='mso-number-format:\"\\@\";'>{0}</td>", d.SoDienThoaiNhan);
                sb.AppendFormat("<td>{0}</td>", d.PhuongThucThanhToan);
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(d.TrangThaiDonHang));
                sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)d.TongTienHang);
                sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)d.SoTienGiam);
                sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)d.PhiGiaoHang);
                sb.AppendFormat("<td style=\"{0}font-weight:bold;\">{1}</td>", numFormat, (long)d.TongThanhToan);
                sb.Append("</tr>");
            }

            sb.Append("<tr style='background:#e0f2fe;font-weight:bold;'>");
            sb.AppendFormat("<td colspan='7' align='right'>TỔNG CỘNG ĐƠN HÀNG ĐẶT MUA ({0} ĐƠN HỢP LỆ):</td>", soDonHopLe);
            sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)tongTienHangTatCa);
            sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)tongGiamGiaTatCa);
            sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)tongShipTatCa);
            sb.AppendFormat("<td style=\"{0}color:#1d4ed8;\">{1}</td>", numFormat, (long)tongThanhToanTatCa);
            sb.Append("</tr>");

            sb.Append("<tr style='background:#fef3c7;font-weight:bold;'>");
            sb.AppendFormat("<td colspan='7' align='right'>TỔNG DOANH THU THỰC TẾ ({0} ĐƠN ĐÃ GIAO):</td>", soDonDaGiao);
            sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)tongTienHangDaGiao);
            sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)tongGiamGiaDaGiao);
            sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)tongShipDaGiao);
            sb.AppendFormat("<td style=\"{0}color:#dc2626;\">{1}</td>", numFormat, (long)tongDoanhThuDaGiao);
            sb.Append("</tr>");
            sb.Append("</table></body></html>");

            byte[] buffer = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            string fileName = "BaoCao_DoanhThu_PhoneStore_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xls";
            return File(buffer, "application/vnd.ms-excel", fileName);
        }

        public ActionResult XuatExcelSanPham()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();

            var dsSP = db.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .OrderBy(s => s.MaSP)
                .ToList();

            var sb = new StringBuilder();
            sb.Append("<html><head><meta charset='utf-8' /></head><body>");
            sb.Append("<h2 style='color:#1e40af;'>DANH SÁCH SẢN PHẨM & TỒN KHO - PHONESTORE PRO</h2>");
            sb.Append("<table border='1' cellspacing='0' cellpadding='6' style='border-collapse:collapse;font-family:Arial,sans-serif;font-size:13px;'>");
            sb.Append("<tr style='background:#0f172a;color:#ffffff;font-weight:bold;'>");
            sb.Append("<th>Mã SP</th><th>Mã SKU</th><th>Tên Sản Phẩm</th><th>Danh Mục</th><th>Thương Hiệu</th><th>RAM/ROM</th><th>Giá Gốc</th><th>Giá Bán</th><th>Tồn Kho</th><th>Đã Bán</th>");
            sb.Append("</tr>");

            const string numFormat = "mso-number-format:'\\#\\,\\#\\#0';text-align:right;";
            foreach (var s in dsSP)
            {
                sb.Append("<tr>");
                sb.AppendFormat("<td align='center'>{0}</td>", s.MaSP);
                sb.AppendFormat("<td>{0}</td>", s.MaSKU);
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(s.TenSP));
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(s.LoaiSanPham != null ? s.LoaiSanPham.TenLoai : ""));
                sb.AppendFormat("<td>{0}</td>", HttpUtility.HtmlEncode(s.ThuongHieu != null ? s.ThuongHieu.TenTH : ""));
                sb.AppendFormat("<td>{0} / {1}</td>", s.RAM, s.BoNhoTrong);
                sb.AppendFormat("<td style=\"{0}\">{1}</td>", numFormat, (long)s.GiaGoc);
                sb.AppendFormat("<td style=\"{0}font-weight:bold;\">{1}</td>", numFormat, (long)s.GiaBan);
                sb.AppendFormat("<td align='center'>{0}</td>", s.SoLuongTon);
                sb.AppendFormat("<td align='center'>{0}</td>", s.SoLuongDaBan);
                sb.Append("</tr>");
            }
            sb.Append("<tr style='background:#fef3c7;font-weight:bold;'>");
            sb.AppendFormat("<td colspan='8' align='right'>TỔNG CỘNG ({0} SẢN PHẨM):</td>", dsSP.Count);
            sb.AppendFormat("<td align='center'>{0}</td>", dsSP.Sum(x => x.SoLuongTon));
            sb.AppendFormat("<td align='center'>{0}</td>", dsSP.Sum(x => x.SoLuongDaBan));
            sb.Append("</tr>");
            sb.Append("</table></body></html>");

            byte[] buffer = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            string fileName = "DanhSach_SanPham_TonKho_" + DateTime.Now.ToString("yyyyMMdd") + ".xls";
            return File(buffer, "application/vnd.ms-excel", fileName);
        }

        // =========================================================================
        // 8. CẤU HÌNH GMAIL SMTP GỬI MÃ OTP XÁC THỰC ĐĂNG KÝ
        // =========================================================================
        [HttpGet]
        public ActionResult CauHinhEmail()
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var cfg = SmtpConfigHelper.Load(Server);
            ViewBag.HasPassword = !string.IsNullOrWhiteSpace(cfg.SmtpAppPassword);
            ViewBag.IsConfigured = !string.IsNullOrWhiteSpace(cfg.SmtpEmail) && !string.IsNullOrWhiteSpace(cfg.SmtpAppPassword);

            cfg.SmtpAppPassword = ""; // Không hiển thị lại mật khẩu thô trên form HTML
            return View(cfg);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CauHinhEmail(SmtpSettingsModel model)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            if (model == null || string.IsNullOrWhiteSpace(model.SmtpEmail))
            {
                TempData["Error"] = "Vui lòng nhập địa chỉ Gmail gửi đi (SmtpEmail)!";
                return RedirectToAction("CauHinhEmail");
            }

            SmtpConfigHelper.Save(Server, model);
            TempData["Success"] = "Đã lưu cấu hình Gmail SMTP thành công! Bạn có thể bấm \"Gửi OTP thử\" ở khung bên phải để kiểm tra ngay.";
            return RedirectToAction("CauHinhEmail");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GuiTestOtpEmail(string testEmail)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            string to = (testEmail ?? "").Trim();
            if (string.IsNullOrWhiteSpace(to) || !Regex.IsMatch(to, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                TempData["Error"] = "Vui lòng nhập địa chỉ email nhận thử nghiệm hợp lệ!";
                return RedirectToAction("CauHinhEmail");
            }

            string testOtp = SmtpConfigHelper.TaoMaOtp6So();
            string err;
            bool ok = SmtpConfigHelper.SendOtpEmail(Server, to, "Quản trị viên Test", testOtp, out err);

            if (!ok)
            {
                TempData["Error"] = "Gửi email thất bại: " + err;
            }
            else
            {
                TempData["Success"] = "Đã gửi thành công email OTP tới " + to + "! Hãy kiểm tra hộp thư đến hoặc mục Spam.";
            }

            return RedirectToAction("CauHinhEmail");
        }

        // =========================================================================
        // 9. QUẢN LÝ TÀI KHOẢN & PHÂN QUYỀN (IAM / RBAC)
        // =========================================================================
        [HttpGet]
        public ActionResult DanhSachTaiKhoan(string tab = "nhanvien", string tuKhoa = "", int? maQuyen = null, string trangThai = "")
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            string activeTab = string.IsNullOrWhiteSpace(tab) ? "nhanvien" : tab.Trim().ToLower();
            if (activeTab != "nhanvien" && activeTab != "khachhang" && activeTab != "phanquyen")
            {
                activeTab = "nhanvien";
            }

            string kw = (tuKhoa ?? "").Trim();
            string kwLower = kw.ToLower();

            var dsQuyen = db.PhanQuyens.Include(q => q.NhanViens).OrderBy(q => q.MaQuyen).ToList();

            var nvQuery = db.NhanViens.Include(n => n.PhanQuyen).Include(n => n.DonHangs).AsQueryable();
            var khQuery = db.KhachHangs.Include(k => k.DonHangs).AsQueryable();

            if (!string.IsNullOrEmpty(kw))
            {
                nvQuery = nvQuery.Where(n =>
                    n.HoTen.ToLower().Contains(kwLower) ||
                    n.TenDangNhap.ToLower().Contains(kwLower) ||
                    n.Email.ToLower().Contains(kwLower) ||
                    (n.SoDienThoai != null && n.SoDienThoai.Contains(kw)));

                khQuery = khQuery.Where(k =>
                    k.HoTen.ToLower().Contains(kwLower) ||
                    k.TaiKhoan.ToLower().Contains(kwLower) ||
                    k.Email.ToLower().Contains(kwLower) ||
                    k.DienThoai.Contains(kw));
            }

            if (maQuyen.HasValue)
            {
                nvQuery = nvQuery.Where(n => n.MaQuyen == maQuyen.Value);
            }

            if (trangThai == "active")
            {
                nvQuery = nvQuery.Where(n => n.TrangThai);
                khQuery = khQuery.Where(k => k.TrangThai);
            }
            else if (trangThai == "locked")
            {
                nvQuery = nvQuery.Where(n => !n.TrangThai);
                khQuery = khQuery.Where(k => !k.TrangThai);
            }

            var dsNV = nvQuery.OrderBy(n => n.MaQuyen).ThenByDescending(n => n.NgayTao).ToList();
            var dsKH = khQuery.OrderByDescending(k => k.DiemTichLuy).ThenByDescending(k => k.NgayDangKy).ToList();

            int tongNV = db.NhanViens.Count();
            int tongKH = db.KhachHangs.Count();
            int tongBiKhoa = db.NhanViens.Count(n => !n.TrangThai) + db.KhachHangs.Count(k => !k.TrangThai);
            int soAdminHoatDong = db.NhanViens.Count(n => n.MaQuyen == 1 && n.TrangThai);

            ViewBag.CurrentTab = activeTab;
            ViewBag.TuKhoa = kw;
            ViewBag.SelectedMaQuyen = maQuyen;
            ViewBag.SelectedTrangThai = trangThai ?? "";
            ViewBag.CurrentAdminId = NhanVienHienTai().MaNV;

            ViewBag.TongTaiKhoan = tongNV + tongKH;
            ViewBag.TongNhanVien = tongNV;
            ViewBag.TongKhachHang = tongKH;
            ViewBag.TongBiKhoa = tongBiKhoa;
            ViewBag.SoAdminHoatDong = soAdminHoatDong;

            ViewBag.DanhSachNhanVien = dsNV;
            ViewBag.DanhSachKhachHang = dsKH;
            ViewBag.DanhSachPhanQuyen = dsQuyen;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemNhanVien(string HoTen, string TenDangNhap, string MatKhau, string Email, string SoDienThoai, string GioiTinh, int MaQuyen)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(TenDangNhap) ||
                string.IsNullOrWhiteSpace(MatKhau) || string.IsNullOrWhiteSpace(Email))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ Họ tên, Tên đăng nhập, Mật khẩu và Email nhân sự!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            string userTrim = TenDangNhap.Trim();
            string emailTrim = Email.Trim();
            string passTrim = MatKhau.Trim();

            if (passTrim.Length < 6)
            {
                TempData["Error"] = "Mật khẩu khởi tạo phải có ít nhất 6 ký tự!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (!Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                TempData["Error"] = "Định dạng Email nhân sự không hợp lệ!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (!db.PhanQuyens.Any(q => q.MaQuyen == MaQuyen))
            {
                TempData["Error"] = "Vai trò phân quyền không tồn tại!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (db.NhanViens.Any(n => n.TenDangNhap.ToLower() == userTrim.ToLower()))
            {
                TempData["Error"] = "Tên đăng nhập \"" + userTrim + "\" đã tồn tại!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (db.NhanViens.Any(n => n.Email.ToLower() == emailTrim.ToLower()))
            {
                TempData["Error"] = "Email \"" + emailTrim + "\" đã được sử dụng cho một nhân sự khác!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            var nvMoi = new NhanVien
            {
                HoTen = HoTen.Trim(),
                TenDangNhap = userTrim,
                MatKhau = passTrim,
                Email = emailTrim,
                SoDienThoai = string.IsNullOrWhiteSpace(SoDienThoai) ? null : SoDienThoai.Trim(),
                GioiTinh = string.IsNullOrWhiteSpace(GioiTinh) ? "Nam" : GioiTinh.Trim(),
                MaQuyen = MaQuyen,
                TrangThai = true,
                NgayTao = DateTime.Now
            };

            db.NhanViens.Add(nvMoi);
            db.SaveChanges();
            TempData["Success"] = "Đã tạo tài khoản nhân sự \"" + nvMoi.HoTen + "\" (@" + nvMoi.TenDangNhap + ") thành công!";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatNhanVien(int MaNV, string HoTen, string Email, string SoDienThoai, int MaQuyen, bool TrangThai, string MatKhauMoi)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var nv = db.NhanViens.Find(MaNV);
            if (nv == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản nhân sự cần cập nhật!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            int currentId = NhanVienHienTai().MaNV;
            if (MaNV == currentId && (MaQuyen != 1 || !TrangThai))
            {
                TempData["Error"] = "Không thể tự hạ quyền hoặc tự khóa tài khoản Quản trị viên đang đăng nhập!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (nv.MaQuyen == 1 && (MaQuyen != 1 || !TrangThai))
            {
                bool hasOtherActiveAdmin = db.NhanViens.Any(n => n.MaQuyen == 1 && n.TrangThai && n.MaNV != MaNV);
                if (!hasOtherActiveAdmin)
                {
                    TempData["Error"] = "Hệ thống phải giữ lại ít nhất 1 Quản trị viên (Admin) đang hoạt động!";
                    return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
                }
            }

            if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(Email))
            {
                TempData["Error"] = "Họ tên và Email nhân sự không được để trống!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            string emailTrim = Email.Trim();
            if (!Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                TempData["Error"] = "Định dạng Email không hợp lệ!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (db.NhanViens.Any(n => n.MaNV != MaNV && n.Email.ToLower() == emailTrim.ToLower()))
            {
                TempData["Error"] = "Email \"" + emailTrim + "\" đã thuộc về nhân sự khác!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (!db.PhanQuyens.Any(q => q.MaQuyen == MaQuyen))
            {
                TempData["Error"] = "Vai trò phân quyền không hợp lệ!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (!string.IsNullOrWhiteSpace(MatKhauMoi))
            {
                if (MatKhauMoi.Trim().Length < 6)
                {
                    TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                    return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
                }
                nv.MatKhau = MatKhauMoi.Trim();
            }

            nv.HoTen = HoTen.Trim();
            nv.Email = emailTrim;
            nv.SoDienThoai = string.IsNullOrWhiteSpace(SoDienThoai) ? null : SoDienThoai.Trim();
            nv.MaQuyen = MaQuyen;
            nv.TrangThai = TrangThai;
            db.SaveChanges();

            if (MaNV == currentId)
            {
                var updated = db.NhanViens.Include(n => n.PhanQuyen).FirstOrDefault(n => n.MaNV == currentId);
                Session["NhanVien"] = updated;
                Session["TenQuyen"] = updated?.PhanQuyen?.TenQuyen ?? "Quản trị viên";
            }

            TempData["Success"] = "Đã cập nhật thông tin & phân quyền cho nhân sự \"" + nv.HoTen + "\"!";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiQuyenNhanVien(int maNV, int maQuyen)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var nv = db.NhanViens.Find(maNV);
            var quyen = db.PhanQuyens.Find(maQuyen);
            if (nv == null || quyen == null)
            {
                TempData["Error"] = "Không tìm thấy nhân sự hoặc vai trò tương ứng!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            int currentId = NhanVienHienTai().MaNV;
            if (maNV == currentId && maQuyen != 1)
            {
                TempData["Error"] = "Không thể tự hạ quyền tài khoản Quản trị viên đang đăng nhập!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (nv.MaQuyen == 1 && maQuyen != 1 && !db.NhanViens.Any(n => n.MaQuyen == 1 && n.TrangThai && n.MaNV != maNV))
            {
                TempData["Error"] = "Không thể chuyển quyền Quản trị viên cuối cùng đang hoạt động!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            nv.MaQuyen = maQuyen;
            db.SaveChanges();
            TempData["Success"] = "Đã chuyển tài khoản \"" + nv.HoTen + "\" sang vai trò \"" + quyen.TenQuyen + "\".";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiTrangThaiNhanVien(int maNV)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var nv = db.NhanViens.Find(maNV);
            if (nv == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản nhân sự!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            int currentId = NhanVienHienTai().MaNV;
            if (maNV == currentId)
            {
                TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (nv.MaQuyen == 1 && nv.TrangThai && !db.NhanViens.Any(n => n.MaQuyen == 1 && n.TrangThai && n.MaNV != maNV))
            {
                TempData["Error"] = "Không thể khóa Quản trị viên duy nhất còn hoạt động!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            nv.TrangThai = !nv.TrangThai;
            db.SaveChanges();
            TempData["Success"] = (nv.TrangThai ? "Đã mở khóa" : "Đã khóa") + " tài khoản nhân sự \"" + nv.HoTen + "\".";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaNhanVien(int maNV)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            int currentId = NhanVienHienTai().MaNV;
            if (maNV == currentId)
            {
                TempData["Error"] = "Không thể tự xóa tài khoản đang đăng nhập!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            var nv = db.NhanViens.Include(n => n.DonHangs).FirstOrDefault(n => n.MaNV == maNV);
            if (nv == null)
            {
                TempData["Error"] = "Không tìm thấy nhân sự cần xóa!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (nv.MaQuyen == 1 && !db.NhanViens.Any(n => n.MaQuyen == 1 && n.TrangThai && n.MaNV != maNV))
            {
                TempData["Error"] = "Không thể xóa Quản trị viên duy nhất của hệ thống!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            foreach (var dh in nv.DonHangs.ToList())
            {
                dh.MaNVXuLy = null;
            }

            string ten = nv.HoTen;
            db.NhanViens.Remove(nv);
            db.SaveChanges();
            TempData["Success"] = "Đã xóa tài khoản nhân sự \"" + ten + "\" khỏi hệ thống.";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatKhachHang(int MaKH, string HoTen, string Email, string DienThoai, string DiaChi, int DiemTichLuy, bool TrangThai, string MatKhauMoi)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var kh = db.KhachHangs.Find(MaKH);
            if (kh == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản khách hàng!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(DienThoai))
            {
                TempData["Error"] = "Họ tên, Email và Số điện thoại khách hàng là bắt buộc!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            string emailTrim = Email.Trim();
            string sdtTrim = DienThoai.Trim();

            if (!Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                TempData["Error"] = "Định dạng Email khách hàng không hợp lệ!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            if (db.KhachHangs.Any(k => k.MaKH != MaKH && k.Email.ToLower() == emailTrim.ToLower()))
            {
                TempData["Error"] = "Email \"" + emailTrim + "\" đã được sử dụng cho khách hàng khác!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            if (db.KhachHangs.Any(k => k.MaKH != MaKH && k.DienThoai == sdtTrim))
            {
                TempData["Error"] = "Số điện thoại \"" + sdtTrim + "\" đã thuộc về khách hàng khác!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            if (!string.IsNullOrWhiteSpace(MatKhauMoi))
            {
                if (MatKhauMoi.Trim().Length < 6)
                {
                    TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                    return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
                }
                kh.MatKhau = MatKhauMoi.Trim();
            }

            kh.HoTen = HoTen.Trim();
            kh.Email = emailTrim;
            kh.DienThoai = sdtTrim;
            kh.DiaChi = string.IsNullOrWhiteSpace(DiaChi) ? null : DiaChi.Trim();
            kh.DiemTichLuy = Math.Max(0, DiemTichLuy);
            kh.TrangThai = TrangThai;
            db.SaveChanges();

            TempData["Success"] = "Đã cập nhật hồ sơ & trạng thái khách hàng \"" + kh.HoTen + "\"!";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiTrangThaiKhachHang(int maKH)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var kh = db.KhachHangs.Find(maKH);
            if (kh == null)
            {
                TempData["Error"] = "Không tìm thấy khách hàng!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            kh.TrangThai = !kh.TrangThai;
            db.SaveChanges();
            TempData["Success"] = (kh.TrangThai ? "Đã mở khóa" : "Đã khóa") + " tài khoản khách hàng \"" + kh.HoTen + "\".";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThangCapKhachHang(int maKH, int maQuyen)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var kh = db.KhachHangs.Find(maKH);
            var quyen = db.PhanQuyens.Find(maQuyen);
            if (kh == null || quyen == null)
            {
                TempData["Error"] = "Không tìm thấy khách hàng hoặc vai trò cần cấp quyền!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            if (db.NhanViens.Any(n => n.TenDangNhap.ToLower() == kh.TaiKhoan.ToLower()))
            {
                TempData["Error"] = "Tên đăng nhập \"" + kh.TaiKhoan + "\" đã có trong danh sách Nhân sự/Admin!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            if (db.NhanViens.Any(n => n.Email.ToLower() == kh.Email.ToLower()))
            {
                TempData["Error"] = "Email \"" + kh.Email + "\" đã tồn tại trong danh sách Nhân sự/Admin!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
            }

            var nvMoi = new NhanVien
            {
                HoTen = kh.HoTen,
                TenDangNhap = kh.TaiKhoan,
                MatKhau = kh.MatKhau,
                Email = kh.Email,
                SoDienThoai = kh.DienThoai,
                DiaChi = kh.DiaChi,
                GioiTinh = string.IsNullOrWhiteSpace(kh.GioiTinh) ? "Nam" : kh.GioiTinh,
                MaQuyen = maQuyen,
                TrangThai = true,
                NgayTao = DateTime.Now
            };

            db.NhanViens.Add(nvMoi);
            db.SaveChanges();
            TempData["Success"] = "Đã cấp quyền tài khoản \"" + kh.HoTen + "\" lên vai trò \"" + quyen.TenQuyen + "\"!";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "nhanvien" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaKhachHang(int maKH)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var kh = db.KhachHangs
                .Include(k => k.DonHangs)
                .Include(k => k.DanhGias)
                .Include(k => k.LichSuChatAIs)
                .Include(k => k.PhanHoiGopies)
                .FirstOrDefault(k => k.MaKH == maKH);

            if (kh == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản khách hàng!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            if (kh.DonHangs.Any())
            {
                TempData["Error"] = "Không thể xóa khách hàng \"" + kh.HoTen + "\" vì đã có " + kh.DonHangs.Count + " đơn hàng (bảo toàn lịch sử hóa đơn & doanh thu). Vui lòng dùng nút Khóa tài khoản!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
            }

            if (kh.DanhGias.Any()) db.DanhGias.RemoveRange(kh.DanhGias);
            if (kh.LichSuChatAIs.Any()) db.LichSuChatAIs.RemoveRange(kh.LichSuChatAIs);
            if (kh.PhanHoiGopies.Any()) db.PhanHoiGopies.RemoveRange(kh.PhanHoiGopies);

            string ten = kh.HoTen;
            db.KhachHangs.Remove(kh);
            db.SaveChanges();
            TempData["Success"] = "Đã xóa hoàn toàn tài khoản khách hàng \"" + ten + "\".";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "khachhang" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemPhanQuyen(string TenQuyen, string MoTa)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            if (string.IsNullOrWhiteSpace(TenQuyen))
            {
                TempData["Error"] = "Vui lòng nhập Tên vai trò phân quyền!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            string nameTrim = TenQuyen.Trim();
            if (db.PhanQuyens.Any(q => q.TenQuyen.ToLower() == nameTrim.ToLower()))
            {
                TempData["Error"] = "Vai trò \"" + nameTrim + "\" đã tồn tại!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            db.PhanQuyens.Add(new PhanQuyen
            {
                TenQuyen = nameTrim,
                MoTa = string.IsNullOrWhiteSpace(MoTa) ? "Vai trò phân quyền nội bộ cửa hàng" : MoTa.Trim()
            });
            db.SaveChanges();
            TempData["Success"] = "Đã thêm vai trò phân quyền \"" + nameTrim + "\".";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaPhanQuyen(int MaQuyen, string TenQuyen, string MoTa)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            var quyen = db.PhanQuyens.Find(MaQuyen);
            if (quyen == null)
            {
                TempData["Error"] = "Không tìm thấy vai trò cần sửa!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            if (string.IsNullOrWhiteSpace(TenQuyen))
            {
                TempData["Error"] = "Tên vai trò không được để trống!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            string nameTrim = TenQuyen.Trim();
            if (db.PhanQuyens.Any(q => q.MaQuyen != MaQuyen && q.TenQuyen.ToLower() == nameTrim.ToLower()))
            {
                TempData["Error"] = "Tên vai trò \"" + nameTrim + "\" đã bị trùng!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            quyen.TenQuyen = nameTrim;
            quyen.MoTa = string.IsNullOrWhiteSpace(MoTa) ? quyen.MoTa : MoTa.Trim();
            db.SaveChanges();
            TempData["Success"] = "Đã cập nhật vai trò \"" + nameTrim + "\".";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaPhanQuyen(int maQuyen)
        {
            if (!KiemTraAdmin()) return ChuyenHuongDangNhap();
            if (!LaQuanTriVien()) return KhongDuQuyenAdmin();

            if (maQuyen <= 3)
            {
                TempData["Error"] = "Không thể xóa 3 vai trò mặc định cốt lõi của hệ thống (Admin, Nhân viên bán hàng, Thủ kho)!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            var quyen = db.PhanQuyens.Include(q => q.NhanViens).FirstOrDefault(q => q.MaQuyen == maQuyen);
            if (quyen == null)
            {
                TempData["Error"] = "Không tìm thấy vai trò cần xóa!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            if (quyen.NhanViens.Any())
            {
                TempData["Error"] = "Không thể xóa vai trò \"" + quyen.TenQuyen + "\" vì đang có " + quyen.NhanViens.Count + " nhân sự đảm nhận!";
                return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
            }

            string ten = quyen.TenQuyen;
            db.PhanQuyens.Remove(quyen);
            db.SaveChanges();
            TempData["Success"] = "Đã xóa vai trò phân quyền \"" + ten + "\".";
            return RedirectToAction("DanhSachTaiKhoan", new { tab = "phanquyen" });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

