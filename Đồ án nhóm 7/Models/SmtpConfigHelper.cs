using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using Newtonsoft.Json;

namespace Đồ_án_nhóm_7.Models
{
    public class SmtpSettingsModel
    {
        public string SmtpHost { get; set; }
        public int SmtpPort { get; set; }
        public string SmtpEmail { get; set; }
        public string SmtpAppPassword { get; set; }
        public string SenderName { get; set; }
    }

    public static class SmtpConfigHelper
    {
        private static string GetConfigFilePath(HttpServerUtilityBase server)
        {
            return server.MapPath("~/App_Data/smtp-settings.json");
        }

        public static SmtpSettingsModel Load(HttpServerUtilityBase server)
        {
            var settings = new SmtpSettingsModel
            {
                SmtpHost = "smtp.gmail.com",
                SmtpPort = 587,
                SmtpEmail = "",
                SmtpAppPassword = "",
                SenderName = "PhoneStore Pro"
            };

            string path = server != null ? GetConfigFilePath(server) : null;
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    var fromFile = JsonConvert.DeserializeObject<SmtpSettingsModel>(json);
                    if (fromFile != null)
                    {
                        if (!string.IsNullOrWhiteSpace(fromFile.SmtpHost)) settings.SmtpHost = fromFile.SmtpHost.Trim();
                        if (fromFile.SmtpPort > 0) settings.SmtpPort = fromFile.SmtpPort;
                        if (!string.IsNullOrWhiteSpace(fromFile.SmtpEmail)) settings.SmtpEmail = fromFile.SmtpEmail.Trim();
                        if (!string.IsNullOrWhiteSpace(fromFile.SmtpAppPassword)) settings.SmtpAppPassword = fromFile.SmtpAppPassword.Replace(" ", "").Trim();
                        if (!string.IsNullOrWhiteSpace(fromFile.SenderName)) settings.SenderName = fromFile.SenderName.Trim();
                    }
                }
                catch
                {
                    // Fallback về Web.config nếu file JSON bị lỗi định dạng
                }
            }

            if (string.IsNullOrWhiteSpace(settings.SmtpHost))
                settings.SmtpHost = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";

            if (settings.SmtpPort <= 0)
            {
                int p = 587;
                int.TryParse(ConfigurationManager.AppSettings["SmtpPort"], out p);
                settings.SmtpPort = p > 0 ? p : 587;
            }

            if (string.IsNullOrWhiteSpace(settings.SmtpEmail))
                settings.SmtpEmail = (ConfigurationManager.AppSettings["SmtpEmail"] ?? "").Trim();

            if (string.IsNullOrWhiteSpace(settings.SmtpAppPassword))
                settings.SmtpAppPassword = (ConfigurationManager.AppSettings["SmtpAppPassword"] ?? "").Replace(" ", "").Trim();

            if (string.IsNullOrWhiteSpace(settings.SenderName))
                settings.SenderName = "PhoneStore Pro";

            return settings;
        }

        public static void Save(HttpServerUtilityBase server, SmtpSettingsModel input)
        {
            var current = Load(server);
            var toSave = new SmtpSettingsModel
            {
                SmtpHost = string.IsNullOrWhiteSpace(input.SmtpHost) ? "smtp.gmail.com" : input.SmtpHost.Trim(),
                SmtpPort = input.SmtpPort > 0 ? input.SmtpPort : 587,
                SmtpEmail = (input.SmtpEmail ?? "").Trim(),
                SmtpAppPassword = !string.IsNullOrWhiteSpace(input.SmtpAppPassword)
                    ? input.SmtpAppPassword.Replace(" ", "").Trim()
                    : current.SmtpAppPassword,
                SenderName = string.IsNullOrWhiteSpace(input.SenderName) ? "PhoneStore Pro" : input.SenderName.Trim()
            };

            string path = GetConfigFilePath(server);
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            string json = JsonConvert.SerializeObject(toSave, Formatting.Indented);
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public static string TaoMaOtp6So()
        {
            byte[] bytes = new byte[4];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            uint num = BitConverter.ToUInt32(bytes, 0) % 1000000;
            return num.ToString("D6");
        }

        private static bool SendHtmlEmail(HttpServerUtilityBase server, string toEmail, string subject, string bodyHtml, out string errorMessage)
        {
            errorMessage = null;
            var cfg = Load(server);

            if (string.IsNullOrWhiteSpace(cfg.SmtpEmail) || string.IsNullOrWhiteSpace(cfg.SmtpAppPassword))
            {
                errorMessage = "Hệ thống chưa cấu hình tài khoản Gmail và Mật khẩu ứng dụng (App Password). Vui lòng vào trang Admin → Cấu hình Gmail SMTP để thiết lập.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(toEmail))
            {
                errorMessage = "Địa chỉ email người nhận không hợp lệ.";
                return false;
            }

            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                using (var msg = new MailMessage())
                {
                    msg.From = new MailAddress(cfg.SmtpEmail, cfg.SenderName, Encoding.UTF8);
                    msg.To.Add(toEmail.Trim());
                    msg.Subject = subject;
                    msg.SubjectEncoding = Encoding.UTF8;
                    msg.Body = bodyHtml;
                    msg.BodyEncoding = Encoding.UTF8;
                    msg.IsBodyHtml = true;

                    using (var client = new SmtpClient(cfg.SmtpHost, cfg.SmtpPort))
                    {
                        client.DeliveryMethod = SmtpDeliveryMethod.Network;
                        client.EnableSsl = true;
                        client.UseDefaultCredentials = false;
                        client.Credentials = new NetworkCredential(cfg.SmtpEmail, cfg.SmtpAppPassword);
                        client.Timeout = 15000;
                        client.Send(msg);
                    }
                }
                return true;
            }
            catch (SmtpException ex)
            {
                string msg = ex.Message ?? "";
                string innerMsg = ex.InnerException != null ? (ex.InnerException.Message ?? "") : "";
                if (msg.IndexOf("5.7.8", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("Username and Password not accepted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("Authentication", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    innerMsg.IndexOf("net_io_connectionclosed", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = "Gmail từ chối hoặc đóng kết nối SMTP (thường do Mật khẩu ứng dụng 16 ký tự đã hết hạn/sai). Hãy vào Admin → Cấu hình Gmail SMTP và cập nhật App Password mới.";
                }
                else
                {
                    errorMessage = msg;
                }
                return false;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        public static bool SendOtpEmail(HttpServerUtilityBase server, string toEmail, string hoTen, string otpCode, out string errorMessage, string mucDich = "DangKy")
        {
            var cfg = Load(server);
            string tenHienThi = string.IsNullOrWhiteSpace(hoTen)
                ? "Quý khách"
                : HttpUtility.HtmlEncode(hoTen.Trim());

            bool isForgot = string.Equals(mucDich, "QuenMatKhau", StringComparison.OrdinalIgnoreCase);
            string tieuDeEmail = isForgot
                ? HttpUtility.HtmlEncode(cfg.SenderName) + " - Khôi Phục Mật Khẩu"
                : HttpUtility.HtmlEncode(cfg.SenderName) + " - Xác Thực Đăng Ký";
            string moTaEmail = isForgot
                ? "Bạn vừa yêu cầu đặt lại mật khẩu tài khoản. Mã xác thực OTP 6 chữ số của bạn là:"
                : "Mã xác thực OTP 6 chữ số để hoàn tất đăng ký tài khoản của bạn là:";
            string chanEmail = isForgot
                ? "Mã có hiệu lực trong <strong>5 phút</strong>. Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này."
                : "Mã có hiệu lực trong <strong>5 phút</strong>. Vui lòng không chia sẻ mã này cho bất kỳ ai.";
            string subjectEmail = isForgot
                ? "[" + cfg.SenderName + "] Mã OTP đặt lại mật khẩu: " + otpCode
                : "[" + cfg.SenderName + "] Mã xác thực OTP đăng ký: " + otpCode;

            string bodyHtml = "<div style='font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:0 auto;padding:24px;border:1px solid #e2e8f0;border-radius:16px;background:#f8fafc;'>"
                + "<h2 style='color:#2563eb;margin-top:0;'>" + tieuDeEmail + "</h2>"
                + "<p>Xin chào <strong>" + tenHienThi + "</strong>,</p>"
                + "<p>" + moTaEmail + "</p>"
                + "<div style='font-size:32px;font-weight:800;letter-spacing:8px;color:#0f172a;background:#ffffff;border:2px dashed #2563eb;border-radius:12px;padding:14px;text-align:center;margin:16px 0;'>" + HttpUtility.HtmlEncode(otpCode) + "</div>"
                + "<p style='color:#475569;font-size:14px;'>" + chanEmail + "</p>"
                + "</div>";

            return SendHtmlEmail(server, toEmail, subjectEmail, bodyHtml, out errorMessage);
        }

        public static bool SendOrderInvoiceEmail(
            HttpServerUtilityBase server,
            DonHang donHang,
            IEnumerable<ChiTietDonHang> chiTiets,
            string maCodeKM,
            out string errorMessage)
        {
            errorMessage = null;
            if (donHang == null)
            {
                errorMessage = "Không tìm thấy thông tin đơn hàng để gửi hóa đơn.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(donHang.EmailNhan))
            {
                errorMessage = "Đơn hàng chưa có địa chỉ email người nhận.";
                return false;
            }

            var cfg = Load(server);
            var items = chiTiets != null ? chiTiets.ToList() : new List<ChiTietDonHang>();
            string senderNameEsc = HttpUtility.HtmlEncode(cfg.SenderName);
            string orderCodeEsc = HttpUtility.HtmlEncode(donHang.MaDonHangCode ?? ("DH" + donHang.MaDH));
            string recipientEsc = HttpUtility.HtmlEncode(donHang.HoTenNguoiNhan ?? "Quý khách");
            string phoneEsc = HttpUtility.HtmlEncode(donHang.SoDienThoaiNhan ?? "");
            string emailEsc = HttpUtility.HtmlEncode(donHang.EmailNhan ?? "");
            string addressEsc = HttpUtility.HtmlEncode(donHang.DiaChiGiaoHang ?? "");
            string payMethodEsc = HttpUtility.HtmlEncode(donHang.PhuongThucThanhToan ?? "COD");
            string payStatusEsc = HttpUtility.HtmlEncode(donHang.TrangThaiThanhToan ?? "Chưa thanh toán");
            string etaText = donHang.NgayGiaoDuKien.HasValue
                ? donHang.NgayGiaoDuKien.Value.ToString("dd/MM/yyyy")
                : "Đang cập nhật";

            var rowsHtml = new StringBuilder();
            foreach (var ct in items)
            {
                string prodName = ct.SanPham != null && !string.IsNullOrWhiteSpace(ct.SanPham.TenSP)
                    ? ct.SanPham.TenSP
                    : ("Sản phẩm #" + ct.MaSP);
                string variant = string.Join(" / ", new[] { ct.MauSacChon, ct.DungLuongChon }.Where(s => !string.IsNullOrWhiteSpace(s)));
                rowsHtml.Append("<tr>");
                rowsHtml.Append("<td style='padding:10px 12px;border-bottom:1px solid #e2e8f0;color:#0f172a;font-size:13px;font-weight:600;'>" + HttpUtility.HtmlEncode(prodName) + "</td>");
                rowsHtml.Append("<td style='padding:10px 10px;border-bottom:1px solid #e2e8f0;color:#475569;font-size:12px;'>" + HttpUtility.HtmlEncode(string.IsNullOrEmpty(variant) ? "Tiêu chuẩn" : variant) + "</td>");
                rowsHtml.Append("<td style='padding:10px 8px;border-bottom:1px solid #e2e8f0;color:#0f172a;font-size:13px;text-align:center;font-weight:700;'>" + ct.SoLuong + "</td>");
                rowsHtml.Append("<td style='padding:10px 10px;border-bottom:1px solid #e2e8f0;color:#334155;font-size:13px;text-align:right;white-space:nowrap;'>" + ct.DonGia.ToString("N0") + "₫</td>");
                rowsHtml.Append("<td style='padding:10px 12px;border-bottom:1px solid #e2e8f0;color:#e11d48;font-size:13px;text-align:right;font-weight:700;white-space:nowrap;'>" + ct.ThanhTien.ToString("N0") + "₫</td>");
                rowsHtml.Append("</tr>");
            }

            if (items.Count == 0)
            {
                rowsHtml.Append("<tr><td colspan='5' style='padding:12px;text-align:center;color:#64748b;font-size:13px;'>Chi tiết sản phẩm đang được cập nhật trên hệ thống.</td></tr>");
            }

            string discountLabel = !string.IsNullOrWhiteSpace(maCodeKM)
                ? "Giảm giá (" + HttpUtility.HtmlEncode(maCodeKM.Trim().ToUpper()) + ")"
                : "Giảm giá khuyến mãi";

            string shippingText = donHang.PhiGiaoHang <= 0m
                ? "<span style='color:#059669;font-weight:700;'>Miễn phí</span>"
                : donHang.PhiGiaoHang.ToString("N0") + "₫";

            string noteRow = !string.IsNullOrWhiteSpace(donHang.GhiChuKhachHang)
                ? "<tr><td style='padding:4px 0;color:#64748b;'>Ghi chú:</td><td style='padding:4px 0;color:#0f172a;'>" + HttpUtility.HtmlEncode(donHang.GhiChuKhachHang.Trim()) + "</td></tr>"
                : "";

            string vietQrBlock = "";
            if (string.Equals(donHang.PhuongThucThanhToan, "VIETQR", StringComparison.OrdinalIgnoreCase))
            {
                long amountRounded = (long)Math.Round(donHang.TongThanhToan);
                string qrUrl = "https://img.vietqr.io/image/MB-0909686868-compact2.png?amount=" + amountRounded
                    + "&addInfo=" + Uri.EscapeDataString(donHang.MaDonHangCode ?? ("DH" + donHang.MaDH))
                    + "&accountName=PHONESTORE%20PRO";
                vietQrBlock = "<table width='100%' cellpadding='0' cellspacing='0' style='margin:20px 0 0;background:#eff6ff;border:1px solid #bfdbfe;border-radius:12px;'>"
                    + "<tr>"
                    + "<td style='padding:16px;vertical-align:top;width:150px;text-align:center;'>"
                    + "<img src='" + HttpUtility.HtmlAttributeEncode(qrUrl) + "' alt='Mã VietQR' width='136' style='display:block;margin:0 auto;border-radius:8px;background:#ffffff;padding:4px;border:1px solid #cbd5e1;' />"
                    + "</td>"
                    + "<td style='padding:16px 16px 16px 4px;vertical-align:top;font-size:13px;color:#1e3a8a;line-height:1.6;'>"
                    + "<div style='font-weight:800;font-size:14px;color:#1d4ed8;margin-bottom:6px;'>THANH TOÁN CHUYỂN KHOẢN VIETQR</div>"
                    + "<div>Ngân hàng: <strong>MB Bank (Quân Đội)</strong></div>"
                    + "<div>Số tài khoản: <strong>0909686868</strong> (PHONESTORE PRO)</div>"
                    + "<div>Số tiền: <strong style='color:#e11d48;'>" + donHang.TongThanhToan.ToString("N0") + "₫</strong></div>"
                    + "<div>Nội dung CK: <strong style='background:#ffffff;padding:2px 6px;border-radius:4px;border:1px solid #93c5fd;'>" + orderCodeEsc + "</strong></div>"
                    + "</td>"
                    + "</tr></table>";
            }

            string bodyHtml = "<!DOCTYPE html><html><head><meta charset='utf-8' /></head>"
                + "<body style='margin:0;padding:20px;background:#f1f5f9;font-family:Segoe UI,Arial,sans-serif;color:#0f172a;'>"
                + "<table width='100%' cellpadding='0' cellspacing='0' style='max-width:640px;margin:0 auto;background:#ffffff;border-radius:16px;overflow:hidden;border:1px solid #e2e8f0;'>"
                // Header
                + "<tr><td style='background:linear-gradient(135deg,#070b14 0%,#1d4ed8 100%);padding:24px 28px;color:#ffffff;'>"
                + "<div style='font-size:20px;font-weight:800;letter-spacing:-0.02em;'>" + senderNameEsc + "</div>"
                + "<div style='font-size:13px;color:#bae6fd;margin-top:4px;text-transform:uppercase;letter-spacing:0.06em;font-weight:700;'>Hóa Đơn Điện Tử &amp; Xác Nhận Đơn Hàng</div>"
                + "<div style='margin-top:12px;font-size:13px;color:#e2e8f0;'>Mã đơn hàng: <strong style='color:#ffffff;font-size:15px;'>#" + orderCodeEsc + "</strong> &nbsp;•&nbsp; Ngày đặt: " + donHang.NgayDat.ToString("dd/MM/yyyy HH:mm") + "</div>"
                + "</td></tr>"
                // Body content
                + "<tr><td style='padding:24px 28px;'>"
                + "<p style='margin:0 0 14px;font-size:14px;line-height:1.5;'>Xin chào <strong>" + recipientEsc + "</strong>,<br/>Cảm ơn bạn đã đặt hàng tại <strong>" + senderNameEsc + "</strong>. Đơn hàng của bạn đã được ghi nhận và đang chờ xác nhận xử lý.</p>"
                // Recipient box
                + "<table width='100%' cellpadding='0' cellspacing='0' style='background:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;margin-bottom:20px;font-size:13px;'>"
                + "<tr><td style='padding:14px 16px;'>"
                + "<table width='100%' cellpadding='0' cellspacing='0'>"
                + "<tr><td style='padding:4px 0;color:#64748b;width:140px;'>Người nhận:</td><td style='padding:4px 0;color:#0f172a;font-weight:600;'>" + recipientEsc + " (" + phoneEsc + ")</td></tr>"
                + "<tr><td style='padding:4px 0;color:#64748b;'>Email nhận HĐ:</td><td style='padding:4px 0;color:#0f172a;'>" + emailEsc + "</td></tr>"
                + "<tr><td style='padding:4px 0;color:#64748b;'>Địa chỉ giao:</td><td style='padding:4px 0;color:#0f172a;'>" + addressEsc + "</td></tr>"
                + "<tr><td style='padding:4px 0;color:#64748b;'>Giao dự kiến:</td><td style='padding:4px 0;color:#0f172a;font-weight:600;'>" + etaText + "</td></tr>"
                + "<tr><td style='padding:4px 0;color:#64748b;'>Thanh toán:</td><td style='padding:4px 0;color:#0f172a;'><strong>" + payMethodEsc + "</strong> — " + payStatusEsc + "</td></tr>"
                + noteRow
                + "</table></td></tr></table>"
                // Items table
                + "<div style='font-size:13px;font-weight:800;text-transform:uppercase;color:#1e3a8a;margin-bottom:8px;letter-spacing:0.04em;'>Chi Tiết Sản Phẩm</div>"
                + "<table width='100%' cellpadding='0' cellspacing='0' style='border-collapse:collapse;border:1px solid #e2e8f0;border-radius:10px;overflow:hidden;'>"
                + "<thead><tr style='background:#eff6ff;color:#1e3a8a;font-size:12px;text-transform:uppercase;'>"
                + "<th style='padding:10px 12px;text-align:left;border-bottom:1px solid #bfdbfe;'>Sản phẩm</th>"
                + "<th style='padding:10px 10px;text-align:left;border-bottom:1px solid #bfdbfe;'>Phiên bản</th>"
                + "<th style='padding:10px 8px;text-align:center;border-bottom:1px solid #bfdbfe;'>SL</th>"
                + "<th style='padding:10px 10px;text-align:right;border-bottom:1px solid #bfdbfe;'>Đơn giá</th>"
                + "<th style='padding:10px 12px;text-align:right;border-bottom:1px solid #bfdbfe;'>Thành tiền</th>"
                + "</tr></thead>"
                + "<tbody>" + rowsHtml + "</tbody>"
                + "</table>"
                // Totals
                + "<table width='100%' cellpadding='0' cellspacing='0' style='margin-top:16px;font-size:13px;'>"
                + "<tr><td style='padding:5px 0;color:#475569;text-align:right;'>Tổng tiền hàng:</td><td style='padding:5px 0 5px 16px;text-align:right;width:130px;font-weight:600;'>" + donHang.TongTienHang.ToString("N0") + "₫</td></tr>"
                + "<tr><td style='padding:5px 0;color:#059669;text-align:right;'>" + discountLabel + ":</td><td style='padding:5px 0 5px 16px;text-align:right;color:#059669;font-weight:600;'>-" + donHang.SoTienGiam.ToString("N0") + "₫</td></tr>"
                + "<tr><td style='padding:5px 0;color:#475569;text-align:right;'>Phí giao hàng:</td><td style='padding:5px 0 5px 16px;text-align:right;'>" + shippingText + "</td></tr>"
                + "<tr><td style='padding:10px 0 0;border-top:2px solid #e2e8f0;color:#0f172a;font-size:15px;font-weight:800;text-align:right;'>TỔNG THANH TOÁN:</td><td style='padding:10px 0 0 16px;border-top:2px solid #e2e8f0;color:#e11d48;font-size:18px;font-weight:800;text-align:right;white-space:nowrap;'>" + donHang.TongThanhToan.ToString("N0") + "₫</td></tr>"
                + "</table>"
                + vietQrBlock
                + "</td></tr>"
                // Footer
                + "<tr><td style='background:#0f172a;padding:16px 28px;color:#cbd5e1;font-size:12px;text-align:center;line-height:1.6;'>"
                + "Hotline hỗ trợ 24/7: <strong style='color:#38bdf8;'>1900 6868</strong> &nbsp;|&nbsp; " + senderNameEsc + " — Hệ Thống Bán Lẻ Điện Thoại Chính Hãng<br/>"
                + "Email này được gửi tự động sau khi quý khách hoàn tất đặt hàng. Vui lòng giữ lại làm chứng từ bảo hành."
                + "</td></tr></table></body></html>";

            string subject = "[" + cfg.SenderName + "] Hóa đơn đơn hàng #" + (donHang.MaDonHangCode ?? donHang.MaDH.ToString()) + " — " + donHang.TongThanhToan.ToString("N0") + "₫";
            return SendHtmlEmail(server, donHang.EmailNhan, subject, bodyHtml, out errorMessage);
        }
    }
}
