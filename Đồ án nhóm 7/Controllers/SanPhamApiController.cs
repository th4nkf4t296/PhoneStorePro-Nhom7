using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Web.Http;
using Đồ_án_nhóm_7.Models;

namespace Đồ_án_nhóm_7.Controllers
{
    public class SanPhamApiDto
    {
        public int MaSP { get; set; }
        public string TenSP { get; set; }
        public string MaSKU { get; set; }
        public int MaLoai { get; set; }
        public string TenLoai { get; set; }
        public int MaTH { get; set; }
        public string TenTH { get; set; }
        public decimal GiaGoc { get; set; }
        public decimal GiaBan { get; set; }
        public int SoLuongTon { get; set; }
        public int SoLuongDaBan { get; set; }
        public string HinhAnh { get; set; }
        public string RAM { get; set; }
        public string BoNhoTrong { get; set; }
        public string ChipCPU { get; set; }
        public string DungLuongPin { get; set; }
        public bool TrangThai { get; set; }
        public string ManHinh { get; set; }
        public string CameraSau { get; set; }
        public string CameraTruoc { get; set; }
        public string HeDieuHanh { get; set; }
        public string MauSac { get; set; }
        public string BaoHanh { get; set; }
        public string MoTaNgan { get; set; }
        public int DiemAnTuTu { get; set; }
        public decimal DiemDanhGia { get; set; }
        public int SoLuotDanhGia { get; set; }
        public int PhanTramGiam { get; set; }
        public bool HoTro5G { get; set; }
        public bool TraGop0PhanTram { get; set; }
        public string Model3D_Path { get; set; }
    }

    public class SanPhamUpsertRequest
    {
        public string TenSP { get; set; }
        public string MaSKU { get; set; }
        public int? MaLoai { get; set; }
        public int? MaTH { get; set; }
        public decimal GiaGoc { get; set; }
        public decimal GiaBan { get; set; }
        public int? SoLuongTon { get; set; }
        public string RAM { get; set; }
        public string BoNhoTrong { get; set; }
        public string ChipCPU { get; set; }
        public string DungLuongPin { get; set; }
        public string MoTaNgan { get; set; }
    }

    public class SanPhamApiController : ApiController
    {
        private readonly QL_CuaHangDienThoaiEntities db = new QL_CuaHangDienThoaiEntities();

        private static SanPhamApiDto MapDto(SanPham s)
        {
            return new SanPhamApiDto
            {
                MaSP = s.MaSP,
                TenSP = s.TenSP,
                MaSKU = s.MaSKU,
                MaLoai = s.MaLoai,
                TenLoai = s.LoaiSanPham != null ? s.LoaiSanPham.TenLoai : "",
                MaTH = s.MaTH,
                TenTH = s.ThuongHieu != null ? s.ThuongHieu.TenTH : "",
                GiaGoc = s.GiaGoc,
                GiaBan = s.GiaBan,
                SoLuongTon = s.SoLuongTon,
                SoLuongDaBan = s.SoLuongDaBan,
                HinhAnh = "/Images/product/" + s.HinhAnh,
                RAM = s.RAM,
                BoNhoTrong = s.BoNhoTrong,
                ChipCPU = s.ChipCPU,
                DungLuongPin = s.DungLuongPin,
                TrangThai = s.TrangThai,
                ManHinh = s.ManHinh,
                CameraSau = s.CameraSau,
                CameraTruoc = s.CameraTruoc,
                HeDieuHanh = s.HeDieuHanh,
                MauSac = s.MauSac,
                BaoHanh = s.BaoHanh,
                MoTaNgan = s.MoTaNgan,
                DiemAnTuTu = s.DiemAnTuTu,
                DiemDanhGia = s.DiemDanhGia,
                SoLuotDanhGia = s.SoLuotDanhGia,
                PhanTramGiam = s.PhanTramGiam,
                HoTro5G = s.HoTro5G,
                TraGop0PhanTram = s.TraGop0PhanTram,
                Model3D_Path = s.Model3D_Path
            };
        }

        private static string TaoBiDanh(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "san-pham";
            string s = text.ToLower().Trim();
            s = Regex.Replace(s, "[áàảạãăắằẳặẵâấầẩậẫ]", "a");
            s = Regex.Replace(s, "[éèẻẹẽêếềểệễ]", "e");
            s = Regex.Replace(s, "[íìỉịĩ]", "i");
            s = Regex.Replace(s, "[óòỏọõôốồổộỗơớờởợỡ]", "o");
            s = Regex.Replace(s, "[úùủụũưứừửựữ]", "u");
            s = Regex.Replace(s, "[ýỳỷỹỵ]", "y");
            s = s.Replace("đ", "d");
            s = Regex.Replace(s, "[^a-z0-9\\s-]", "");
            s = Regex.Replace(s, "\\s+", "-").Trim('-');
            return string.IsNullOrEmpty(s) ? "san-pham" : s;
        }

        // GET: api/SanPham/Metadata
        [HttpGet]
        [Route("api/SanPham/Metadata")]
        public IHttpActionResult GetMetadata()
        {
            var loais = db.LoaiSanPhams
                .Where(l => l.TrangThai)
                .OrderBy(l => l.ThuTuHienThi)
                .Select(l => new { maLoai = l.MaLoai, tenLoai = l.TenLoai })
                .ToList();

            var thuongHieus = db.ThuongHieux
                .Where(t => t.TrangThai)
                .OrderBy(t => t.ThuTuHienThi)
                .Select(t => new { maTH = t.MaTH, tenTH = t.TenTH })
                .ToList();

            return Ok(new { success = true, loais = loais, thuongHieus = thuongHieus });
        }

        // GET: api/SanPham/ThongKeNhanh
        [HttpGet]
        [Route("api/SanPham/ThongKeNhanh")]
        public IHttpActionResult ThongKeNhanh()
        {
            var active = db.SanPhams
                .Include(s => s.ThuongHieu)
                .Where(s => s.TrangThai)
                .ToList();

            var topHang = active
                .GroupBy(s => s.ThuongHieu != null ? s.ThuongHieu.TenTH : "Khác")
                .Select(g => new
                {
                    tenTH = g.Key,
                    soSanPham = g.Count(),
                    tongDaBan = g.Sum(x => x.SoLuongDaBan),
                    tongTon = g.Sum(x => x.SoLuongTon)
                })
                .OrderByDescending(x => x.tongDaBan)
                .Take(5)
                .ToList();

            return Ok(new
            {
                success = true,
                tongSanPham = active.Count,
                tongTonKho = active.Sum(s => s.SoLuongTon),
                tongDaBan = active.Sum(s => s.SoLuongDaBan),
                giaTrungBinh = active.Any() ? Math.Round(active.Average(s => s.GiaBan), 0) : 0m,
                soThuongHieu = db.ThuongHieux.Count(t => t.TrangThai),
                soDanhMuc = db.LoaiSanPhams.Count(l => l.TrangThai),
                topHang = topHang
            });
        }

        // GET: api/SanPham/SoSanh?ids=1,2,3
        [HttpGet]
        [Route("api/SanPham/SoSanh")]
        public IHttpActionResult SoSanh(string ids = "")
        {
            var idList = (ids ?? "")
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s =>
                {
                    int v;
                    return int.TryParse(s.Trim(), out v) ? v : 0;
                })
                .Where(v => v > 0)
                .Distinct()
                .Take(4)
                .ToList();

            var items = db.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .Where(s => s.TrangThai && idList.Contains(s.MaSP))
                .ToList()
                .OrderBy(s => idList.IndexOf(s.MaSP))
                .Select(MapDto)
                .ToList();

            int giaReNhatId = items.Any() ? items.OrderBy(x => x.GiaBan).First().MaSP : 0;
            int hieuNangManhNhatId = items.Any() ? items.OrderByDescending(x => x.DiemAnTuTu).First().MaSP : 0;
            int pinLonNhatId = 0;
            if (items.Any())
            {
                pinLonNhatId = items.OrderByDescending(x =>
                {
                    var m = Regex.Match(x.DungLuongPin ?? "", @"\d+");
                    int mah;
                    return m.Success && int.TryParse(m.Value, out mah) ? mah : 0;
                }).First().MaSP;
            }

            return Ok(new
            {
                success = true,
                count = items.Count,
                items = items,
                highlights = new
                {
                    giaReNhatId = giaReNhatId,
                    hieuNangManhNhatId = hieuNangManhNhatId,
                    pinLonNhatId = pinLonNhatId
                }
            });
        }

        // GET: api/SanPham
        [HttpGet]
        public IHttpActionResult GetAll(string tuKhoa = null, int? maLoai = null, int? maTH = null)
        {
            var query = db.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .Where(s => s.TrangThai);

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(s => s.TenSP.ToLower().Contains(kw) || s.MaSKU.ToLower().Contains(kw));
            }
            if (maLoai.HasValue && maLoai.Value > 0)
            {
                query = query.Where(s => s.MaLoai == maLoai.Value);
            }
            if (maTH.HasValue && maTH.Value > 0)
            {
                query = query.Where(s => s.MaTH == maTH.Value);
            }

            var list = query
                .OrderByDescending(s => s.SoLuongDaBan)
                .ThenByDescending(s => s.MaSP)
                .ToList()
                .Select(MapDto)
                .ToList();

            return Ok(list);
        }

        // GET: api/SanPham/5
        [HttpGet]
        public IHttpActionResult GetById(int id)
        {
            var sp = db.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .FirstOrDefault(s => s.MaSP == id && s.TrangThai);

            if (sp == null)
                return Content(HttpStatusCode.NotFound, new { success = false, message = "Không tìm thấy sản phẩm #" + id });

            return Ok(MapDto(sp));
        }

        // POST: api/SanPham
        [HttpPost]
        public IHttpActionResult Create([FromBody] SanPhamUpsertRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TenSP) || req.GiaBan <= 0)
            {
                return Content(HttpStatusCode.BadRequest, new
                {
                    success = false,
                    message = "Vui lòng nhập Tên sản phẩm hợp lệ và Giá bán > 0."
                });
            }

            string tenTrim = req.TenSP.Trim();
            if (db.SanPhams.Any(s => s.TenSP.ToLower() == tenTrim.ToLower() && s.TrangThai))
            {
                return Content(HttpStatusCode.BadRequest, new
                {
                    success = false,
                    message = "Tên sản phẩm \"" + tenTrim + "\" đã tồn tại."
                });
            }

            string sku = string.IsNullOrWhiteSpace(req.MaSKU)
                ? ("API-" + DateTime.Now.ToString("yyMMddHHmmss"))
                : req.MaSKU.Trim().ToUpper();
            if (db.SanPhams.Any(s => s.MaSKU.ToUpper() == sku))
            {
                sku = sku + "-" + new Random().Next(100, 999);
            }

            int maLoai = req.MaLoai.HasValue && db.LoaiSanPhams.Any(l => l.MaLoai == req.MaLoai.Value)
                ? req.MaLoai.Value
                : db.LoaiSanPhams.OrderBy(l => l.MaLoai).Select(l => l.MaLoai).FirstOrDefault();

            int maTH = req.MaTH.HasValue && db.ThuongHieux.Any(t => t.MaTH == req.MaTH.Value)
                ? req.MaTH.Value
                : db.ThuongHieux.OrderBy(t => t.MaTH).Select(t => t.MaTH).FirstOrDefault();

            decimal giaBan = req.GiaBan;
            decimal giaGoc = req.GiaGoc >= giaBan ? req.GiaGoc : giaBan;

            string biDanh = TaoBiDanh(tenTrim);
            if (db.SanPhams.Any(s => s.BiDanh == biDanh))
            {
                biDanh += "-" + DateTime.Now.ToString("mmss");
            }

            var sp = new SanPham
            {
                TenSP = tenTrim,
                MaSKU = sku,
                BiDanh = biDanh,
                MaLoai = maLoai,
                MaTH = maTH,
                GiaGoc = giaGoc,
                GiaBan = giaBan,
                NhanKhuyenMai = "moiramat",
                SoLuongTon = req.SoLuongTon.HasValue && req.SoLuongTon.Value >= 0 ? req.SoLuongTon.Value : 20,
                SoLuongDaBan = 0,
                HinhChinh = "iphone-18-pro-max.png",
                Model3D_Path = "/Content/Models3D/iphone18promax.glb",
                ManHinh = "OLED 6.7 inch 120Hz",
                HeDieuHanh = "iOS / Android",
                CameraSau = "48MP Pro",
                CameraTruoc = "12MP",
                ChipCPU = string.IsNullOrWhiteSpace(req.ChipCPU) ? "Flagship SoC" : req.ChipCPU.Trim(),
                RAM = string.IsNullOrWhiteSpace(req.RAM) ? "12 GB" : req.RAM.Trim(),
                BoNhoTrong = string.IsNullOrWhiteSpace(req.BoNhoTrong) ? "256 GB" : req.BoNhoTrong.Trim(),
                DungLuongPin = string.IsNullOrWhiteSpace(req.DungLuongPin) ? "5000 mAh" : req.DungLuongPin.Trim(),
                CongSac = "USB-C",
                TheSim = "2 SIM 5G",
                MauSac = "Titan Tự Nhiên, Đen, Trắng",
                DiemAnTuTu = 1800000,
                BaoHanh = "12 tháng chính hãng",
                SanPhamMoi = true,
                SanPhamHot = false,
                TraGop0PhanTram = true,
                HoTro5G = true,
                TrangThai = true,
                MoTaNgan = string.IsNullOrWhiteSpace(req.MoTaNgan) ? "Sản phẩm thêm mới qua RESTful Web API." : req.MoTaNgan.Trim(),
                DiemDanhGia = 5.0m,
                SoLuotDanhGia = 0,
                LuotXem = 0,
                NgayTao = DateTime.Now,
                NgayCapNhat = DateTime.Now
            };

            db.SanPhams.Add(sp);
            db.SaveChanges();

            var created = db.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .FirstOrDefault(s => s.MaSP == sp.MaSP);

            return Ok(new
            {
                success = true,
                message = "Thêm mới sản phẩm qua Web API thành công!",
                data = MapDto(created)
            });
        }

        // PUT: api/SanPham/5
        [HttpPut]
        public IHttpActionResult Update(int id, [FromBody] SanPhamUpsertRequest req)
        {
            if (req == null)
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Dữ liệu cập nhật không hợp lệ." });

            var sp = db.SanPhams.FirstOrDefault(s => s.MaSP == id);
            if (sp == null)
                return Content(HttpStatusCode.NotFound, new { success = false, message = "Không tìm thấy sản phẩm #" + id });

            if (!string.IsNullOrWhiteSpace(req.TenSP)) sp.TenSP = req.TenSP.Trim();
            if (req.GiaBan > 0) sp.GiaBan = req.GiaBan;
            if (req.GiaGoc > 0) sp.GiaGoc = req.GiaGoc;
            if (sp.GiaGoc < sp.GiaBan) sp.GiaGoc = sp.GiaBan;
            if (req.SoLuongTon.HasValue && req.SoLuongTon.Value >= 0) sp.SoLuongTon = req.SoLuongTon.Value;
            if (!string.IsNullOrWhiteSpace(req.RAM)) sp.RAM = req.RAM.Trim();
            if (!string.IsNullOrWhiteSpace(req.BoNhoTrong)) sp.BoNhoTrong = req.BoNhoTrong.Trim();
            if (!string.IsNullOrWhiteSpace(req.ChipCPU)) sp.ChipCPU = req.ChipCPU.Trim();
            if (!string.IsNullOrWhiteSpace(req.DungLuongPin)) sp.DungLuongPin = req.DungLuongPin.Trim();
            if (req.MaLoai.HasValue && db.LoaiSanPhams.Any(l => l.MaLoai == req.MaLoai.Value)) sp.MaLoai = req.MaLoai.Value;
            if (req.MaTH.HasValue && db.ThuongHieux.Any(t => t.MaTH == req.MaTH.Value)) sp.MaTH = req.MaTH.Value;

            sp.NgayCapNhat = DateTime.Now;
            db.SaveChanges();

            var updated = db.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .FirstOrDefault(s => s.MaSP == id);

            return Ok(new
            {
                success = true,
                message = "Cập nhật sản phẩm #" + id + " qua Web API thành công!",
                data = MapDto(updated)
            });
        }

        // DELETE: api/SanPham/5
        [HttpDelete]
        public IHttpActionResult Delete(int id)
        {
            var sp = db.SanPhams
                .Include(s => s.ChiTietDonHangs)
                .Include(s => s.DanhGias)
                .Include(s => s.HinhAnhSanPhams)
                .FirstOrDefault(s => s.MaSP == id);

            if (sp == null)
                return Content(HttpStatusCode.NotFound, new { success = false, message = "Không tìm thấy sản phẩm #" + id });

            if (sp.ChiTietDonHangs != null && sp.ChiTietDonHangs.Any())
            {
                sp.TrangThai = false;
                sp.NgayCapNhat = DateTime.Now;
                db.SaveChanges();
                return Ok(new
                {
                    success = true,
                    softDeleted = true,
                    message = "Sản phẩm đã có đơn hàng nên chuyển sang ẩn (TrangThai = false) để bảo toàn lịch sử đơn."
                });
            }

            if (sp.HinhAnhSanPhams != null && sp.HinhAnhSanPhams.Any())
                db.HinhAnhSanPhams.RemoveRange(sp.HinhAnhSanPhams);
            if (sp.DanhGias != null && sp.DanhGias.Any())
                db.DanhGias.RemoveRange(sp.DanhGias);

            db.SanPhams.Remove(sp);
            db.SaveChanges();

            return Ok(new
            {
                success = true,
                softDeleted = false,
                message = "Đã xóa sản phẩm #" + id + " khỏi hệ thống qua Web API!"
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
