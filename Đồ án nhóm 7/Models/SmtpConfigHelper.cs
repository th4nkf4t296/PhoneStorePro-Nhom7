using System;
using System.Configuration;
using System.IO;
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

        public static bool SendOtpEmail(HttpServerUtilityBase server, string toEmail, string hoTen, string otpCode, out string errorMessage, string mucDich = "DangKy")
        {
            errorMessage = null;
            var cfg = Load(server);

            if (string.IsNullOrWhiteSpace(cfg.SmtpEmail) || string.IsNullOrWhiteSpace(cfg.SmtpAppPassword))
            {
                errorMessage = "Hệ thống chưa cấu hình tài khoản Gmail và Mật khẩu ứng dụng (App Password). Vui lòng vào trang Admin → Cấu hình Gmail OTP để thiết lập.";
                return false;
            }

            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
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

                using (var msg = new MailMessage())
                {
                    msg.From = new MailAddress(cfg.SmtpEmail, cfg.SenderName, Encoding.UTF8);
                    msg.To.Add(toEmail.Trim());
                    msg.Subject = subjectEmail;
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
                if (msg.IndexOf("5.7.8", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("Username and Password not accepted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("Authentication", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    errorMessage = "Gmail từ chối đăng nhập SMTP. Hãy bật Xác minh 2 bước và dùng đúng Mật khẩu ứng dụng 16 ký tự (App Password), không dùng mật khẩu Gmail thường. Chi tiết: " + msg;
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
    }
}
