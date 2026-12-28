using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using Đồ_án_nhóm_7.Models;

namespace Đồ_án_nhóm_7.Controllers
{
    public class CuaHangController : Controller
    {
        private QL_CuaHangDienThoaiEntities db = new QL_CuaHangDienThoaiEntities();

        public static string BoDauTiengViet(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char c in normalized)
            {
                UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(c);
                if (uc != UnicodeCategory.NonSpacingMark)
                {
                    if (c == 'đ') sb.Append('d');
                    else sb.Append(c);
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static bool MatchTokenInText(string text, string token)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(token)) return false;
            if (Regex.IsMatch(token, @"^\d+$"))
            {
                return Regex.IsMatch(text, @"(?:\b|[a-z])" + Regex.Escape(token) + @"\b");
            }
            return text.Contains(token);
        }

        public ActionResult Index()
        {
            return RedirectToAction("TrangChu");
        }

        [ChildActionOnly]
        public ActionResult MenuPartial()
        {
            var loaiCha = db.LoaiSanPhams
                            .Include("LoaiSanPham1.SanPhams")
                            .Include(l => l.SanPhams)
                            .Where(l => l.TrangThai && l.MaLoaiCha == null)
                            .OrderBy(l => l.ThuTuHienThi)
                            .ToList();

            var thuongHieu = db.ThuongHieux
                               .Include(t => t.SanPhams)
                               .Where(t => t.TrangThai)
                               .OrderBy(t => t.ThuTuHienThi)
                               .ToList();

            ViewBag.ThuongHieus = thuongHieu;
            ViewBag.MenuThuongHieu = thuongHieu;
            return PartialView("MenuPartial", loaiCha);
        }

        public ActionResult TrangChu()
        {
            var dsSanPham = db.SanPhams
                              .Include(s => s.LoaiSanPham)
                              .Include(s => s.ThuongHieu)
                              .Where(s => s.TrangThai)
                              .OrderByDescending(s => s.SanPhamHot)
                              .ThenByDescending(s => s.SanPhamMoi)
                              .ThenByDescending(s => s.MaSP)
                              .ToList();

            var dsTH = db.ThuongHieux.Where(t => t.TrangThai).OrderBy(t => t.ThuTuHienThi).ToList();
            var dsKM = db.KhuyenMais.Where(k => k.TrangThai && k.NgayKetThuc >= DateTime.Now && k.DaSuDung < k.SoLuongMa).ToList();

            ViewBag.SanPhamMoi = dsSanPham.Where(s => s.SanPhamMoi).Take(8).ToList();
            ViewBag.SanPhamHot = dsSanPham.Where(s => s.SanPhamHot).Take(8).ToList();
            ViewBag.ThuongHieus = dsTH;
            ViewBag.DanhSachThuongHieu = dsTH;
            ViewBag.LoaiCon = db.LoaiSanPhams.Where(l => l.TrangThai && l.MaLoaiCha != null).OrderBy(l => l.ThuTuHienThi).ToList();
            ViewBag.KhuyenMais = dsKM;
            ViewBag.DanhSachKhuyenMai = dsKM;

            return View(dsSanPham);
        }

        public ActionResult DanhSachSanPham(int? maLoai, int? maTH, string tuKhoa, string mucGia, decimal? giaTu, decimal? giaDen, string ram, string rom, string sapXep)
        {
            var query = db.SanPhams
                          .Include(s => s.LoaiSanPham)
                          .Include(s => s.ThuongHieu)
                          .Where(s => s.TrangThai)
                          .AsQueryable();

            string tieuDeTrang = "Tất cả điện thoại chính hãng";

            if (maLoai.HasValue && maLoai.Value > 0)
            {
                var loaiChon = db.LoaiSanPhams.Include(l => l.LoaiSanPham1).FirstOrDefault(l => l.MaLoai == maLoai.Value);
                if (loaiChon != null)
                {
                    tieuDeTrang = "Danh mục: " + loaiChon.TenLoai;
                    if (loaiChon.MaLoaiCha == null && loaiChon.LoaiSanPham1.Any())
                    {
                        var dsMaLoaiCon = loaiChon.LoaiSanPham1.Select(c => c.MaLoai).ToList();
                        dsMaLoaiCon.Add(loaiChon.MaLoai);
                        query = query.Where(s => dsMaLoaiCon.Contains(s.MaLoai));
                    }
                    else
                    {
                        query = query.Where(s => s.MaLoai == maLoai.Value);
                    }
                }
            }

            if (maTH.HasValue && maTH.Value > 0)
            {
                var hangChon = db.ThuongHieux.FirstOrDefault(t => t.MaTH == maTH.Value);
                if (hangChon != null)
                {
                    tieuDeTrang = (maLoai.HasValue && maLoai.Value > 0)
                        ? tieuDeTrang + " - Hãng " + hangChon.TenTH
                        : "Điện thoại " + hangChon.TenTH;
                    query = query.Where(s => s.MaTH == maTH.Value);
                }
            }

            if (!string.IsNullOrWhiteSpace(mucGia))
            {
                switch (mucGia)
                {
                    case "duoi-5tr":
                        query = query.Where(s => s.GiaBan < 5000000m);
                        break;
                    case "5-10tr":
                        query = query.Where(s => s.GiaBan >= 5000000m && s.GiaBan <= 10000000m);
                        break;
                    case "10-20tr":
                        query = query.Where(s => s.GiaBan > 10000000m && s.GiaBan <= 20000000m);
                        break;
                    case "tren-20tr":
                        query = query.Where(s => s.GiaBan > 20000000m);
                        break;
                }
            }

            if (giaTu.HasValue && giaTu.Value >= 0)
            {
                query = query.Where(s => s.GiaBan >= giaTu.Value);
            }

            if (giaDen.HasValue && giaDen.Value > 0)
            {
                query = query.Where(s => s.GiaBan <= giaDen.Value);
            }

            if (!string.IsNullOrWhiteSpace(ram))
            {
                string r = ram.Trim();
                query = query.Where(s => s.RAM != null && s.RAM.Contains(r));
            }

            if (!string.IsNullOrWhiteSpace(rom))
            {
                string ro = rom.Trim();
                query = query.Where(s => s.BoNhoTrong != null && s.BoNhoTrong.Contains(ro));
            }

            var ketQua = query.ToList();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kwRaw = tuKhoa.Trim().ToLowerInvariant();
                string kwNoSign = BoDauTiengViet(kwRaw);
                var cacTu = kwNoSign.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var cacSo = cacTu.Where(t => Regex.IsMatch(t, @"^\d+$")).ToList();

                var ketQuaCoDiem = new List<Tuple<SanPham, int>>();

                foreach (var s in ketQua)
                {
                    string tenLower = (s.TenSP ?? "").ToLowerInvariant();
                    string tenNoSign = BoDauTiengViet(tenLower);
                    string skuLower = (s.MaSKU ?? "").ToLowerInvariant();
                    string skuNoSign = BoDauTiengViet(skuLower);
                    string brandNoSign = BoDauTiengViet(s.ThuongHieu != null ? s.ThuongHieu.TenTH : "");
                    string loaiNoSign = BoDauTiengViet(s.LoaiSanPham != null ? s.LoaiSanPham.TenLoai : "");

                    // 1. Kiểm tra số thế hệ máy (ví dụ 16, 26, 8, 15): Bắt buộc Tên sản phẩm hoặc SKU phải chứa đúng số đó
                    bool trungKhopSo = true;
                    foreach (var so in cacSo)
                    {
                        if (!MatchTokenInText(tenNoSign, so) && !skuNoSign.Contains(so))
                        {
                            trungKhopSo = false;
                            break;
                        }
                    }
                    if (!trungKhopSo) continue;

                    // 2. Kiểm tra tất cả các từ trong từ khóa: Mỗi từ phải xuất hiện trong Tên, SKU, Hãng hoặc Nhóm loại
                    bool trungKhopTatCaTu = true;
                    int diem = 0;

                    foreach (var tu in cacTu)
                    {
                        if (MatchTokenInText(tenNoSign, tu))
                        {
                            diem += 300;
                        }
                        else if (skuNoSign.Contains(tu))
                        {
                            diem += 250;
                        }
                        else if (brandNoSign.Contains(tu))
                        {
                            diem += 150;
                        }
                        else if (loaiNoSign.Contains(tu))
                        {
                            diem += 100;
                        }
                        else
                        {
                            trungKhopTatCaTu = false;
                            break;
                        }
                    }

                    if (!trungKhopTatCaTu) continue;

                    // 3. Điểm thưởng cho cụm từ khớp nguyên văn chính xác
                    if (tenNoSign.Contains(kwNoSign) || tenLower.Contains(kwRaw))
                    {
                        diem += 1000;
                    }
                    if (tenNoSign.StartsWith(kwNoSign) || tenLower.StartsWith(kwRaw))
                    {
                        diem += 500;
                    }
                    if (skuNoSign.Contains(kwNoSign))
                    {
                        diem += 400;
                    }

                    ketQuaCoDiem.Add(new Tuple<SanPham, int>(s, diem));
                }

                if (string.IsNullOrWhiteSpace(sapXep) || sapXep == "ban-chay")
                {
                    ketQua = ketQuaCoDiem.OrderByDescending(x => x.Item2)
                                         .ThenByDescending(x => x.Item1.SoLuongDaBan)
                                         .Select(x => x.Item1)
                                         .ToList();
                }
                else
                {
                    switch (sapXep)
                    {
                        case "gia-tang":
                            ketQua = ketQuaCoDiem.OrderBy(x => x.Item1.GiaBan).Select(x => x.Item1).ToList();
                            break;
                        case "gia-giam":
                            ketQua = ketQuaCoDiem.OrderByDescending(x => x.Item1.GiaBan).Select(x => x.Item1).ToList();
                            break;
                        case "ten-az":
                        case "name_asc":
                            ketQua = ketQuaCoDiem.OrderBy(x => x.Item1.TenSP).Select(x => x.Item1).ToList();
                            break;
                        case "ten-za":
                        case "name_desc":
                            ketQua = ketQuaCoDiem.OrderByDescending(x => x.Item1.TenSP).Select(x => x.Item1).ToList();
                            break;
                        case "antutu":
                            ketQua = ketQuaCoDiem.OrderByDescending(x => x.Item1.DiemAnTuTu).Select(x => x.Item1).ToList();
                            break;
                        case "moi-nhat":
                        default:
                            ketQua = ketQuaCoDiem.OrderByDescending(x => x.Item2)
                                                 .ThenByDescending(x => x.Item1.SanPhamMoi)
                                                 .Select(x => x.Item1)
                                                 .ToList();
                            break;
                    }
                }

                tieuDeTrang = "Kết quả tìm kiếm cho: \"" + tuKhoa.Trim() + "\"";
            }
            else
            {
                switch (sapXep)
                {
                    case "gia-tang":
                        ketQua = ketQua.OrderBy(s => s.GiaBan).ToList();
                        break;
                    case "gia-giam":
                        ketQua = ketQua.OrderByDescending(s => s.GiaBan).ToList();
                        break;
                    case "ban-chay":
                        ketQua = ketQua.OrderByDescending(s => s.SoLuongDaBan).ToList();
                        break;
                    case "ten-az":
                    case "name_asc":
                        ketQua = ketQua.OrderBy(s => s.TenSP).ToList();
                        break;
                    case "ten-za":
                    case "name_desc":
                        ketQua = ketQua.OrderByDescending(s => s.TenSP).ToList();
                        break;
                    case "antutu":
                        ketQua = ketQua.OrderByDescending(s => s.DiemAnTuTu).ToList();
                        break;
                    case "moi-nhat":
                    default:
                        ketQua = ketQua.OrderByDescending(s => s.SanPhamMoi).ThenByDescending(s => s.MaSP).ToList();
                        break;
                }
            }

            ViewBag.TieuDeTrang = tieuDeTrang;
            ViewBag.SelectedMaLoai = maLoai;
            ViewBag.MaLoaiChon = maLoai;
            ViewBag.SelectedMaTH = maTH;
            ViewBag.MaTHChon = maTH;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.MucGia = mucGia;
            ViewBag.GiaTu = giaTu;
            ViewBag.GiaDen = giaDen;
            ViewBag.SelectedRam = ram;
            ViewBag.RamChon = ram;
            ViewBag.SelectedRom = rom;
            ViewBag.SapXep = sapXep;
            ViewBag.TongSoSanPham = ketQua.Count;

            var allLoai = db.LoaiSanPhams.Where(l => l.TrangThai).OrderBy(l => l.ThuTuHienThi).ToList();
            var allHang = db.ThuongHieux.Where(t => t.TrangThai).OrderBy(t => t.ThuTuHienThi).ToList();
            ViewBag.DanhSachLoai = allLoai;
            ViewBag.DanhSachHang = allHang;
            ViewBag.DanhSachThuongHieu = allHang;

            return View(ketQua);
        }

        public ActionResult SanPhamTheoLoai(int id)
        {
            return RedirectToAction("DanhSachSanPham", new { maLoai = id });
        }

        public ActionResult SanPhamTheoHang(int id)
        {
            return RedirectToAction("DanhSachSanPham", new { maTH = id });
        }

        public ActionResult ChiTietSanPham(int? id)
        {
            if (!id.HasValue)
            {
                return RedirectToAction("DanhSachSanPham");
            }

            var sp = db.SanPhams
                       .Include(s => s.LoaiSanPham)
                       .Include(s => s.ThuongHieu)
                       .Include(s => s.HinhAnhSanPhams)
                       .Include(s => s.DanhGias.Select(d => d.KhachHang))
                       .FirstOrDefault(s => s.MaSP == id.Value);

            if (sp == null)
            {
                return HttpNotFound();
            }

            sp.LuotXem += 1;
            db.SaveChanges();

            var spLienQuan = db.SanPhams
                               .Include(s => s.LoaiSanPham)
                               .Include(s => s.ThuongHieu)
                               .Where(s => s.TrangThai && s.MaSP != sp.MaSP && (s.MaLoai == sp.MaLoai || s.MaTH == sp.MaTH))
                               .OrderByDescending(s => s.MaLoai == sp.MaLoai)
                               .ThenBy(s => Math.Abs(s.GiaBan - sp.GiaBan))
                               .Take(4)
                               .ToList();

            ViewBag.SanPhamLienQuan = spLienQuan;
            return View(sp);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemDanhGia(int maSP, int soSao, string tieuDe, string noiDung)
        {
            return GuiDanhGia(maSP, soSao, tieuDe, noiDung);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GuiDanhGia(int maSP, int soSao, string tieuDe, string noiDung)
        {
            var kh = Session["KhachHang"] as KhachHang;
            if (kh == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản để gửi đánh giá sản phẩm!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action("ChiTietSanPham", "CuaHang", new { id = maSP }) });
            }

            if (soSao < 1 || soSao > 5) soSao = 5;

            var dg = new DanhGia
            {
                MaSP = maSP,
                MaKH = kh.MaKH,
                SoSao = soSao,
                TieuDe = string.IsNullOrWhiteSpace(tieuDe) ? "Đánh giá sản phẩm" : tieuDe.Trim(),
                NoiDung = string.IsNullOrWhiteSpace(noiDung) ? "Sản phẩm chất lượng tốt." : noiDung.Trim(),
                DaMuaHang = db.DonHangs.Any(d => d.MaKH == kh.MaKH && d.ChiTietDonHangs.Any(ct => ct.MaSP == maSP)),
                NgayDanhGia = DateTime.Now,
                TrangThai = true
            };

            db.DanhGias.Add(dg);
            db.SaveChanges();

            var sp = db.SanPhams.Include(s => s.DanhGias).FirstOrDefault(s => s.MaSP == maSP);
            if (sp != null && sp.DanhGias.Any(x => x.TrangThai))
            {
                var dsHien = sp.DanhGias.Where(x => x.TrangThai).ToList();
                sp.SoLuotDanhGia = dsHien.Count;
                sp.DiemDanhGia = Math.Round((decimal)dsHien.Average(x => x.SoSao), 2);
                db.SaveChanges();
            }

            TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá cho sản phẩm!";
            return RedirectToAction("ChiTietSanPham", new { id = maSP });
        }

        public ActionResult GopYHeThong()
        {
            var dsGopY = db.PhanHoiGopies
                           .OrderByDescending(p => p.NgayGui)
                           .Take(20)
                           .ToList();
            ViewBag.DanhSachGopY = dsGopY;
            return View(dsGopY);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GopYHeThong(string HoTen, string Email, string DienThoai, string ChuDeGopY, int DanhGiaSaoWeb, string NoiDung)
        {
            if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(NoiDung))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ Họ tên và Nội dung góp ý!";
                return RedirectToAction("GopYHeThong");
            }

            var kh = Session["KhachHang"] as KhachHang;
            var ph = new PhanHoiGopY
            {
                MaKH = kh != null ? (int?)kh.MaKH : null,
                HoTen = HoTen.Trim(),
                Email = string.IsNullOrWhiteSpace(Email) ? "khachhang@phonestorepro.vn" : Email.Trim(),
                DienThoai = string.IsNullOrWhiteSpace(DienThoai) ? null : DienThoai.Trim(),
                ChuDeGopY = string.IsNullOrWhiteSpace(ChuDeGopY) ? "Góp ý giao diện & tính năng" : ChuDeGopY.Trim(),
                DanhGiaSaoWeb = (DanhGiaSaoWeb >= 1 && DanhGiaSaoWeb <= 5) ? DanhGiaSaoWeb : 5,
                NoiDung = NoiDung.Trim(),
                NgayGui = DateTime.Now,
                DaXuLy = false
            };

            db.PhanHoiGopies.Add(ph);
            db.SaveChanges();

            TempData["Success"] = "Gửi phản hồi góp ý thành công! Cảm ơn bạn đã trải nghiệm và đóng góp ý kiến cho nhóm.";
            return RedirectToAction("GopYHeThong");
        }

        [HttpGet]
        public JsonResult TimKiemAjax(string tuKhoa)
        {
            if (string.IsNullOrWhiteSpace(tuKhoa))
            {
                return Json(new { success = false, items = new object[] { } }, JsonRequestBehavior.AllowGet);
            }

            string kwRaw = tuKhoa.Trim().ToLowerInvariant();
            string kwNoSign = BoDauTiengViet(kwRaw);
            var cacTu = kwNoSign.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var cacSo = cacTu.Where(t => Regex.IsMatch(t, @"^\d+$")).ToList();

            var ds = db.SanPhams.Include(s => s.ThuongHieu).Include(s => s.LoaiSanPham).Where(s => s.TrangThai).ToList();
            var listKhop = new List<Tuple<SanPham, int>>();

            foreach (var s in ds)
            {
                string tenLower = (s.TenSP ?? "").ToLowerInvariant();
                string tenNoSign = BoDauTiengViet(tenLower);
                string skuLower = (s.MaSKU ?? "").ToLowerInvariant();
                string skuNoSign = BoDauTiengViet(skuLower);
                string brandNoSign = BoDauTiengViet(s.ThuongHieu != null ? s.ThuongHieu.TenTH : "");
                string loaiNoSign = BoDauTiengViet(s.LoaiSanPham != null ? s.LoaiSanPham.TenLoai : "");

                bool trungKhopSo = true;
                foreach (var so in cacSo)
                {
                    if (!MatchTokenInText(tenNoSign, so) && !skuNoSign.Contains(so))
                    {
                        trungKhopSo = false;
                        break;
                    }
                }
                if (!trungKhopSo) continue;

                bool trungKhop = true;
                int diem = 0;
                foreach (var tu in cacTu)
                {
                    if (MatchTokenInText(tenNoSign, tu)) diem += 300;
                    else if (skuNoSign.Contains(tu)) diem += 250;
                    else if (brandNoSign.Contains(tu)) diem += 150;
                    else if (loaiNoSign.Contains(tu)) diem += 100;
                    else { trungKhop = false; break; }
                }
                if (!trungKhop) continue;

                if (tenNoSign.Contains(kwNoSign) || tenLower.Contains(kwRaw)) diem += 1000;
                if (tenNoSign.StartsWith(kwNoSign) || tenLower.StartsWith(kwRaw)) diem += 500;
                if (skuNoSign.Contains(kwNoSign)) diem += 400;

                listKhop.Add(new Tuple<SanPham, int>(s, diem));
            }

            var items = listKhop.OrderByDescending(x => x.Item2)
                                .ThenByDescending(x => x.Item1.SoLuongDaBan)
                                .Take(6)
                                .Select(x => new
                                {
                                    maSP = x.Item1.MaSP,
                                    tenSP = x.Item1.TenSP,
                                    giaBan = x.Item1.GiaBan.ToString("N0") + " ₫",
                                    hinhAnh = Url.Content("~/Images/product/" + x.Item1.HinhAnh),
                                    hang = x.Item1.ThuongHieu != null ? x.Item1.ThuongHieu.TenTH : "",
                                    url = Url.Action("ChiTietSanPham", "CuaHang", new { id = x.Item1.MaSP })
                                }).ToList();

            return Json(new { success = true, items = items }, JsonRequestBehavior.AllowGet);
        }

        // =========================================================================
        // API Lấy danh sách Voucher trực tiếp từ CSDL đồng bộ cho Vòng Quay May Mắn
        // =========================================================================
        [HttpGet]
        public JsonResult LayDanhSachVoucherVongQuay()
        {
            DateTime now = DateTime.Now;
            var dsKM = db.KhuyenMais
                .Where(k => k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now && k.DaSuDung < k.SoLuongMa)
                .OrderByDescending(k => k.GiaTriGiam)
                .ToList();

            var colorPalette = new[]
            {
                new { c1 = "#0284c7", c2 = "#0369a1", icon = "🎁" },
                new { c1 = "#7c3aed", c2 = "#6d28d9", icon = "🎫" },
                new { c1 = "#059669", c2 = "#047857", icon = "🚀" },
                new { c1 = "#d97706", c2 = "#b45309", icon = "💰" },
                new { c1 = "#e11d48", c2 = "#be123c", icon = "👑" },
                new { c1 = "#2563eb", c2 = "#1d4ed8", icon = "⚡" },
                new { c1 = "#db2777", c2 = "#be185d", icon = "🎓" },
                new { c1 = "#4f46e5", c2 = "#3730a3", icon = "⭐" }
            };

            var sectors = new List<object>();
            int maxSectors = 8;
            int paletteIndex = 0;

            foreach (var km in dsKM)
            {
                if (sectors.Count >= maxSectors - 1) break;

                string label;
                bool isPhanTram = string.Equals(km.LoaiGiamGia, "PHAN_TRAM", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(km.LoaiGiamGia, "PhanTram", StringComparison.OrdinalIgnoreCase);

                if (isPhanTram)
                {
                    label = "GIẢM " + ((int)km.GiaTriGiam) + "%";
                }
                else
                {
                    if (km.GiaTriGiam >= 1000000m)
                    {
                        label = "GIẢM " + (km.GiaTriGiam / 1000000m).ToString("G29") + "TR";
                    }
                    else
                    {
                        label = (km.GiaTriGiam / 1000m).ToString("0") + ".000 ₫";
                    }
                }

                string sub = km.TenKM;
                if (!string.IsNullOrEmpty(sub) && sub.Length > 24)
                {
                    sub = sub.Substring(0, 24) + "...";
                }

                string desc = !string.IsNullOrWhiteSpace(km.MoTa)
                    ? km.MoTa
                    : ("Áp dụng giảm " + (isPhanTram ? (((int)km.GiaTriGiam) + "%") : (km.GiaTriGiam.ToString("N0") + "₫")) + " cho đơn từ " + km.DonHangToiThieu.ToString("N0") + "₫");

                var pal = colorPalette[paletteIndex % colorPalette.Length];
                paletteIndex++;

                sectors.Add(new
                {
                    code = km.MaCode,
                    label = label,
                    sub = sub,
                    color1 = pal.c1,
                    color2 = pal.c2,
                    icon = pal.icon,
                    desc = desc
                });
            }

            sectors.Add(new
            {
                code = "MAYMAN",
                label = "+1 LƯỢT QUAY",
                sub = "Thêm cơ hội may mắn",
                color1 = "#475569",
                color2 = "#334155",
                icon = "🔄",
                desc = "Bạn nhận thêm 1 lượt quay may mắn hoàn toàn miễn phí!"
            });

            if (sectors.Count < maxSectors)
            {
                var fallbackSectors = new[]
                {
                    new { code = "FREESHIP", label = "FREESHIP", sub = "Toàn quốc 30K", color1 = "#059669", color2 = "#047857", icon = "🚀", desc = "Miễn phí giao hàng hỏa tốc toàn quốc (giảm 30K)" },
                    new { code = "LUCKYSPIN50K", label = "50.000 ₫", sub = "Voucher May Mắn", color1 = "#7c3aed", color2 = "#6d28d9", icon = "🎫", desc = "Giảm 50.000₫ cho đơn từ 2.000.000₫" },
                    new { code = "LUCKYSPIN10", label = "GIẢM 10%", sub = "Quà tặng may mắn", color1 = "#0284c7", color2 = "#0369a1", icon = "🎁", desc = "Giảm 10% cho đơn từ 5.000.000₫" }
                };

                int fbIdx = 0;
                while (sectors.Count < maxSectors && fbIdx < fallbackSectors.Length)
                {
                    sectors.Add(fallbackSectors[fbIdx++]);
                }
            }

            return Json(new { success = true, sectors = sectors }, JsonRequestBehavior.AllowGet);
        }

        // 1. Trang Tra cứu Đơn hàng & Kiểm tra Voucher (tách riêng)
        public ActionResult TraCuuDonHang()
        {
            ViewBag.Title = "Tra Cứu Đơn Hàng & Voucher - PhoneStore Pro";
            ViewBag.MaDonMau = db.DonHangs
                .OrderByDescending(d => d.NgayDat)
                .Select(d => d.MaDonHangCode)
                .Take(6)
                .ToList();
            return View();
        }

        // 2. Trang So sánh Điện thoại bằng Web API & Ô tìm kiếm sổ xuống (tách riêng)
        public ActionResult SoSanhSanPham(string ids = "")
        {
            ViewBag.Title = "So Sánh Điện Thoại Chính Hãng - PhoneStore Pro";
            ViewBag.InitialIds = ids ?? "";
            return View();
        }

        // 3. Trung tâm Tích hợp Web API (Tỷ giá ngân hàng, Thời tiết, Địa giới 3 cấp, RESTful CRUD)
        public ActionResult TraCuuWebApi()
        {
            ViewBag.Title = "Trung Tâm Web API & Open APIs - PhoneStore Pro";
            return View();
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
