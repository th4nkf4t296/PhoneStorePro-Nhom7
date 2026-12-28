using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using Đồ_án_nhóm_7.Models;

namespace Đồ_án_nhóm_7.Controllers
{
    public class GioHangController : Controller
    {
        private readonly QL_CuaHangDienThoaiEntities db = new QL_CuaHangDienThoaiEntities();

        private static string ChuanHoaTuyChon(string input, string fallback)
        {
            string val = !string.IsNullOrWhiteSpace(input) ? input : fallback;
            if (string.IsNullOrWhiteSpace(val)) return "Mặc định";
            var first = val.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            val = !string.IsNullOrWhiteSpace(first) ? first.Trim() : val.Trim();
            if (val.Length > 50) val = val.Substring(0, 50);
            return val;
        }

        // Lấy danh sách giỏ hàng từ Session (tự động chuẩn hóa và bổ sung danh sách tùy chọn)
        public List<GioHangItem> LayGioHang()
        {
            var lstGioHang = Session["GioHang"] as List<GioHangItem>;
            if (lstGioHang == null)
            {
                lstGioHang = new List<GioHangItem>();
                Session["GioHang"] = lstGioHang;
            }
            else
            {
                foreach (var it in lstGioHang)
                {
                    it.MauSacChon = ChuanHoaTuyChon(it.MauSacChon, "Mặc định");
                    it.DungLuongChon = ChuanHoaTuyChon(it.DungLuongChon, "Tiêu chuẩn");
                    if (it.DanhSachMau == null || it.DanhSachMau.Count == 0 || it.DanhSachDungLuong == null || it.DanhSachDungLuong.Count == 0)
                    {
                        var spDb = db.SanPhams.Find(it.MaSP);
                        if (it.DanhSachMau == null || it.DanhSachMau.Count == 0)
                            it.DanhSachMau = GioHangItem.BuildDanhSachMau(spDb != null ? spDb.MauSac : it.MauSacChon, it.MauSacChon);
                        if (it.DanhSachDungLuong == null || it.DanhSachDungLuong.Count == 0)
                            it.DanhSachDungLuong = GioHangItem.BuildDanhSachDungLuong(spDb != null ? spDb.BoNhoTrong : it.DungLuongChon, it.DungLuongChon);
                    }
                    else
                    {
                        it.DanhSachMau = GioHangItem.BuildDanhSachMau(string.Join(",", it.DanhSachMau), it.MauSacChon);
                        it.DanhSachDungLuong = GioHangItem.BuildDanhSachDungLuong(string.Join(",", it.DanhSachDungLuong), it.DungLuongChon);
                    }
                }
            }
            return lstGioHang;
        }

        // Tính tổng số lượng tất cả sản phẩm trong giỏ (cho badge header)
        private int TongSoLuong()
        {
            var lst = Session["GioHang"] as List<GioHangItem>;
            return lst != null ? lst.Sum(n => n.SoLuong) : 0;
        }

        // Tính tổng số lượng sản phẩm ĐƯỢC TÍCH CHỌN mua
        private int TongSoLuongDaChon(List<GioHangItem> lst = null)
        {
            lst = lst ?? LayGioHang();
            return lst.Where(n => n.DuocChon).Sum(n => n.SoLuong);
        }

        // Tính tổng tiền hàng sản phẩm ĐƯỢC TÍCH CHỌN mua
        private decimal TongTienHang(List<GioHangItem> lst = null)
        {
            lst = lst ?? LayGioHang();
            return lst.Where(n => n.DuocChon).Sum(n => n.ThanhTien);
        }

        private void TinhToanGioHang(List<GioHangItem> lst, out decimal tongTienHang, out decimal soTienGiam, out decimal phiGiaoHang, out decimal tongThanhToan)
        {
            tongTienHang = TongTienHang(lst);
            if (tongTienHang <= 0m)
            {
                soTienGiam = 0m;
                phiGiaoHang = 0m;
                tongThanhToan = 0m;
                return;
            }
            soTienGiam = TinhSoTienGiam(tongTienHang);
            phiGiaoHang = tongTienHang >= 5000000m ? 0m : 30000m;
            tongThanhToan = Math.Max(0m, tongTienHang - soTienGiam + phiGiaoHang);
        }

        private string MatchOptionOrKeep(List<string> allowed, string candidate, string current)
        {
            if (string.IsNullOrWhiteSpace(candidate) || allowed == null || allowed.Count == 0)
                return current;
            string trim = candidate.Trim();
            var matched = allowed.FirstOrDefault(x => string.Equals(x, trim, StringComparison.OrdinalIgnoreCase));
            return matched ?? current;
        }

        private bool ApplyCartItemUpdate(
            List<GioHangItem> lstGioHang,
            GioHangItem item,
            int maxTon,
            int txtSoLuong,
            string mauSacMoi,
            string dungLuongMoi,
            out bool merged,
            out string msg)
        {
            merged = false;
            if (txtSoLuong <= 0)
            {
                lstGioHang.Remove(item);
                msg = "Đã xóa \"" + item.TenSP + "\" khỏi giỏ hàng.";
                return true;
            }

            string targetMau = MatchOptionOrKeep(item.DanhSachMau, mauSacMoi, item.MauSacChon);
            string targetRom = MatchOptionOrKeep(item.DanhSachDungLuong, dungLuongMoi, item.DungLuongChon);

            var duplicate = lstGioHang.FirstOrDefault(n =>
                !ReferenceEquals(n, item) &&
                n.MaSP == item.MaSP &&
                string.Equals(n.MauSacChon, targetMau, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(n.DungLuongChon, targetRom, StringComparison.OrdinalIgnoreCase));

            if (duplicate != null)
            {
                int combinedQty = duplicate.SoLuong + txtSoLuong;
                bool capped = combinedQty > maxTon;
                duplicate.SoLuong = capped ? maxTon : combinedQty;
                duplicate.DuocChon = duplicate.DuocChon || item.DuocChon;
                duplicate.SoLuongTonKho = maxTon;
                lstGioHang.Remove(item);
                merged = true;
                msg = capped
                    ? "Đã gộp phiên bản \"" + targetMau + " • " + targetRom + "\" theo giới hạn tồn kho (" + maxTon + " máy)."
                    : "Đã gộp \"" + item.TenSP + "\" (" + targetMau + " • " + targetRom + ") thành SL: " + duplicate.SoLuong + ".";
                return true;
            }

            if (txtSoLuong > maxTon)
            {
                item.SoLuong = maxTon;
                msg = "Số lượng tồn kho của \"" + item.TenSP + "\" chỉ còn " + maxTon + " máy.";
                return false;
            }

            item.SoLuong = txtSoLuong;
            item.MauSacChon = targetMau;
            item.DungLuongChon = targetRom;
            msg = "Đã cập nhật \"" + item.TenSP + "\" (" + item.MauSacChon + " • " + item.DungLuongChon + ", SL: " + item.SoLuong + ").";
            return true;
        }

        // Tính số tiền giảm giá theo mã khuyến mãi trong Session
        private decimal TinhSoTienGiam(decimal tongTienHang)
        {
            if (Session["MaKM"] == null || tongTienHang <= 0) return 0m;

            int maKM = Convert.ToInt32(Session["MaKM"]);
            var km = db.KhuyenMais.FirstOrDefault(k => k.MaKM == maKM && k.TrangThai);
            if (km == null)
            {
                Session["MaKM"] = null;
                Session["MaCodeKM"] = null;
                return 0m;
            }

            DateTime now = DateTime.Now;
            if (now < km.NgayBatDau || now > km.NgayKetThuc || km.DaSuDung >= km.SoLuongMa || tongTienHang < km.DonHangToiThieu)
            {
                Session["MaKM"] = null;
                Session["MaCodeKM"] = null;
                return 0m;
            }

            decimal giam = 0m;
            if (string.Equals(km.LoaiGiamGia, "PhanTram", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(km.LoaiGiamGia, "PHAN_TRAM", StringComparison.OrdinalIgnoreCase))
            {
                giam = Math.Round(tongTienHang * km.GiaTriGiam / 100m, 0);
                if (km.GiamToiDa.HasValue && giam > km.GiamToiDa.Value)
                {
                    giam = km.GiamToiDa.Value;
                }
            }
            else
            {
                giam = km.GiaTriGiam;
            }

            if (giam > tongTienHang) giam = tongTienHang;
            return giam;
        }

        [ChildActionOnly]
        public ActionResult GioHangPartial()
        {
            ViewBag.TongSoLuong = TongSoLuong();
            ViewBag.TongTien = TongTienHang();
            return PartialView();
        }

        // Thêm vào giỏ hàng (1 hoặc n sản phẩm, tùy chọn màu sắc & dung lượng)
        public ActionResult ThemGioHang(int maSP, string strURL, int soLuong = 1, string mauSac = "", string dungLuong = "", bool muaNgay = false)
        {
            var sp = db.SanPhams.Find(maSP);
            if (sp == null || !sp.TrangThai)
            {
                TempData["Error"] = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh!";
                return RedirectToAction("DanhSachSanPham", "CuaHang");
            }

            if (sp.SoLuongTon <= 0)
            {
                TempData["Error"] = "Sản phẩm \"" + sp.TenSP + "\" hiện đang tạm hết hàng!";
                if (!string.IsNullOrEmpty(strURL)) return Redirect(strURL);
                return RedirectToAction("ChiTietSanPham", "CuaHang", new { id = maSP });
            }

            if (soLuong < 1) soLuong = 1;
            mauSac = ChuanHoaTuyChon(mauSac, sp.MauSac ?? "Mặc định");
            dungLuong = ChuanHoaTuyChon(dungLuong, sp.BoNhoTrong ?? "Tiêu chuẩn");

            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(n => n.MaSP == maSP && n.MauSacChon == mauSac && n.DungLuongChon == dungLuong);

            if (item == null)
            {
                int slThem = soLuong > sp.SoLuongTon ? sp.SoLuongTon : soLuong;
                item = new GioHangItem(sp, slThem, mauSac, dungLuong);
                lstGioHang.Add(item);
            }
            else
            {
                int slMoi = item.SoLuong + soLuong;
                item.SoLuong = slMoi > sp.SoLuongTon ? sp.SoLuongTon : slMoi;
            }

            TempData["Success"] = "Đã thêm \"" + sp.TenSP + "\" (" + mauSac + " - " + dungLuong + ") vào giỏ hàng!";

            if (muaNgay)
            {
                return RedirectToAction("XemGioHang");
            }

            if (!string.IsNullOrEmpty(strURL))
            {
                return Redirect(strURL);
            }
            return RedirectToAction("XemGioHang");
        }

        // Xem giỏ hàng và hiệu chỉnh
        public ActionResult XemGioHang()
        {
            var lstGioHang = LayGioHang();
            decimal tongTienHang, soTienGiam, phiGiaoHang, tongThanhToan;
            TinhToanGioHang(lstGioHang, out tongTienHang, out soTienGiam, out phiGiaoHang, out tongThanhToan);

            ViewBag.TongSoLuong = TongSoLuong();
            ViewBag.TongSoLuongDaChon = TongSoLuongDaChon(lstGioHang);
            ViewBag.SoDongDaChon = lstGioHang.Count(x => x.DuocChon);
            ViewBag.TatCaDuocChon = lstGioHang.Any() && lstGioHang.All(x => x.DuocChon);
            ViewBag.TongTienHang = tongTienHang;
            ViewBag.SoTienGiam = soTienGiam;
            ViewBag.PhiGiaoHang = phiGiaoHang;
            ViewBag.TongThanhToan = tongThanhToan;
            ViewBag.MaCodeKM = Session["MaCodeKM"] as string;

            // Gợi ý các mã khuyến mãi đang có hiệu lực
            DateTime now = DateTime.Now;
            ViewBag.DsKhuyenMai = db.KhuyenMais
                .Where(k => k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now && k.DaSuDung < k.SoLuongMa)
                .OrderBy(k => k.DonHangToiThieu)
                .ToList();

            return View(lstGioHang);
        }

        // Cập nhật số lượng hoặc tùy chọn màu sắc/dung lượng trong giỏ
        [HttpPost]
        public ActionResult CapNhatGioHang(int maSP, string mauSacCu, string dungLuongCu, int txtSoLuong, string mauSacMoi = "", string dungLuongMoi = "")
        {
            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(n => n.MaSP == maSP && n.MauSacChon == mauSacCu && n.DungLuongChon == dungLuongCu);

            if (item != null)
            {
                var sp = db.SanPhams.Find(maSP);
                int maxTon = sp != null ? Math.Max(0, sp.SoLuongTon) : item.SoLuongTonKho;
                item.SoLuongTonKho = maxTon;
                bool merged;
                string msg;
                bool ok = ApplyCartItemUpdate(lstGioHang, item, maxTon, txtSoLuong, mauSacMoi, dungLuongMoi, out merged, out msg);
                TempData[ok ? "Success" : "Error"] = msg;
            }
            return RedirectToAction("XemGioHang");
        }

        // Xóa 1 sản phẩm khỏi giỏ
        public ActionResult XoaGioHang(int maSP, string mauSac = "", string dungLuong = "")
        {
            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(n =>
                n.MaSP == maSP &&
                (string.IsNullOrEmpty(mauSac) || n.MauSacChon == mauSac) &&
                (string.IsNullOrEmpty(dungLuong) || n.DungLuongChon == dungLuong));

            if (item != null)
            {
                lstGioHang.Remove(item);
                TempData["Success"] = "Đã xóa \"" + item.TenSP + "\" khỏi giỏ hàng.";
            }
            return RedirectToAction("XemGioHang");
        }

        // Xóa toàn bộ giỏ hàng
        public ActionResult XoaTatCaGioHang()
        {
            LayGioHang().Clear();
            Session["MaKM"] = null;
            Session["MaCodeKM"] = null;
            TempData["Success"] = "Đã làm trống toàn bộ giỏ hàng.";
            return RedirectToAction("XemGioHang");
        }

        // Áp dụng mã khuyến mãi
        [HttpPost]
        public ActionResult ApDungKhuyenMai(string maCode)
        {
            if (string.IsNullOrWhiteSpace(maCode))
            {
                TempData["Error"] = "Vui lòng nhập mã giảm giá!";
                return RedirectToAction("XemGioHang");
            }

            string code = maCode.Trim().ToUpper();
            DateTime now = DateTime.Now;
            var km = db.KhuyenMais.FirstOrDefault(k => k.MaCode.ToUpper() == code && k.TrangThai);

            if (km == null)
            {
                TempData["Error"] = "Mã khuyến mãi \"" + code + "\" không tồn tại hoặc đã bị vô hiệu hóa!";
                return RedirectToAction("XemGioHang");
            }

            if (now < km.NgayBatDau || now > km.NgayKetThuc)
            {
                TempData["Error"] = "Mã khuyến mãi \"" + code + "\" đã hết hạn hoặc chưa đến thời gian áp dụng!";
                return RedirectToAction("XemGioHang");
            }

            if (km.DaSuDung >= km.SoLuongMa)
            {
                TempData["Error"] = "Mã khuyến mãi \"" + code + "\" đã hết lượt sử dụng!";
                return RedirectToAction("XemGioHang");
            }

            decimal tongTien = TongTienHang(LayGioHang());
            if (tongTien <= 0m)
            {
                TempData["Error"] = "Vui lòng tích chọn ít nhất 1 sản phẩm trước khi áp dụng mã giảm giá!";
                return RedirectToAction("XemGioHang");
            }
            if (tongTien < km.DonHangToiThieu)
            {
                TempData["Error"] = string.Format("Đơn hàng tối thiểu phải đạt {0:N0} ₫ mới áp dụng được mã {1}!", km.DonHangToiThieu, code);
                return RedirectToAction("XemGioHang");
            }

            Session["MaKM"] = km.MaKM;
            Session["MaCodeKM"] = km.MaCode;
            TempData["Success"] = "Áp dụng mã giảm giá \"" + km.MaCode + "\" (" + km.TenKM + ") thành công!";
            return RedirectToAction("XemGioHang");
        }

        public ActionResult GoBoKhuyenMai()
        {
            Session["MaKM"] = null;
            Session["MaCodeKM"] = null;
            TempData["Success"] = "Đã gỡ bỏ mã giảm giá.";
            return RedirectToAction("XemGioHang");
        }

        // =========================================================================
        // AJAX JSON ENDPOINTS (Zero-Reload Cart Drawer, Stepper & Voucher Sync)
        // =========================================================================
        private object BuildCartPayload()
        {
            var lst = LayGioHang();
            decimal tongTienHang, soTienGiam, phiGiaoHang, tongThanhToan;
            TinhToanGioHang(lst, out tongTienHang, out soTienGiam, out phiGiaoHang, out tongThanhToan);

            decimal nguongFreeShip = 5000000m;
            decimal conThieu = Math.Max(0m, nguongFreeShip - tongTienHang);
            int freeShipPct = tongTienHang >= nguongFreeShip
                ? 100
                : (int)Math.Round(tongTienHang * 100m / nguongFreeShip);

            return new
            {
                tongSoLuong = lst.Sum(n => n.SoLuong),
                tongSoLuongDaChon = TongSoLuongDaChon(lst),
                soDongDaChon = lst.Count(n => n.DuocChon),
                tongSoDong = lst.Count,
                tatCaDuocChon = lst.Any() && lst.All(n => n.DuocChon),
                tongTienHang = tongTienHang,
                soTienGiam = soTienGiam,
                phiGiaoHang = phiGiaoHang,
                tongThanhToan = tongThanhToan,
                maCodeKM = Session["MaCodeKM"] as string ?? "",
                freeShipThreshold = nguongFreeShip,
                conThieuFreeShip = conThieu,
                freeShipPercent = freeShipPct,
                items = lst.Select(x => new
                {
                    maSP = x.MaSP,
                    tenSP = x.TenSP,
                    hinhAnh = Url.Content("~/Images/product/" + x.HinhAnh),
                    mauSacChon = x.MauSacChon,
                    dungLuongChon = x.DungLuongChon,
                    duocChon = x.DuocChon,
                    danhSachMau = x.DanhSachMau ?? new List<string>(),
                    danhSachDungLuong = x.DanhSachDungLuong ?? new List<string>(),
                    donGia = x.DonGia,
                    soLuong = x.SoLuong,
                    soLuongTonKho = x.SoLuongTonKho,
                    thanhTien = x.ThanhTien,
                    urlChiTiet = Url.Action("ChiTietSanPham", "CuaHang", new { id = x.MaSP })
                }).ToList()
            };
        }

        [HttpGet]
        public JsonResult LayGioHangJson()
        {
            return Json(new { success = true, cart = BuildCartPayload() }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult ChonSanPhamGioHangAjax(int? maSP = null, string mauSac = "", string dungLuong = "", bool duocChon = true, bool chonTatCa = false)
        {
            var lstGioHang = LayGioHang();
            if (chonTatCa)
            {
                foreach (var it in lstGioHang)
                {
                    it.DuocChon = duocChon;
                }
            }
            else if (maSP.HasValue)
            {
                var item = lstGioHang.FirstOrDefault(n =>
                    n.MaSP == maSP.Value &&
                    (string.IsNullOrEmpty(mauSac) || string.Equals(n.MauSacChon, mauSac, StringComparison.OrdinalIgnoreCase)) &&
                    (string.IsNullOrEmpty(dungLuong) || string.Equals(n.DungLuongChon, dungLuong, StringComparison.OrdinalIgnoreCase)));
                if (item != null)
                {
                    item.DuocChon = duocChon;
                }
            }

            return Json(new { success = true, cart = BuildCartPayload() });
        }

        [HttpPost]
        public JsonResult ThemGioHangAjax(int maSP, int soLuong = 1, string mauSac = "", string dungLuong = "")
        {
            var sp = db.SanPhams.Include(s => s.ThuongHieu).FirstOrDefault(s => s.MaSP == maSP);
            if (sp == null || !sp.TrangThai)
            {
                return Json(new { success = false, message = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh!", cart = BuildCartPayload() });
            }

            if (sp.SoLuongTon <= 0)
            {
                return Json(new { success = false, message = "Sản phẩm \"" + sp.TenSP + "\" hiện đang tạm hết hàng!", cart = BuildCartPayload() });
            }

            if (soLuong < 1) soLuong = 1;
            mauSac = ChuanHoaTuyChon(mauSac, sp.MauSac ?? "Mặc định");
            dungLuong = ChuanHoaTuyChon(dungLuong, sp.BoNhoTrong ?? "Tiêu chuẩn");

            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(n => n.MaSP == maSP && n.MauSacChon == mauSac && n.DungLuongChon == dungLuong);
            bool cappedStock = false;

            if (item == null)
            {
                int slThem = soLuong > sp.SoLuongTon ? sp.SoLuongTon : soLuong;
                cappedStock = soLuong > sp.SoLuongTon;
                item = new GioHangItem(sp, slThem, mauSac, dungLuong);
                lstGioHang.Add(item);
            }
            else
            {
                int slMoi = item.SoLuong + soLuong;
                if (slMoi > sp.SoLuongTon)
                {
                    slMoi = sp.SoLuongTon;
                    cappedStock = true;
                }
                item.SoLuong = slMoi;
            }

            string msg = cappedStock
                ? "Đã cập nhật \"" + sp.TenSP + "\" theo giới hạn tồn kho tối đa (" + sp.SoLuongTon + " máy)."
                : "Đã thêm \"" + sp.TenSP + "\" (" + mauSac + " • " + dungLuong + ") vào giỏ hàng!";

            return Json(new
            {
                success = true,
                message = msg,
                addedItem = new
                {
                    maSP = item.MaSP,
                    tenSP = item.TenSP,
                    hinhAnh = Url.Content("~/Images/product/" + item.HinhAnh),
                    mauSac = item.MauSacChon,
                    dungLuong = item.DungLuongChon,
                    donGia = item.DonGia,
                    soLuong = item.SoLuong
                },
                cart = BuildCartPayload()
            });
        }

        [HttpPost]
        public JsonResult CapNhatGioHangAjax(int maSP, string mauSacCu, string dungLuongCu, int txtSoLuong, string mauSacMoi = "", string dungLuongMoi = "")
        {
            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(n => n.MaSP == maSP && n.MauSacChon == mauSacCu && n.DungLuongChon == dungLuongCu);
            if (item == null)
            {
                return Json(new { success = false, merged = false, message = "Không tìm thấy sản phẩm trong giỏ hàng.", cart = BuildCartPayload() });
            }

            var sp = db.SanPhams.Find(maSP);
            int maxTon = sp != null ? Math.Max(0, sp.SoLuongTon) : item.SoLuongTonKho;
            item.SoLuongTonKho = maxTon;

            bool merged;
            string msg;
            bool ok = ApplyCartItemUpdate(lstGioHang, item, maxTon, txtSoLuong, mauSacMoi, dungLuongMoi, out merged, out msg);

            return Json(new
            {
                success = ok,
                merged = merged,
                newMau = item.MauSacChon,
                newRom = item.DungLuongChon,
                message = msg,
                cart = BuildCartPayload()
            });
        }

        [HttpPost]
        public JsonResult XoaGioHangAjax(int maSP, string mauSac = "", string dungLuong = "")
        {
            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(n =>
                n.MaSP == maSP &&
                (string.IsNullOrEmpty(mauSac) || n.MauSacChon == mauSac) &&
                (string.IsNullOrEmpty(dungLuong) || n.DungLuongChon == dungLuong));

            string msg = "Sản phẩm không có trong giỏ hàng.";
            bool removed = false;
            if (item != null)
            {
                lstGioHang.Remove(item);
                removed = true;
                msg = "Đã xóa \"" + item.TenSP + "\" khỏi giỏ hàng.";
            }

            return Json(new { success = removed, message = msg, cart = BuildCartPayload() });
        }

        [HttpPost]
        public JsonResult XoaTatCaGioHangAjax()
        {
            LayGioHang().Clear();
            Session["MaKM"] = null;
            Session["MaCodeKM"] = null;
            return Json(new { success = true, message = "Đã làm trống toàn bộ giỏ hàng.", cart = BuildCartPayload() });
        }

        [HttpPost]
        public JsonResult ApDungKhuyenMaiAjax(string maCode)
        {
            if (string.IsNullOrWhiteSpace(maCode))
            {
                return Json(new { success = false, message = "Vui lòng nhập mã giảm giá!", cart = BuildCartPayload() });
            }

            string code = maCode.Trim().ToUpper();
            DateTime now = DateTime.Now;
            var km = db.KhuyenMais.FirstOrDefault(k => k.MaCode.ToUpper() == code && k.TrangThai);

            if (km == null)
                return Json(new { success = false, message = "Mã khuyến mãi \"" + code + "\" không tồn tại hoặc đã bị vô hiệu hóa!", cart = BuildCartPayload() });

            if (now < km.NgayBatDau || now > km.NgayKetThuc)
                return Json(new { success = false, message = "Mã khuyến mãi \"" + code + "\" đã hết hạn hoặc chưa đến thời gian áp dụng!", cart = BuildCartPayload() });

            if (km.DaSuDung >= km.SoLuongMa)
                return Json(new { success = false, message = "Mã khuyến mãi \"" + code + "\" đã hết lượt sử dụng!", cart = BuildCartPayload() });

            decimal tongTien = TongTienHang(LayGioHang());
            if (tongTien <= 0m)
            {
                return Json(new { success = false, message = "Vui lòng tích chọn ít nhất 1 sản phẩm trước khi áp dụng mã giảm giá!", cart = BuildCartPayload() });
            }
            if (tongTien < km.DonHangToiThieu)
                return Json(new { success = false, message = string.Format("Đơn hàng tối thiểu phải đạt {0:N0} ₫ mới áp dụng được mã {1}!", km.DonHangToiThieu, code), cart = BuildCartPayload() });

            Session["MaKM"] = km.MaKM;
            Session["MaCodeKM"] = km.MaCode;
            return Json(new { success = true, message = "Áp dụng mã \"" + km.MaCode + "\" (" + km.TenKM + ") thành công!", cart = BuildCartPayload() });
        }

        [HttpPost]
        public JsonResult GoBoKhuyenMaiAjax()
        {
            Session["MaKM"] = null;
            Session["MaCodeKM"] = null;
            return Json(new { success = true, message = "Đã gỡ bỏ mã giảm giá.", cart = BuildCartPayload() });
        }

        // Trang xác nhận đặt hàng (GET)
        [HttpGet]
        public ActionResult DatHang()
        {
            if (Session["KhachHang"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập tài khoản khách hàng để tiến hành đặt hàng!";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action("DatHang", "GioHang") });
            }

            var lstGioHang = LayGioHang();
            if (lstGioHang.Count == 0)
            {
                TempData["Error"] = "Giỏ hàng của bạn đang trống, vui lòng chọn sản phẩm trước khi đặt hàng!";
                return RedirectToAction("DanhSachSanPham", "CuaHang");
            }

            var dsMua = lstGioHang.Where(x => x.DuocChon).ToList();
            if (dsMua.Count == 0)
            {
                TempData["Error"] = "Vui lòng tích chọn ít nhất 1 sản phẩm trong giỏ hàng trước khi đặt hàng!";
                return RedirectToAction("XemGioHang");
            }

            decimal tongTienHang, soTienGiam, phiGiaoHang, tongThanhToan;
            TinhToanGioHang(lstGioHang, out tongTienHang, out soTienGiam, out phiGiaoHang, out tongThanhToan);

            ViewBag.TongSoLuong = dsMua.Sum(x => x.SoLuong);
            ViewBag.TongTienHang = tongTienHang;
            ViewBag.SoTienGiam = soTienGiam;
            ViewBag.PhiGiaoHang = phiGiaoHang;
            ViewBag.TongThanhToan = tongThanhToan;
            ViewBag.MaCodeKM = Session["MaCodeKM"] as string;

            var khSession = Session["KhachHang"] as KhachHang;
            var khDb = db.KhachHangs.Find(khSession.MaKH) ?? khSession;
            ViewBag.KhachHang = khDb;

            return View(dsMua);
        }

        // Xử lý lưu đơn hàng vào CSDL (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatHang(string hoTenNguoiNhan, string soDienThoaiNhan, string emailNhan, string diaChiGiaoHang, string ghiChuKhachHang, string phuongThucThanhToan, int? soNgayGiao = 2)
        {
            if (Session["KhachHang"] == null)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var lstGioHang = LayGioHang();
            if (lstGioHang.Count == 0)
            {
                return RedirectToAction("DanhSachSanPham", "CuaHang");
            }

            var dsMua = lstGioHang.Where(x => x.DuocChon).ToList();
            if (dsMua.Count == 0)
            {
                TempData["Error"] = "Vui lòng tích chọn ít nhất 1 sản phẩm trong giỏ hàng để đặt hàng!";
                return RedirectToAction("XemGioHang");
            }

            var kh = Session["KhachHang"] as KhachHang;

            string hoTenTrim = (hoTenNguoiNhan ?? "").Trim();
            string sdtClean = Regex.Replace((soDienThoaiNhan ?? "").Trim(), @"[\s\.\-]", "");
            string emailTrim = string.IsNullOrWhiteSpace(emailNhan) ? (kh.Email ?? "").Trim() : emailNhan.Trim();
            string diaChiTrim = (diaChiGiaoHang ?? "").Trim();
            string ptttAllowed = new[] { "COD", "VIETQR", "VNPAY", "MOMO", "ChuyenKhoan", "ViDienTu" }
                .Contains(phuongThucThanhToan, StringComparer.OrdinalIgnoreCase)
                ? phuongThucThanhToan
                : "COD";

            var errors = new List<string>();
            if (hoTenTrim.Length < 2)
                errors.Add("Họ tên người nhận phải có ít nhất 2 ký tự.");
            if (!Regex.IsMatch(sdtClean, @"^0[35789]\d{8}$"))
                errors.Add("Số điện thoại nhận hàng phải gồm 10 chữ số Việt Nam hợp lệ (bắt đầu bằng 03, 05, 07, 08 hoặc 09).");
            if (string.IsNullOrWhiteSpace(emailTrim) || !Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$"))
                errors.Add("Email nhận thông báo đơn hàng chưa đúng định dạng.");
            if (diaChiTrim.Length < 15)
                errors.Add("Địa chỉ giao hàng chưa đầy đủ (vui lòng chọn Tỉnh/Quận/Phường và nhập Số nhà, Tên đường).");

            if (errors.Any())
            {
                TempData["Error"] = string.Join(" ", errors);
                TempData["Checkout_HoTen"] = hoTenTrim;
                TempData["Checkout_Sdt"] = sdtClean;
                TempData["Checkout_Email"] = emailTrim;
                TempData["Checkout_DiaChi"] = diaChiTrim;
                TempData["Checkout_GhiChu"] = ghiChuKhachHang;
                TempData["Checkout_Pttt"] = ptttAllowed;
                return RedirectToAction("DatHang");
            }

            // Kiểm tra lại tồn kho thực tế trước khi lưu (chỉ các sản phẩm được tích chọn)
            foreach (var item in dsMua)
            {
                var spCheck = db.SanPhams.Find(item.MaSP);
                if (spCheck == null || !spCheck.TrangThai || spCheck.SoLuongTon < item.SoLuong)
                {
                    TempData["Error"] = "Sản phẩm \"" + item.TenSP + "\" không đủ số lượng tồn kho (Còn: " + (spCheck != null ? spCheck.SoLuongTon : 0) + "). Vui lòng kiểm tra lại giỏ hàng!";
                    return RedirectToAction("XemGioHang");
                }
            }

            decimal tongTienHang, soTienGiam, phiGiaoHang, tongThanhToan;
            TinhToanGioHang(lstGioHang, out tongTienHang, out soTienGiam, out phiGiaoHang, out tongThanhToan);

            int? maKM = Session["MaKM"] != null ? (int?)Convert.ToInt32(Session["MaKM"]) : null;
            string maCodeKM = Session["MaCodeKM"] as string;
            string pttt = ptttAllowed;

            var donHang = new DonHang
            {
                MaDonHangCode = "DH" + DateTime.Now.ToString("yyMMddHHmmssfff"),
                MaKH = kh.MaKH,
                MaKM = maKM,
                NgayDat = DateTime.Now,
                NgayGiaoDuKien = DateTime.Now.AddDays(soNgayGiao ?? 2),
                HoTenNguoiNhan = hoTenTrim,
                SoDienThoaiNhan = sdtClean,
                EmailNhan = emailTrim,
                DiaChiGiaoHang = diaChiTrim,
                GhiChuKhachHang = ghiChuKhachHang,
                PhuongThucThanhToan = pttt,
                TrangThaiThanhToan = pttt == "COD" ? "Chưa thanh toán" : "Chờ đối soát chuyển khoản",
                TrangThaiDonHang = "Chờ xác nhận",
                TongTienHang = tongTienHang,
                SoTienGiam = soTienGiam,
                PhiGiaoHang = phiGiaoHang,
                TongThanhToan = tongThanhToan
            };

            // Lưu đơn hàng, chi tiết, trừ tồn kho, cập nhật voucher & điểm tích lũy trong 1 transaction nguyên tử
            using (var tx = db.Database.BeginTransaction())
            {
                db.DonHangs.Add(donHang);
                db.SaveChanges();

                // Lưu ChiTietDonHang (Gộp các dòng trùng MaSP + MauSacChon + DungLuongChon nếu có) & trừ tồn kho + tăng số lượng đã bán
                var danhSachGop = dsMua
                    .GroupBy(x => new
                    {
                        x.MaSP,
                        Mau = string.IsNullOrWhiteSpace(x.MauSacChon) ? "Mặc định" : x.MauSacChon.Trim(),
                        Rom = string.IsNullOrWhiteSpace(x.DungLuongChon) ? "Tiêu chuẩn" : x.DungLuongChon.Trim()
                    })
                    .Select(g => new
                    {
                        g.Key.MaSP,
                        MauSacChon = g.Key.Mau,
                        DungLuongChon = g.Key.Rom,
                        SoLuong = g.Sum(i => i.SoLuong),
                        DonGia = g.First().DonGia,
                        ThanhTien = g.Sum(i => i.ThanhTien)
                    })
                    .ToList();

                foreach (var item in danhSachGop)
                {
                    var ctdh = new ChiTietDonHang
                    {
                        MaDH = donHang.MaDH,
                        MaSP = item.MaSP,
                        MauSacChon = item.MauSacChon,
                        DungLuongChon = item.DungLuongChon,
                        SoLuong = item.SoLuong,
                        DonGia = item.DonGia,
                        ThanhTien = item.ThanhTien
                    };
                    db.ChiTietDonHangs.Add(ctdh);

                    var sp = db.SanPhams.Find(item.MaSP);
                    if (sp != null)
                    {
                        sp.SoLuongTon = Math.Max(0, sp.SoLuongTon - item.SoLuong);
                        sp.SoLuongDaBan += item.SoLuong;
                    }
                }

                // Cập nhật số lượt dùng mã khuyến mãi
                if (maKM.HasValue)
                {
                    var km = db.KhuyenMais.Find(maKM.Value);
                    if (km != null)
                    {
                        km.DaSuDung += 1;
                    }
                }

                // Cộng điểm tích lũy cho khách hàng (1 điểm cho mỗi 100.000đ)
                var khDb = db.KhachHangs.Find(kh.MaKH);
                if (khDb != null)
                {
                    khDb.DiemTichLuy += (int)(tongThanhToan / 100000m);
                    Session["KhachHang"] = khDb;
                }

                db.SaveChanges();
                tx.Commit();
            }

            // Chỉ xóa các sản phẩm đã đặt mua khỏi giỏ; giữ lại các sản phẩm chưa được tích chọn
            lstGioHang.RemoveAll(x => x.DuocChon);
            Session["GioHang"] = lstGioHang.Any() ? lstGioHang : null;
            Session["MaKM"] = null;
            Session["MaCodeKM"] = null;

            // Gửi hóa đơn điện tử về email khách hàng (không làm lỗi đơn hàng nếu SMTP gặp sự cố)
            bool invoiceSent = false;
            string invoiceErr = null;
            try
            {
                var savedDetails = db.ChiTietDonHangs
                    .Include(ct => ct.SanPham)
                    .Where(ct => ct.MaDH == donHang.MaDH)
                    .ToList();
                invoiceSent = SmtpConfigHelper.SendOrderInvoiceEmail(Server, donHang, savedDetails, maCodeKM, out invoiceErr);
            }
            catch (Exception ex)
            {
                invoiceSent = false;
                invoiceErr = ex.Message;
            }
            TempData["InvoiceEmailSent"] = invoiceSent;
            TempData["InvoiceEmailTo"] = donHang.EmailNhan;
            TempData["InvoiceEmailError"] = invoiceErr;

            return RedirectToAction("DatHangThanhCong", new { id = donHang.MaDH });
        }

        // Gửi lại hóa đơn điện tử qua email cho khách hàng
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GuiLaiHoaDonEmail(int maDH, string returnAction = "ChiTietDonHangKhach")
        {
            if (Session["KhachHang"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để gửi hóa đơn qua email!";
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var kh = Session["KhachHang"] as KhachHang;
            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .Include(d => d.KhuyenMai)
                .FirstOrDefault(d => d.MaDH == maDH && d.MaKH == kh.MaKH);

            if (dh == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction("LichSuDonHang");
            }

            if (string.IsNullOrWhiteSpace(dh.EmailNhan))
            {
                dh.EmailNhan = kh.Email;
            }

            string codeKm = dh.KhuyenMai != null ? dh.KhuyenMai.MaCode : null;
            string err;
            bool ok = SmtpConfigHelper.SendOrderInvoiceEmail(Server, dh, dh.ChiTietDonHangs, codeKm, out err);

            string target = string.Equals(returnAction, "DatHangThanhCong", StringComparison.OrdinalIgnoreCase)
                ? "DatHangThanhCong"
                : "ChiTietDonHangKhach";

            if (ok)
            {
                TempData["Success"] = "Đã gửi hóa đơn điện tử #" + dh.MaDonHangCode + " tới email " + dh.EmailNhan + " thành công!";
                TempData["InvoiceEmailSent"] = true;
                TempData["InvoiceEmailTo"] = dh.EmailNhan;
            }
            else
            {
                TempData["Error"] = "Chưa gửi được hóa đơn qua email: " + err;
                TempData["InvoiceEmailSent"] = false;
                TempData["InvoiceEmailTo"] = dh.EmailNhan;
                TempData["InvoiceEmailError"] = err;
            }

            return RedirectToAction(target, new { id = maDH });
        }

        // Trang thông báo đặt hàng thành công
        public ActionResult DatHangThanhCong(int id)
        {
            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .Include(d => d.KhuyenMai)
                .FirstOrDefault(d => d.MaDH == id);

            if (dh == null)
            {
                return RedirectToAction("TrangChu", "CuaHang");
            }
            return View(dh);
        }

        // Lịch sử đơn hàng của khách
        public ActionResult LichSuDonHang()
        {
            if (Session["KhachHang"] == null)
            {
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = Url.Action("LichSuDonHang", "GioHang") });
            }

            var kh = Session["KhachHang"] as KhachHang;
            var dsDonHang = db.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .Where(d => d.MaKH == kh.MaKH)
                .OrderByDescending(d => d.NgayDat)
                .ToList();

            return View(dsDonHang);
        }

        // Xem chi tiết đơn hàng của khách
        public ActionResult ChiTietDonHangKhach(int id)
        {
            if (Session["KhachHang"] == null)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var kh = Session["KhachHang"] as KhachHang;
            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs.Select(ct => ct.SanPham))
                .Include(d => d.KhuyenMai)
                .FirstOrDefault(d => d.MaDH == id && d.MaKH == kh.MaKH);

            if (dh == null)
            {
                return RedirectToAction("LichSuDonHang");
            }
            return View(dh);
        }

        // Khách hủy đơn hàng khi đang "Chờ xác nhận" (hoàn trả tồn kho)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDonHangKhach(int maDH, string lyDoHuy)
        {
            if (Session["KhachHang"] == null)
            {
                return RedirectToAction("DangNhap", "TaiKhoan");
            }

            var kh = Session["KhachHang"] as KhachHang;
            var dh = db.DonHangs
                .Include(d => d.ChiTietDonHangs)
                .FirstOrDefault(d => d.MaDH == maDH && d.MaKH == kh.MaKH);

            if (dh == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng!";
                return RedirectToAction("LichSuDonHang");
            }

            if (dh.TrangThaiDonHang != "Chờ xác nhận")
            {
                TempData["Error"] = "Chỉ có thể hủy đơn hàng khi đang ở trạng thái 'Chờ xác nhận'!";
                return RedirectToAction("ChiTietDonHangKhach", new { id = maDH });
            }

            dh.TrangThaiDonHang = "Đã hủy";
            dh.LyDoHuy = string.IsNullOrWhiteSpace(lyDoHuy) ? "Khách hàng yêu cầu hủy đơn" : lyDoHuy.Trim();

            // Hoàn lại số lượng tồn kho
            foreach (var ct in dh.ChiTietDonHangs)
            {
                var sp = db.SanPhams.Find(ct.MaSP);
                if (sp != null)
                {
                    sp.SoLuongTon += ct.SoLuong;
                    sp.SoLuongDaBan = Math.Max(0, sp.SoLuongDaBan - ct.SoLuong);
                }
            }

            db.SaveChanges();
            TempData["Success"] = "Đã hủy đơn hàng #" + dh.MaDonHangCode + " thành công và hoàn lại tồn kho.";
            return RedirectToAction("ChiTietDonHangKhach", new { id = maDH });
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

