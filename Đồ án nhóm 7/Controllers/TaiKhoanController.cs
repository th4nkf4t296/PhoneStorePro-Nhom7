using System;
using System.Configuration;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using Đồ_án_nhóm_7.Models;

namespace Đồ_án_nhóm_7.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly QL_CuaHangDienThoaiEntities db = new QL_CuaHangDienThoaiEntities();

        // Gửi mã OTP 6 số về Gmail trước khi hoàn tất đăng ký
        [HttpPost]
        public JsonResult GuiOtpDangKy(string email, string hoTen = "")
        {
            string emailTrim = (email ?? "").Trim();
            if (string.IsNullOrWhiteSpace(emailTrim) || !Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                return Json(new { success = false, message = "Vui lòng nhập địa chỉ Gmail/Email hợp lệ trước khi gửi mã OTP." });
            }

            if (db.KhachHangs.Any(k => k.Email.ToLower() == emailTrim.ToLower()))
            {
                return Json(new { success = false, message = "Email \"" + emailTrim + "\" đã được đăng ký tài khoản! Vui lòng dùng email khác." });
            }

            if (Session["OtpLastSent"] is DateTime lastSent)
            {
                double sec = (DateTime.Now - lastSent).TotalSeconds;
                if (sec < 30)
                {
                    int wait = (int)Math.Ceiling(30 - sec);
                    return Json(new { success = false, cooldown = wait, message = "Vui lòng đợi " + wait + " giây trước khi gửi lại mã OTP mới." });
                }
            }

            string otpCode = SmtpConfigHelper.TaoMaOtp6So();
            string smtpError;
            bool sentOk = SmtpConfigHelper.SendOtpEmail(Server, emailTrim, hoTen, otpCode, out smtpError);

            if (!sentOk)
            {
                return Json(new
                {
                    success = false,
                    message = smtpError ?? "Không gửi được email qua Gmail SMTP. Hãy kiểm tra lại Cấu hình Gmail OTP trong trang Admin."
                });
            }

            Session["RegisterOtpCode"] = otpCode;
            Session["RegisterOtpEmail"] = emailTrim;
            Session["RegisterOtpExpiry"] = DateTime.Now.AddMinutes(5);
            Session["RegisterOtpAttempts"] = 0;
            Session["OtpLastSent"] = DateTime.Now;

            return Json(new
            {
                success = true,
                cooldown = 30,
                message = "Đã gửi mã OTP 6 chữ số tới Gmail " + emailTrim + ". Vui lòng mở hộp thư đến (hoặc mục Thư rác/Spam) để lấy mã (hiệu lực 5 phút)."
            });
        }

        private static string MaskEmail(string email)
        {
            string e = (email ?? "").Trim();
            int at = e.IndexOf('@');
            if (at <= 1) return e;
            string local = e.Substring(0, at);
            string domain = e.Substring(at);
            int show = Math.Min(3, local.Length);
            return local.Substring(0, show) + "***" + domain;
        }

        private void ClearPendingOtpSession()
        {
            Session.Remove("PendingOtpFlow");
            Session.Remove("PendingOtpCode");
            Session.Remove("PendingOtpEmail");
            Session.Remove("PendingOtpHoTen");
            Session.Remove("PendingOtpExpiry");
            Session.Remove("PendingOtpAttempts");
            Session.Remove("PendingOtpLastSent");
            Session.Remove("PendingRegisterModel");
            Session.Remove("PendingForgotNewPassword");
        }

        // 1. Đăng ký tài khoản khách hàng - Bước 1: Nhập thông tin (GET)
        [HttpGet]
        public ActionResult DangKy()
        {
            if (Session["PendingRegisterModel"] is KhachHang pending)
            {
                return View(pending);
            }
            return View();
        }

        // 1. Đăng ký tài khoản khách hàng - Bước 1: Kiểm tra & gửi OTP sang trang XacThucOtp (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(KhachHang kh, string MatKhauNhapLai, string[] SoThichChon)
        {
            if (string.IsNullOrWhiteSpace(kh.HoTen) ||
                string.IsNullOrWhiteSpace(kh.TaiKhoan) ||
                string.IsNullOrWhiteSpace(kh.MatKhau) ||
                string.IsNullOrWhiteSpace(kh.Email) ||
                string.IsNullOrWhiteSpace(kh.DienThoai))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ các thông tin bắt buộc (*)!";
                return View(kh);
            }

            if (kh.MatKhau.Trim().Length < 6)
            {
                ViewBag.Error = "Mật khẩu phải có ít nhất 6 ký tự!";
                return View(kh);
            }

            if (kh.MatKhau != MatKhauNhapLai)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp!";
                return View(kh);
            }

            string taiKhoanTrim = kh.TaiKhoan.Trim();
            string emailTrim = kh.Email.Trim();
            string sdtTrim = kh.DienThoai.Trim();

            if (!Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ViewBag.Error = "Vui lòng nhập địa chỉ Gmail/Email hợp lệ!";
                return View(kh);
            }

            if (db.KhachHangs.Any(k => k.TaiKhoan.ToLower() == taiKhoanTrim.ToLower()))
            {
                ViewBag.Error = "Tên đăng nhập \"" + taiKhoanTrim + "\" đã được sử dụng! Vui lòng chọn tên khác.";
                return View(kh);
            }

            if (db.KhachHangs.Any(k => k.Email.ToLower() == emailTrim.ToLower()))
            {
                ViewBag.Error = "Địa chỉ Email \"" + emailTrim + "\" đã được đăng ký!";
                return View(kh);
            }

            if (db.KhachHangs.Any(k => k.DienThoai == sdtTrim))
            {
                ViewBag.Error = "Số điện thoại \"" + sdtTrim + "\" đã được đăng ký!";
                return View(kh);
            }

            string otpCode = SmtpConfigHelper.TaoMaOtp6So();
            string smtpError;
            bool sentOk = SmtpConfigHelper.SendOtpEmail(Server, emailTrim, kh.HoTen.Trim(), otpCode, out smtpError, "DangKy");

            if (!sentOk)
            {
                ViewBag.Error = smtpError ?? "Không gửi được mã OTP tới Gmail. Vui lòng kiểm tra lại cấu hình SMTP trong trang Admin.";
                return View(kh);
            }

            var pendingKh = new KhachHang
            {
                HoTen = kh.HoTen.Trim(),
                TaiKhoan = taiKhoanTrim,
                MatKhau = kh.MatKhau.Trim(),
                Email = emailTrim,
                DienThoai = sdtTrim,
                DiaChi = string.IsNullOrWhiteSpace(kh.DiaChi) ? "" : kh.DiaChi.Trim(),
                NgaySinh = kh.NgaySinh,
                GioiTinh = string.IsNullOrWhiteSpace(kh.GioiTinh) ? "Nam" : kh.GioiTinh,
                SoThich = (SoThichChon != null && SoThichChon.Length > 0) ? string.Join(", ", SoThichChon) : "Khám phá công nghệ",
                DiemTichLuy = 10,
                TrangThai = true
            };

            ClearPendingOtpSession();
            Session["PendingOtpFlow"] = "DangKy";
            Session["PendingOtpCode"] = otpCode;
            Session["PendingOtpEmail"] = emailTrim;
            Session["PendingOtpHoTen"] = pendingKh.HoTen;
            Session["PendingOtpExpiry"] = DateTime.Now.AddMinutes(5);
            Session["PendingOtpAttempts"] = 0;
            Session["PendingOtpLastSent"] = DateTime.Now;
            Session["PendingRegisterModel"] = pendingKh;

            return RedirectToAction("XacThucOtp");
        }

        // 2. Đăng nhập (GET) - Hỗ trợ cả Khách hàng và Nhân viên/Quản trị
        [HttpGet]
        public ActionResult DangNhap(string returnUrl = "")
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // 2. Đăng nhập (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhap(string tenDangNhap, string matKhau, string loaiTaiKhoan = "KhachHang", string returnUrl = "")
        {
            ViewBag.ReturnUrl = returnUrl;

            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Tên đăng nhập và Mật khẩu!";
                return View();
            }

            string user = tenDangNhap.Trim();
            string pass = matKhau.Trim();

            // Nếu chọn đăng nhập Quản trị / Nhân viên bán hàng hoặc khớp tài khoản nhân viên
            if (loaiTaiKhoan == "QuanTri")
            {
                var nv = db.NhanViens
                    .Include(n => n.PhanQuyen)
                    .FirstOrDefault(n => (n.TenDangNhap.ToLower() == user.ToLower() || n.Email.ToLower() == user.ToLower()) && n.MatKhau == pass);

                if (nv == null)
                {
                    ViewBag.Error = "Tài khoản quản trị hoặc mật khẩu không chính xác!";
                    return View();
                }

                if (!nv.TrangThai)
                {
                    ViewBag.Error = "Tài khoản nhân viên này đã bị khóa!";
                    return View();
                }

                Session["NhanVien"] = nv;
                Session["TenQuyen"] = nv.PhanQuyen != null ? nv.PhanQuyen.TenQuyen : "Nhân viên bán hàng";
                TempData["Success"] = "Xin chào " + nv.HoTen + " (" + Session["TenQuyen"] + ")!";
                return RedirectToAction("Index", "Admin");
            }

            // Đăng nhập Khách hàng (hoặc tự động kiểm tra nếu gõ tài khoản Admin vào ô Khách hàng)
            var kh = db.KhachHangs.FirstOrDefault(k =>
                (k.TaiKhoan.ToLower() == user.ToLower() || k.Email.ToLower() == user.ToLower() || k.DienThoai == user)
                && k.MatKhau == pass);

            if (kh != null)
            {
                if (!kh.TrangThai)
                {
                    ViewBag.Error = "Tài khoản khách hàng của bạn hiện đang bị tạm khóa!";
                    return View();
                }

                Session["KhachHang"] = kh;
                TempData["Success"] = "Đăng nhập thành công! Xin chào " + kh.HoTen + ".";

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("TrangChu", "CuaHang");
            }

            // Kiểm tra dự phòng nếu người dùng là Admin nhưng quên tích chọn "Quản trị viên"
            var nvFallback = db.NhanViens
                .Include(n => n.PhanQuyen)
                .FirstOrDefault(n => n.TenDangNhap.ToLower() == user.ToLower() && n.MatKhau == pass && n.TrangThai);

            if (nvFallback != null)
            {
                Session["NhanVien"] = nvFallback;
                Session["TenQuyen"] = nvFallback.PhanQuyen != null ? nvFallback.PhanQuyen.TenQuyen : "Quản trị viên";
                TempData["Success"] = "Đăng nhập Quản trị viên thành công! Xin chào " + nvFallback.HoTen + ".";
                return RedirectToAction("Index", "Admin");
            }

            ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không chính xác!";
            return View();
        }

        // 2b. Quên mật khẩu qua Gmail OTP - Bước 1 (GET)
        [HttpGet]
        public ActionResult QuenMatKhau()
        {
            if (string.Equals(Session["PendingOtpFlow"] as string, "QuenMatKhau", StringComparison.OrdinalIgnoreCase) &&
                Session["PendingOtpEmail"] is string pendingEmail)
            {
                ViewBag.Email = pendingEmail;
            }
            return View();
        }

        // Gửi mã OTP đặt lại mật khẩu về đúng Gmail người dùng nhập (giữ tương thích)
        [HttpPost]
        public JsonResult GuiOtpQuenMatKhau(string email)
        {
            string emailTrim = (email ?? "").Trim();
            if (string.IsNullOrWhiteSpace(emailTrim) || !Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                return Json(new { success = false, message = "Vui lòng nhập địa chỉ Gmail/Email hợp lệ!" });
            }

            string hoTen = "";
            var kh = db.KhachHangs.FirstOrDefault(k => k.Email.ToLower() == emailTrim.ToLower());
            if (kh != null)
            {
                if (!kh.TrangThai)
                {
                    return Json(new { success = false, message = "Tài khoản gắn với Gmail này hiện đang bị tạm khóa!" });
                }
                hoTen = kh.HoTen;
            }
            else
            {
                var nv = db.NhanViens.FirstOrDefault(n => n.Email.ToLower() == emailTrim.ToLower());
                if (nv == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tài khoản nào đăng ký với Gmail \"" + emailTrim + "\". Vui lòng kiểm tra lại!" });
                }
                if (!nv.TrangThai)
                {
                    return Json(new { success = false, message = "Tài khoản gắn với Gmail này hiện đang bị tạm khóa!" });
                }
                hoTen = nv.HoTen;
            }

            if (Session["ForgotOtpLastSent"] is DateTime lastSent)
            {
                double sec = (DateTime.Now - lastSent).TotalSeconds;
                if (sec < 30)
                {
                    int wait = (int)Math.Ceiling(30 - sec);
                    return Json(new { success = false, cooldown = wait, message = "Vui lòng đợi " + wait + " giây trước khi gửi lại mã OTP mới." });
                }
            }

            string otpCode = SmtpConfigHelper.TaoMaOtp6So();
            string smtpError;
            bool sentOk = SmtpConfigHelper.SendOtpEmail(Server, emailTrim, hoTen, otpCode, out smtpError, "QuenMatKhau");

            if (!sentOk)
            {
                return Json(new
                {
                    success = false,
                    message = smtpError ?? "Không gửi được email OTP qua Gmail SMTP."
                });
            }

            Session["ForgotOtpCode"] = otpCode;
            Session["ForgotOtpEmail"] = emailTrim;
            Session["ForgotOtpExpiry"] = DateTime.Now.AddMinutes(5);
            Session["ForgotOtpAttempts"] = 0;
            Session["ForgotOtpLastSent"] = DateTime.Now;

            return Json(new
            {
                success = true,
                cooldown = 30,
                message = "Đã gửi mã OTP đặt lại mật khẩu tới Gmail " + emailTrim + ". Vui lòng mở hộp thư đến (hoặc mục Thư rác/Spam) để lấy mã (hiệu lực 5 phút)."
            });
        }

        // 2c. Quên mật khẩu - Bước 1: Kiểm tra Gmail, gửi OTP sang XacThucOtp (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult QuenMatKhau(string Email)
        {
            ViewBag.Email = Email;

            if (string.IsNullOrWhiteSpace(Email))
            {
                ViewBag.Error = "Vui lòng nhập địa chỉ Gmail đã đăng ký!";
                return View();
            }

            string emailTrim = Email.Trim();
            if (!Regex.IsMatch(emailTrim, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ViewBag.Error = "Vui lòng nhập địa chỉ Gmail/Email hợp lệ!";
                return View();
            }

            string hoTen = "";
            var kh = db.KhachHangs.FirstOrDefault(k => k.Email.ToLower() == emailTrim.ToLower());
            if (kh != null)
            {
                if (!kh.TrangThai)
                {
                    ViewBag.Error = "Tài khoản gắn với Gmail này hiện đang bị tạm khóa!";
                    return View();
                }
                hoTen = kh.HoTen;
            }
            else
            {
                var nv = db.NhanViens.FirstOrDefault(n => n.Email.ToLower() == emailTrim.ToLower());
                if (nv == null)
                {
                    ViewBag.Error = "Không tìm thấy tài khoản nào đăng ký với Gmail \"" + emailTrim + "\". Vui lòng kiểm tra lại!";
                    return View();
                }
                if (!nv.TrangThai)
                {
                    ViewBag.Error = "Tài khoản gắn với Gmail này hiện đang bị tạm khóa!";
                    return View();
                }
                hoTen = nv.HoTen;
            }

            string otpCode = SmtpConfigHelper.TaoMaOtp6So();
            string smtpError;
            bool sentOk = SmtpConfigHelper.SendOtpEmail(Server, emailTrim, hoTen, otpCode, out smtpError, "QuenMatKhau");

            if (!sentOk)
            {
                ViewBag.Error = smtpError ?? "Không gửi được mã OTP tới Gmail. Vui lòng kiểm tra cấu hình SMTP trong trang Admin.";
                return View();
            }

            ClearPendingOtpSession();
            Session.Remove("VerifiedForgotEmail");
            Session.Remove("VerifiedForgotExpiry");
            Session["PendingOtpFlow"] = "QuenMatKhau";
            Session["PendingOtpCode"] = otpCode;
            Session["PendingOtpEmail"] = emailTrim;
            Session["PendingOtpHoTen"] = hoTen;
            Session["PendingOtpExpiry"] = DateTime.Now.AddMinutes(5);
            Session["PendingOtpAttempts"] = 0;
            Session["PendingOtpLastSent"] = DateTime.Now;

            return RedirectToAction("XacThucOtp");
        }

        // 2d. Trang xác thực mã OTP riêng (Bước 2 cho cả Đăng ký & Quên mật khẩu)
        [HttpGet]
        public ActionResult XacThucOtp()
        {
            string flow = Session["PendingOtpFlow"] as string;
            string email = Session["PendingOtpEmail"] as string;

            if (string.IsNullOrWhiteSpace(flow) || string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Phiên xác thực OTP chưa được khởi tạo hoặc đã hết hạn. Vui lòng nhập thông tin để nhận mã OTP mới.";
                return RedirectToAction("DangKy");
            }

            int cooldownLeft = 0;
            if (Session["PendingOtpLastSent"] is DateTime lastSent)
            {
                double diff = 30 - (DateTime.Now - lastSent).TotalSeconds;
                if (diff > 0) cooldownLeft = (int)Math.Ceiling(diff);
            }

            ViewBag.OtpFlow = flow;
            ViewBag.OtpEmail = email;
            ViewBag.OtpMaskedEmail = MaskEmail(email);
            ViewBag.CooldownSeconds = cooldownLeft;
            ViewBag.BackUrl = Url.Action(string.Equals(flow, "QuenMatKhau", StringComparison.OrdinalIgnoreCase) ? "QuenMatKhau" : "DangKy", "TaiKhoan");

            return View();
        }

        private bool ThucHienXacThucOtp(string maOtp, out string errorMsg, out string successTitle, out string successSub, out string redirectUrl)
        {
            errorMsg = null;
            successTitle = null;
            successSub = null;
            redirectUrl = null;

            string flow = Session["PendingOtpFlow"] as string;
            string savedOtp = Session["PendingOtpCode"] as string;
            string savedEmail = Session["PendingOtpEmail"] as string;
            DateTime? expiry = Session["PendingOtpExpiry"] as DateTime?;
            int attempts = Session["PendingOtpAttempts"] != null ? (int)Session["PendingOtpAttempts"] : 0;

            if (string.IsNullOrWhiteSpace(flow) || string.IsNullOrWhiteSpace(savedOtp) || string.IsNullOrWhiteSpace(savedEmail) || !expiry.HasValue)
            {
                errorMsg = "Phiên xác thực OTP đã hết hạn. Vui lòng quay lại nhập thông tin để nhận mã mới.";
                return false;
            }

            if (DateTime.Now > expiry.Value)
            {
                errorMsg = "Mã OTP đã hết hạn sau 5 phút! Vui lòng bấm \"Gửi lại mã OTP\" để nhận mã mới.";
                return false;
            }

            if (attempts >= 5)
            {
                errorMsg = "Bạn đã nhập sai OTP quá 5 lần! Vui lòng bấm \"Gửi lại mã OTP\" để nhận mã mới.";
                return false;
            }

            string inputOtp = (maOtp ?? "").Trim();
            if (!Regex.IsMatch(inputOtp, @"^\d{6}$") || !string.Equals(inputOtp, savedOtp, StringComparison.Ordinal))
            {
                Session["PendingOtpAttempts"] = attempts + 1;
                int left = Math.Max(0, 5 - (attempts + 1));
                errorMsg = left > 0
                    ? "Mã OTP chưa chính xác (còn " + left + " lần thử). Vui lòng kiểm tra lại hộp thư Gmail!"
                    : "Bạn đã nhập sai OTP quá 5 lần! Vui lòng bấm \"Gửi lại mã OTP\".";
                return false;
            }

            if (string.Equals(flow, "QuenMatKhau", StringComparison.OrdinalIgnoreCase))
            {
                ClearPendingOtpSession();
                Session["VerifiedForgotEmail"] = savedEmail;
                Session["VerifiedForgotExpiry"] = DateTime.Now.AddMinutes(10);

                successTitle = "Xác Thực OTP Thành Công";
                successSub = "Đang chuyển sang bước tạo mật khẩu mới cho tài khoản...";
                redirectUrl = Url.Action("DatLaiMatKhau", "TaiKhoan");
                return true;
            }

            var pendingKh = Session["PendingRegisterModel"] as KhachHang;
            if (pendingKh == null)
            {
                errorMsg = "Phiên đăng ký đã hết hạn. Vui lòng quay lại trang Đăng ký.";
                return false;
            }

            if (db.KhachHangs.Any(k => k.TaiKhoan.ToLower() == pendingKh.TaiKhoan.ToLower()) ||
                db.KhachHangs.Any(k => k.Email.ToLower() == pendingKh.Email.ToLower()) ||
                db.KhachHangs.Any(k => k.DienThoai == pendingKh.DienThoai))
            {
                errorMsg = "Thông tin tài khoản, Email hoặc SĐT vừa được sử dụng bởi tài khoản khác.";
                return false;
            }

            var newKh = new KhachHang
            {
                HoTen = pendingKh.HoTen,
                TaiKhoan = pendingKh.TaiKhoan,
                MatKhau = pendingKh.MatKhau,
                Email = pendingKh.Email,
                DienThoai = pendingKh.DienThoai,
                DiaChi = pendingKh.DiaChi,
                NgaySinh = pendingKh.NgaySinh,
                GioiTinh = pendingKh.GioiTinh,
                SoThich = pendingKh.SoThich,
                DiemTichLuy = 10,
                NgayDangKy = DateTime.Now,
                TrangThai = true
            };

            db.KhachHangs.Add(newKh);
            db.SaveChanges();

            ClearPendingOtpSession();
            Session["KhachHang"] = newKh;
            TempData["Success"] = "Đăng ký & xác thực Gmail thành công! Chào mừng " + newKh.HoTen + " (Tặng 10 điểm tích lũy).";

            successTitle = "Xác Thực Thành Công";
            successSub = "Tài khoản thành viên của bạn đã được kích hoạt và bảo mật.";
            redirectUrl = Url.Action("TrangChu", "CuaHang");
            return true;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult XacThucOtpAjax(string MaOtp)
        {
            string err, title, sub, redirectUrl;
            bool ok = ThucHienXacThucOtp(MaOtp, out err, out title, out sub, out redirectUrl);
            if (!ok)
            {
                return Json(new { success = false, message = err });
            }
            return Json(new { success = true, title = title, subtitle = sub, redirectUrl = redirectUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacThucOtp(string MaOtp)
        {
            string err, title, sub, redirectUrl;
            bool ok = ThucHienXacThucOtp(MaOtp, out err, out title, out sub, out redirectUrl);
            if (ok)
            {
                return Redirect(redirectUrl);
            }

            string flow = Session["PendingOtpFlow"] as string ?? "DangKy";
            string email = Session["PendingOtpEmail"] as string ?? "";
            int cooldownLeft = 0;
            if (Session["PendingOtpLastSent"] is DateTime lastSent)
            {
                double diff = 30 - (DateTime.Now - lastSent).TotalSeconds;
                if (diff > 0) cooldownLeft = (int)Math.Ceiling(diff);
            }

            ViewBag.Error = err;
            ViewBag.OtpFlow = flow;
            ViewBag.OtpEmail = email;
            ViewBag.OtpMaskedEmail = MaskEmail(email);
            ViewBag.CooldownSeconds = cooldownLeft;
            ViewBag.BackUrl = Url.Action(string.Equals(flow, "QuenMatKhau", StringComparison.OrdinalIgnoreCase) ? "QuenMatKhau" : "DangKy", "TaiKhoan");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult GuiLaiOtp()
        {
            string flow = Session["PendingOtpFlow"] as string;
            string email = Session["PendingOtpEmail"] as string;
            string hoTen = Session["PendingOtpHoTen"] as string ?? "";

            if (string.IsNullOrWhiteSpace(flow) || string.IsNullOrWhiteSpace(email))
            {
                return Json(new { success = false, message = "Phiên xác thực đã hết hạn. Vui lòng quay lại nhập lại thông tin." });
            }

            if (Session["PendingOtpLastSent"] is DateTime lastSent)
            {
                double sec = (DateTime.Now - lastSent).TotalSeconds;
                if (sec < 30)
                {
                    int wait = (int)Math.Ceiling(30 - sec);
                    return Json(new { success = false, cooldown = wait, message = "Vui lòng đợi " + wait + " giây trước khi gửi lại mã OTP mới." });
                }
            }

            string newOtp = SmtpConfigHelper.TaoMaOtp6So();
            string smtpError;
            bool sentOk = SmtpConfigHelper.SendOtpEmail(Server, email, hoTen, newOtp, out smtpError, flow);

            if (!sentOk)
            {
                return Json(new { success = false, message = smtpError ?? "Không gửi lại được email OTP qua Gmail SMTP." });
            }

            Session["PendingOtpCode"] = newOtp;
            Session["PendingOtpExpiry"] = DateTime.Now.AddMinutes(5);
            Session["PendingOtpAttempts"] = 0;
            Session["PendingOtpLastSent"] = DateTime.Now;

            return Json(new
            {
                success = true,
                cooldown = 30,
                message = "Đã gửi lại mã OTP 6 chữ số mới tới Gmail " + MaskEmail(email) + " (hiệu lực 5 phút)."
            });
        }

        // 2e. Tạo mật khẩu mới - Bước 3 sau khi đã xác thực OTP Quên mật khẩu (GET)
        [HttpGet]
        public ActionResult DatLaiMatKhau()
        {
            string verifiedEmail = Session["VerifiedForgotEmail"] as string;
            DateTime? verifiedExpiry = Session["VerifiedForgotExpiry"] as DateTime?;

            if (string.IsNullOrWhiteSpace(verifiedEmail) || !verifiedExpiry.HasValue || DateTime.Now > verifiedExpiry.Value)
            {
                Session.Remove("VerifiedForgotEmail");
                Session.Remove("VerifiedForgotExpiry");
                TempData["Error"] = "Vui lòng xác thực mã OTP qua Gmail trước khi đặt lại mật khẩu mới.";
                return RedirectToAction("QuenMatKhau");
            }

            ViewBag.VerifiedEmail = verifiedEmail;
            ViewBag.MaskedEmail = MaskEmail(verifiedEmail);
            return View();
        }

        // 2f. Lưu mật khẩu mới vào CSDL sau khi xác thực OTP (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(string MatKhauMoi, string MatKhauNhapLai)
        {
            string verifiedEmail = Session["VerifiedForgotEmail"] as string;
            DateTime? verifiedExpiry = Session["VerifiedForgotExpiry"] as DateTime?;

            if (string.IsNullOrWhiteSpace(verifiedEmail) || !verifiedExpiry.HasValue || DateTime.Now > verifiedExpiry.Value)
            {
                Session.Remove("VerifiedForgotEmail");
                Session.Remove("VerifiedForgotExpiry");
                TempData["Error"] = "Phiên đặt lại mật khẩu đã hết hạn. Vui lòng nhập Gmail để nhận mã OTP mới.";
                return RedirectToAction("QuenMatKhau");
            }

            ViewBag.VerifiedEmail = verifiedEmail;
            ViewBag.MaskedEmail = MaskEmail(verifiedEmail);

            if (string.IsNullOrWhiteSpace(MatKhauMoi) || string.IsNullOrWhiteSpace(MatKhauNhapLai))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ mật khẩu mới và xác nhận mật khẩu!";
                return View();
            }

            string matKhauMoiTrim = MatKhauMoi.Trim();
            if (matKhauMoiTrim.Length < 6)
            {
                ViewBag.Error = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                return View();
            }

            if (matKhauMoiTrim != MatKhauNhapLai.Trim())
            {
                ViewBag.Error = "Mật khẩu mới và mật khẩu xác nhận không khớp!";
                return View();
            }

            var kh = db.KhachHangs.FirstOrDefault(k => k.Email.ToLower() == verifiedEmail.ToLower());
            if (kh != null)
            {
                kh.MatKhau = matKhauMoiTrim;
            }
            else
            {
                var nv = db.NhanViens.FirstOrDefault(n => n.Email.ToLower() == verifiedEmail.ToLower());
                if (nv == null)
                {
                    ViewBag.Error = "Không tìm thấy tài khoản gắn với Gmail này!";
                    return View();
                }
                nv.MatKhau = matKhauMoiTrim;
            }

            db.SaveChanges();
            Session.Remove("VerifiedForgotEmail");
            Session.Remove("VerifiedForgotExpiry");

            TempData["Success"] = "Đặt lại mật khẩu thành công cho Gmail " + verifiedEmail + "! Bạn có thể đăng nhập bằng mật khẩu mới ngay bây giờ.";
            return RedirectToAction("DangNhap");
        }

        // 3. Thông tin cá nhân khách hàng
        [HttpGet]
        public ActionResult ThongTinCaNhan()
        {
            if (Session["KhachHang"] == null)
            {
                return RedirectToAction("DangNhap");
            }

            var khSession = Session["KhachHang"] as KhachHang;
            var kh = db.KhachHangs.Find(khSession.MaKH);
            if (kh == null)
            {
                Session["KhachHang"] = null;
                return RedirectToAction("DangNhap");
            }
            return View(kh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThongTinCaNhan(KhachHang model, string[] SoThichChon, string MatKhauMoi)
        {
            if (Session["KhachHang"] == null)
            {
                return RedirectToAction("DangNhap");
            }

            var khSession = Session["KhachHang"] as KhachHang;
            var kh = db.KhachHangs.Find(khSession.MaKH);
            if (kh == null) return RedirectToAction("DangNhap");

            if (db.KhachHangs.Any(k => k.MaKH != kh.MaKH && k.Email.ToLower() == model.Email.Trim().ToLower()))
            {
                ViewBag.Error = "Email này đã được sử dụng bởi tài khoản khác!";
                return View(kh);
            }

            if (db.KhachHangs.Any(k => k.MaKH != kh.MaKH && k.DienThoai == model.DienThoai.Trim()))
            {
                ViewBag.Error = "Số điện thoại này đã được sử dụng bởi tài khoản khác!";
                return View(kh);
            }

            kh.HoTen = model.HoTen.Trim();
            kh.Email = model.Email.Trim();
            kh.DienThoai = model.DienThoai.Trim();
            kh.DiaChi = model.DiaChi;
            kh.GioiTinh = model.GioiTinh;
            kh.NgaySinh = model.NgaySinh;
            if (SoThichChon != null && SoThichChon.Length > 0)
            {
                kh.SoThich = string.Join(", ", SoThichChon);
            }

            if (!string.IsNullOrWhiteSpace(MatKhauMoi))
            {
                kh.MatKhau = MatKhauMoi.Trim();
            }

            db.SaveChanges();
            Session["KhachHang"] = kh;
            TempData["Success"] = "Cập nhật thông tin tài khoản thành công!";
            return RedirectToAction("ThongTinCaNhan");
        }

        // 4. Đăng xuất
        public ActionResult DangXuat()
        {
            Session["KhachHang"] = null;
            Session["NhanVien"] = null;
            Session["TenQuyen"] = null;
            TempData["Success"] = "Bạn đã đăng xuất thành công.";
            return RedirectToAction("TrangChu", "CuaHang");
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

