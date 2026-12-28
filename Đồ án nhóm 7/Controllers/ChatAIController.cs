using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using Đồ_án_nhóm_7.Models;

namespace Đồ_án_nhóm_7.Controllers
{
    public class ChatAIController : Controller
    {
        private readonly QL_CuaHangDienThoaiEntities db = new QL_CuaHangDienThoaiEntities();

        [HttpPost]
        public ActionResult TuVanAI(string cauHoi)
        {
            if (string.IsNullOrWhiteSpace(cauHoi))
            {
                return Json(new
                {
                    success = false,
                    reply = "Bạn hãy nhập câu hỏi nhé! Ví dụ: 'Tầm 20 triệu nên mua điện thoại nào chụp ảnh đẹp?' hoặc 'Cho mình xin mã giảm giá'."
                });
            }

            string q = cauHoi.Trim();
            string qLower = q.ToLower();

            var dsSanPham = db.SanPhams
                .Include(s => s.ThuongHieu)
                .Include(s => s.LoaiSanPham)
                .Where(s => s.TrangThai)
                .OrderByDescending(s => s.SoLuongDaBan)
                .ToList();

            DateTime now = DateTime.Now;
            var dsKhuyenMai = db.KhuyenMais
                .Where(k => k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now && k.DaSuDung < k.SoLuongMa)
                .ToList();

            List<SanPham> goiY = new List<SanPham>();
            string cauTraLoi = "";

            // 1. Thử gọi Gemini API nếu người dùng có cấu hình GeminiApiKey trong Web.config
            string apiKey = ConfigurationManager.AppSettings["GeminiApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                cauTraLoi = GoiGeminiAPI(apiKey, q, dsSanPham, dsKhuyenMai, out goiY);
            }

            // 2. Hệ chuyên gia AI C# thông minh truy vấn trực tiếp từ Database QL_CuaHangDienThoai (luôn hoạt động 100% cả khi offline)
            if (string.IsNullOrWhiteSpace(cauTraLoi))
            {
                cauTraLoi = XuLyTuVanThongMinh(q, qLower, dsSanPham, dsKhuyenMai, out goiY);
            }

            // 3. Lưu lịch sử tư vấn vào bảng LichSuChatAI
            try
            {
                var kh = Session["KhachHang"] as KhachHang;
                var log = new LichSuChatAI
                {
                    MaKH = kh != null ? (int?)kh.MaKH : null,
                    SessionId = Session.SessionID ?? "GUEST",
                    CauHoiKhach = q,
                    CauTraLoiAI = cauTraLoi,
                    SanPhamGoiY = goiY.Any() ? string.Join(", ", goiY.Select(x => x.TenSP)) : null,
                    ThoiGian = DateTime.Now
                };
                db.LichSuChatAIs.Add(log);
                db.SaveChanges();
            }
            catch
            {
                // Không làm gián đoạn phản hồi nếu lỗi ghi log
            }

            var suggestedJson = goiY.Take(3).Select(s => new
            {
                maSP = s.MaSP,
                tenSP = s.TenSP,
                giaBan = s.GiaBan.ToString("N0") + " ₫",
                hinhAnh = Url.Content("~/Images/product/" + s.HinhAnh),
                ramRom = (s.RAM ?? "") + " / " + (s.BoNhoTrong ?? ""),
                url = Url.Action("ChiTietSanPham", "CuaHang", new { id = s.MaSP })
            }).ToList();

            return Json(new
            {
                success = true,
                reply = cauTraLoi,
                suggestedProducts = suggestedJson
            });
        }

        private string XuLyTuVanThongMinh(string q, string qLower, List<SanPham> dsSanPham, List<KhuyenMai> dsKhuyenMai, out List<SanPham> goiY)
        {
            goiY = new List<SanPham>();
            var sb = new StringBuilder();

            // Hỏi về mã giảm giá / khuyến mãi
            if (qLower.Contains("khuyến mãi") || qLower.Contains("mã giảm") || qLower.Contains("voucher") || qLower.Contains("coupon") || qLower.Contains("code"))
            {
                sb.AppendLine("🎁 **Các mã khuyến mãi đang áp dụng tại PhoneStore Pro:**");
                foreach (var km in dsKhuyenMai)
                {
                    string mucGiam = km.LoaiGiamGia == "PhanTram"
                        ? string.Format("Giảm {0:0.#}% (tối đa {1:N0} ₫)", km.GiaTriGiam, km.GiamToiDa ?? 0)
                        : string.Format("Giảm trực tiếp {0:N0} ₫", km.GiaTriGiam);
                    sb.AppendLine(string.Format("• **`{0}`**: {1} — Đơn tối thiểu {2:N0} ₫.", km.MaCode, mucGiam, km.DonHangToiThieu));
                }
                sb.AppendLine("👉 Bạn chỉ cần thêm sản phẩm vào giỏ hàng rồi nhập mã ở ô **Mã khuyến mãi** nhé!");
                goiY = dsSanPham.Where(s => s.SanPhamHot).Take(3).ToList();
                return sb.ToString();
            }

            // Hỏi về trả góp / bảo hành / giao hàng
            if (qLower.Contains("trả góp") || qLower.Contains("bảo hành") || qLower.Contains("vận chuyển") || qLower.Contains("giao hàng"))
            {
                sb.AppendLine("🛡️ **Chính sách mua hàng & Hậu mãi tại PhoneStore Pro:**");
                sb.AppendLine("• **Trả góp 0% lãi suất**: Hỗ trợ qua thẻ tín dụng hoặc CCCD gắn chip duyệt nhanh trong 15 phút.");
                sb.AppendLine("• **Bảo hành chính hãng**: Từ 12 đến 24 tháng, 1 đổi 1 trong 30 ngày đầu nếu có lỗi nhà sản xuất.");
                sb.AppendLine("• **Giao hàng**: Miễn phí vận chuyển toàn quốc cho mọi đơn hàng từ **5.000.000 ₫** trở lên.");
                goiY = dsSanPham.Where(s => s.TraGop0PhanTram).Take(3).ToList();
                return sb.ToString();
            }

            // So sánh sản phẩm hoặc tìm theo tên cụ thể
            var matchedByName = dsSanPham.Where(s =>
                qLower.Contains(s.TenSP.ToLower()) ||
                (s.ThuongHieu != null && qLower.Contains(s.ThuongHieu.TenTH.ToLower())) ||
                (qLower.Contains("iphone 16 pro max") && s.TenSP.ToLower().Contains("iphone 16 pro max")) ||
                (qLower.Contains("s24 ultra") && s.TenSP.ToLower().Contains("s24 ultra")) ||
                (qLower.Contains("z flip") && s.TenSP.ToLower().Contains("z flip")) ||
                (qLower.Contains("pixel") && s.TenSP.ToLower().Contains("pixel"))
            ).ToList();

            // Lọc theo tầm giá (ví dụ: "dưới 10 triệu", "tầm 20 triệu", "15 triệu")
            decimal? giaMucTieu = null;
            if (qLower.Contains("dưới 5") || qLower.Contains("3 triệu") || qLower.Contains("4 triệu") || qLower.Contains("giá rẻ") || qLower.Contains("sinh viên"))
            {
                giaMucTieu = 6000000m;
            }
            else if (qLower.Contains("10 triệu") || qLower.Contains("dưới 10") || qLower.Contains("tầm trung"))
            {
                giaMucTieu = 11000000m;
            }
            else if (qLower.Contains("15 triệu") || qLower.Contains("dưới 15"))
            {
                giaMucTieu = 16000000m;
            }
            else if (qLower.Contains("20 triệu") || qLower.Contains("dưới 20"))
            {
                giaMucTieu = 22000000m;
            }

            IEnumerable<SanPham> query = matchedByName.Any() ? matchedByName : dsSanPham;

            if (giaMucTieu.HasValue)
            {
                var locGia = query.Where(s => s.GiaBan <= giaMucTieu.Value).OrderByDescending(s => s.GiaBan).ToList();
                if (locGia.Any()) query = locGia;
            }

            // Lọc theo nhu cầu: Chơi game / cấu hình / AnTuTu
            if (qLower.Contains("game") || qLower.Contains("gaming") || qLower.Contains("cấu hình") || qLower.Contains("mạnh") || qLower.Contains("antutu"))
            {
                goiY = query.OrderByDescending(s => s.DiemAnTuTu).Take(3).ToList();
                sb.AppendLine("🎮 **Gợi ý điện thoại hiệu năng đỉnh cao chiến mượt mọi tựa game (PUBG, Genshin Impact, Liên Quân):**");
            }
            // Lọc theo nhu cầu: Chụp ảnh / Camera / Quay phim
            else if (qLower.Contains("chụp ảnh") || qLower.Contains("camera") || qLower.Contains("quay phim") || qLower.Contains("selfie"))
            {
                goiY = query.Where(s => (s.CameraSau != null && (s.CameraSau.Contains("200MP") || s.CameraSau.Contains("50MP") || s.CameraSau.Contains("48MP"))))
                            .OrderByDescending(s => s.GiaBan)
                            .Take(3).ToList();
                if (!goiY.Any()) goiY = query.Take(3).ToList();
                sb.AppendLine("📸 **Top smartphone có hệ thống Camera nhiếp ảnh chuyên nghiệp sắc nét nhất hiện nay:**");
            }
            // Lọc theo nhu cầu: Pin trâu / Sạc nhanh
            else if (qLower.Contains("pin") || qLower.Contains("sạc nhanh") || qLower.Contains("trâu"))
            {
                goiY = query.Where(s => s.Pin != null && (s.Pin.Contains("5000") || s.Pin.Contains("4685") || s.Pin.Contains("4614")))
                            .OrderByDescending(s => s.SoLuongDaBan)
                            .Take(3).ToList();
                if (!goiY.Any()) goiY = query.Take(3).ToList();
                sb.AppendLine("🔋 **Các mẫu điện thoại Pin bền bỉ & Sạc siêu tốc phù hợp dùng cả ngày dài:**");
            }
            // Lọc theo nhu cầu: Màn hình gập
            else if (qLower.Contains("gập") || qLower.Contains("flip") || qLower.Contains("fold"))
            {
                goiY = dsSanPham.Where(s => s.TenSP.ToLower().Contains("flip") || s.MaLoai == 8).Take(3).ToList();
                sb.AppendLine("✨ **Gợi ý dòng Smartphone màn hình gập thời thượng & độc đáo:**");
            }
            else
            {
                goiY = query.Take(3).ToList();
                sb.AppendLine("🤖 **Trợ lý AI PhoneStore Pro xin gợi ý các mẫu điện thoại phù hợp nhất với nhu cầu của bạn:**");
            }

            foreach (var sp in goiY)
            {
                sb.AppendLine(string.Format("• **{0}** — Giá ưu đãi: **{1:N0} ₫** (Chip: {2}, RAM/ROM: {3}/{4}, Camera: {5}, Pin: {6}).",
                    sp.TenSP, sp.GiaBan, sp.Chipset ?? "Cao cấp", sp.RAM ?? "8GB", sp.BoNhoTrong ?? "128GB", sp.CameraSau ?? "Sắc nét", sp.Pin ?? "Bền bỉ"));
            }

            sb.AppendLine("💡 *Bạn có thể bấm trực tiếp vào thẻ sản phẩm bên dưới để xem mô hình 3D xoay 360° và đặt mua kèm mã giảm giá `WELCOME200K` nhé!*");
            return sb.ToString();
        }

        private string GoiGeminiAPI(string apiKey, string cauHoi, List<SanPham> dsSanPham, List<KhuyenMai> dsKhuyenMai, out List<SanPham> goiY)
        {
            goiY = new List<SanPham>();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            var catalogSummary = string.Join("\n", dsSanPham.Take(25).Select(s =>
                string.Format("- {0} | {1:N0}đ | Chip:{2} | {3}/{4} | Pin:{5}",
                    s.TenSP, s.GiaBan, s.Chipset, s.RAM, s.BoNhoTrong, s.Pin)));

            var promoSummary = dsKhuyenMai != null && dsKhuyenMai.Any()
                ? string.Join("\n", dsKhuyenMai.Select(k =>
                    string.Format("- Mã `{0}`: {1} (Đơn tối thiểu {2:N0}đ)",
                        k.MaCode,
                        k.LoaiGiamGia == "PhanTram" ? string.Format("Giảm {0:0.#}% tối đa {1:N0}đ", k.GiaTriGiam, k.GiamToiDa ?? 0) : string.Format("Giảm {0:N0}đ", k.GiaTriGiam),
                        k.DonHangToiThieu)))
                : "- Hiện chưa có mã khuyến mãi.";

            string prompt = "Bạn là trợ lý tư vấn bán điện thoại của cửa hàng PhoneStore Pro. "
                + "Chỉ tư vấn dựa trên danh sách sản phẩm và mã khuyến mãi thực tế bên dưới:\n"
                + "=== SẢN PHẨM ===\n" + catalogSummary + "\n"
                + "=== KHUYẾN MÃI ĐANG ÁP DỤNG ===\n" + promoSummary + "\n"
                + "Hãy trả lời ngắn gọn, súc tích, thân thiện bằng tiếng Việt (có thể dùng **in đậm** tên máy và `mã code`) cho câu hỏi của khách: " + cauHoi;

            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                },
                generationConfig = new
                {
                    thinkingConfig = new
                    {
                        thinkingLevel = "LOW"
                    }
                }
            };

            var serializer = new JavaScriptSerializer();
            byte[] bodyBytes = Encoding.UTF8.GetBytes(serializer.Serialize(payload));
            string[] modelsToTry = new[] { "gemini-3.8-flash", "gemini-3-flash-preview" };

            foreach (string modelName in modelsToTry)
            {
                try
                {
                    string url = "https://generativelanguage.googleapis.com/v1beta/models/" + modelName + ":generateContent?key=" + apiKey;
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "POST";
                    req.ContentType = "application/json; charset=utf-8";
                    req.Timeout = 20000;

                    using (var stream = req.GetRequestStream())
                    {
                        stream.Write(bodyBytes, 0, bodyBytes.Length);
                    }

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string jsonResp = reader.ReadToEnd();
                        var dict = serializer.Deserialize<Dictionary<string, object>>(jsonResp);
                        if (dict != null && dict.ContainsKey("candidates"))
                        {
                            var candidates = dict["candidates"] as System.Collections.ArrayList;
                            if (candidates != null && candidates.Count > 0)
                            {
                                var c0 = candidates[0] as Dictionary<string, object>;
                                var content = c0 != null && c0.ContainsKey("content") ? c0["content"] as Dictionary<string, object> : null;
                                var parts = content != null && content.ContainsKey("parts") ? content["parts"] as System.Collections.ArrayList : null;
                                Dictionary<string, object> p0 = null;
                                if (parts != null)
                                {
                                    foreach (var item in parts)
                                    {
                                        var partDict = item as Dictionary<string, object>;
                                        if (partDict != null && partDict.ContainsKey("text") && !(partDict.ContainsKey("thought") && Convert.ToBoolean(partDict["thought"])))
                                        {
                                            p0 = partDict;
                                            break;
                                        }
                                    }
                                }
                                string text = p0 != null && p0.ContainsKey("text") ? p0["text"]?.ToString() : null;
                                if (!string.IsNullOrWhiteSpace(text))
                                {
                                    string textLower = text.ToLower();
                                    goiY = dsSanPham.Where(s => textLower.Contains(s.TenSP.ToLower())).Take(3).ToList();
                                    if (!goiY.Any()) goiY = dsSanPham.Where(s => s.SanPhamHot).Take(2).ToList();
                                    return text;
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // Thử model dự phòng tiếp theo hoặc fallback xuống hệ chuyên gia local
                }
            }
            return "";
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
