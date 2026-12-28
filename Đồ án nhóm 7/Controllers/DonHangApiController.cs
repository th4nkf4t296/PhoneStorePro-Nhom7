using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;
using Đồ_án_nhóm_7.Models;

namespace Đồ_án_nhóm_7.Controllers
{
    public class DonHangApiController : ApiController
    {
        private readonly QL_CuaHangDienThoaiEntities db = new QL_CuaHangDienThoaiEntities();

        private static string AnSoDienThoai(string sdt)
        {
            if (string.IsNullOrWhiteSpace(sdt)) return "";
            string s = sdt.Trim();
            if (s.Length <= 6) return s;
            return s.Substring(0, 3) + "****" + s.Substring(s.Length - 3);
        }

        private static int TinhBuocTienTrinh(string trangThai)
        {
            if (string.IsNullOrWhiteSpace(trangThai)) return 1;
            string tt = trangThai.ToLower();
            if (tt.Contains("hủy")) return 0;
            if (tt.Contains("đã giao") || tt.Contains("hoàn thành")) return 4;
            if (tt.Contains("đang giao")) return 3;
            if (tt.Contains("đã xác nhận") || tt.Contains("chuẩn bị")) return 2;
            return 1;
        }

        private static string TaoVietQrUrl(decimal soTien, string maDonCode)
        {
            long amount = (long)Math.Round(Math.Max(0, soTien));
            string addInfo = Uri.EscapeDataString((maDonCode ?? "PHONESTORE").Trim());
            return "https://img.vietqr.io/image/MB-0909686868-compact2.png?amount=" + amount
                + "&addInfo=" + addInfo
                + "&accountName=PHONESTORE%20PRO";
        }

        public class VoucherCheckRequest
        {
            public string maCode { get; set; }
            public decimal tongTien { get; set; }
        }

        // GET: api/DonHang/KhuyenMai
        [HttpGet]
        [Route("api/DonHang/KhuyenMai")]
        public IHttpActionResult GetActiveVouchers()
        {
            DateTime now = DateTime.Now;
            var list = db.KhuyenMais
                .Where(k => k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now && k.DaSuDung < k.SoLuongMa)
                .OrderBy(k => k.DonHangToiThieu)
                .ToList()
                .Select(k => new
                {
                    maKM = k.MaKM,
                    maCode = k.MaCode,
                    tenKM = k.TenKM,
                    loaiGiamGia = k.LoaiGiamGia,
                    giaTriGiam = k.GiaTriGiam,
                    giamToiDa = k.GiamToiDa,
                    donHangToiThieu = k.DonHangToiThieu,
                    conLai = Math.Max(0, k.SoLuongMa - k.DaSuDung),
                    ngayKetThuc = k.NgayKetThuc.ToString("dd/MM/yyyy")
                })
                .ToList();

            return Ok(new { success = true, count = list.Count, data = list });
        }

        // POST: api/DonHang/KiemTraVoucher
        [HttpPost]
        [Route("api/DonHang/KiemTraVoucher")]
        public IHttpActionResult KiemTraVoucher([FromBody] VoucherCheckRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.maCode))
                return Ok(new { success = false, message = "Vui lòng nhập mã khuyến mãi cần kiểm tra.", soTienGiam = 0m, thanhTienSauGiam = req != null ? req.tongTien : 0m });

            string code = req.maCode.Trim().ToUpper();
            DateTime now = DateTime.Now;
            var km = db.KhuyenMais.FirstOrDefault(k => k.MaCode.ToUpper() == code && k.TrangThai);

            if (km == null)
                return Ok(new { success = false, message = "Mã \"" + code + "\" không tồn tại hoặc đã ngừng áp dụng.", soTienGiam = 0m, thanhTienSauGiam = req.tongTien });

            if (now < km.NgayBatDau || now > km.NgayKetThuc)
                return Ok(new { success = false, message = "Mã \"" + code + "\" đã hết hạn.", soTienGiam = 0m, thanhTienSauGiam = req.tongTien });

            if (km.DaSuDung >= km.SoLuongMa)
                return Ok(new { success = false, message = "Mã \"" + code + "\" đã hết lượt sử dụng.", soTienGiam = 0m, thanhTienSauGiam = req.tongTien });

            if (req.tongTien < km.DonHangToiThieu)
                return Ok(new { success = false, message = string.Format("Đơn tối thiểu {0:N0} ₫ mới áp dụng được mã {1}.", km.DonHangToiThieu, code), soTienGiam = 0m, thanhTienSauGiam = req.tongTien });

            decimal giam = 0m;
            if (string.Equals(km.LoaiGiamGia, "PhanTram", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(km.LoaiGiamGia, "PHAN_TRAM", StringComparison.OrdinalIgnoreCase))
            {
                giam = Math.Round(req.tongTien * km.GiaTriGiam / 100m, 0);
                if (km.GiamToiDa.HasValue && giam > km.GiamToiDa.Value) giam = km.GiamToiDa.Value;
            }
            else
            {
                giam = km.GiaTriGiam;
            }
            if (giam > req.tongTien) giam = req.tongTien;

            return Ok(new
            {
                success = true,
                message = "Mã hợp lệ! Giảm " + giam.ToString("N0") + " ₫ (" + km.TenKM + ").",
                maCode = km.MaCode,
                tenKM = km.TenKM,
                soTienGiam = giam,
                thanhTienSauGiam = Math.Max(0m, req.tongTien - giam)
            });
        }

        // GET: api/DonHang
        [HttpGet]
        [Route("api/DonHang")]
        public IHttpActionResult GetRecent()
        {
            var list = db.DonHangs
                .OrderByDescending(d => d.NgayDat)
                .Take(15)
                .ToList()
                .Select(d => new
                {
                    maDH = d.MaDH,
                    maDonHangCode = d.MaDonHangCode,
                    ngayDat = d.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    ngayGiaoDuKien = d.NgayGiaoDuKien.HasValue ? d.NgayGiaoDuKien.Value.ToString("dd/MM/yyyy") : "",
                    hoTenNguoiNhan = d.HoTenNguoiNhan,
                    soDienThoaiAn = AnSoDienThoai(d.SoDienThoaiNhan),
                    phuongThucThanhToan = d.PhuongThucThanhToan,
                    trangThaiThanhToan = d.TrangThaiThanhToan,
                    trangThaiDonHang = d.TrangThaiDonHang,
                    tongThanhToan = d.TongThanhToan,
                    buocTienTrinh = TinhBuocTienTrinh(d.TrangThaiDonHang),
                    soSanPham = d.ChiTietDonHangs.Sum(ct => (int?)ct.SoLuong) ?? 0
                })
                .ToList();

            return Ok(new { success = true, count = list.Count, data = list });
        }

        // GET: api/DonHang/{code}
        [HttpGet]
        [Route("api/DonHang/{code}")]
        public IHttpActionResult GetByCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Vui lòng nhập mã đơn hàng.");

            string q = code.Trim();
            int parsedId;
            bool isNumeric = int.TryParse(q, out parsedId);

            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .Include(d => d.KhuyenMai)
                .FirstOrDefault(d => d.MaDonHangCode.Equals(q, StringComparison.OrdinalIgnoreCase)
                                  || (isNumeric && d.MaDH == parsedId));

            if (dh == null)
            {
                return Content(System.Net.HttpStatusCode.NotFound, new
                {
                    success = false,
                    message = "Không tìm thấy đơn hàng có mã \"" + q + "\"."
                });
            }

            var chiTiet = dh.ChiTietDonHangs.Select(ct => new
            {
                maSP = ct.MaSP,
                tenSP = ct.SanPham != null ? ct.SanPham.TenSP : ("SP #" + ct.MaSP),
                hinhAnh = ct.SanPham != null ? "/Images/product/" + ct.SanPham.HinhAnh : "/Images/product/iphone-18-pro-max.png",
                mauSacChon = ct.MauSacChon,
                dungLuongChon = ct.DungLuongChon,
                soLuong = ct.SoLuong,
                donGia = ct.DonGia,
                thanhTien = ct.ThanhTien
            }).ToList();

            return Ok(new
            {
                success = true,
                data = new
                {
                    maDH = dh.MaDH,
                    maDonHangCode = dh.MaDonHangCode,
                    ngayDat = dh.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    ngayGiaoDuKien = dh.NgayGiaoDuKien.HasValue ? dh.NgayGiaoDuKien.Value.ToString("dd/MM/yyyy") : "Đang cập nhật",
                    ngayGiaoThucTe = dh.NgayGiaoThucTe.HasValue ? dh.NgayGiaoThucTe.Value.ToString("dd/MM/yyyy HH:mm") : null,
                    hoTenNguoiNhan = dh.HoTenNguoiNhan,
                    soDienThoaiAn = AnSoDienThoai(dh.SoDienThoaiNhan),
                    diaChiGiaoHang = dh.DiaChiGiaoHang,
                    ghiChuKhachHang = dh.GhiChuKhachHang,
                    phuongThucThanhToan = dh.PhuongThucThanhToan,
                    trangThaiThanhToan = dh.TrangThaiThanhToan,
                    trangThaiDonHang = dh.TrangThaiDonHang,
                    lyDoHuy = dh.LyDoHuy,
                    buocTienTrinh = TinhBuocTienTrinh(dh.TrangThaiDonHang),
                    maKhuyenMai = dh.KhuyenMai != null ? dh.KhuyenMai.MaCode : null,
                    tongTienHang = dh.TongTienHang,
                    soTienGiam = dh.SoTienGiam,
                    phiGiaoHang = dh.PhiGiaoHang,
                    tongThanhToan = dh.TongThanhToan,
                    vietQrUrl = TaoVietQrUrl(dh.TongThanhToan, dh.MaDonHangCode),
                    chiTiet = chiTiet
                }
            });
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
