using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using SelfRestaurant.Models;
using SelfRestaurant;
using SelfRestaurant.Services;
using System.Data.Entity;
using System.Threading.Tasks;

namespace SelfRestaurant.Areas.Staff.Controllers
{
    public class AccountController : Controller
    {
        private RESTAURANTEntities db = new RESTAURANTEntities();
        private readonly EmailService emailService = new EmailService();

        // GET: Account/LogIn
        public ActionResult LogIn()
        {
            // N?u dã dang nh?p, chuy?n hu?ng theo role
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToRoleDashboard();
            }
            return View();
        }

        // POST: Account/LogIn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LogIn(string username, string password, bool rememberMe = false)
        {
            try
            {
                // Ki?m tra input
                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                {
                    return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin." });
                }

                // Tìm nhân viên trong database
                var employee = db.Employees
                    .Include("EmployeeRoles")
                    .Include("Branches")
                    .FirstOrDefault(e => e.Username == username && e.IsActive == true);

                // Ki?m tra tài kho?n t?n t?i
                if (employee == null)
                {
                    return Json(new { success = false, message = "Tên đăng nhập hoặc mật khẩu không đúng." });
                }

                // Ki?m tra m?t kh?u
                if (employee.Password != password)
                {
                    return Json(new { success = false, message = "Tên đăng nhập hoặc mật khẩu không đúng." });
                }

                // ===== FIX: LUU THÔNG TIN VÀO SESSION =====
                Session["EmployeeID"] = employee.EmployeeID;
                Session["Username"] = employee.Username;
                Session["RoleID"] = employee.RoleID;
                Session["RoleCode"] = employee.EmployeeRoles.RoleCode;
                Session["RoleName"] = employee.EmployeeRoles.RoleName;
                Session["EmployeeName"] = employee.Name;
                Session["BranchID"] = employee.BranchID;
                Session["BranchName"] = employee.Branches.Name;

                // T?o authentication ticket
                var userData = $"{employee.EmployeeID}|{employee.RoleID}|{employee.BranchID}|{employee.EmployeeRoles.RoleCode}";
                var authTicket = new FormsAuthenticationTicket(
                    1,
                    employee.Username,
                    DateTime.Now,
                    DateTime.Now.AddHours(8),
                    rememberMe,
                    userData,
                    FormsAuthentication.FormsCookiePath
                );

                // Mã hóa ticket
                var encryptedTicket = FormsAuthentication.Encrypt(authTicket);
                var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, encryptedTicket)
                {
                    HttpOnly = true,
                    Secure = FormsAuthentication.RequireSSL,
                    Path = FormsAuthentication.FormsCookiePath
                };

                if (rememberMe)
                {
                    authCookie.Expires = authTicket.Expiration;
                }

                Response.Cookies.Add(authCookie);

                // C?p nh?t th?i gian dang nh?p cu?i
                employee.UpdatedAt = DateTime.Now;
                db.SaveChanges();

                // Xác d?nh URL chuy?n hu?ng theo role
                string redirectUrl = GetRedirectUrlByRole(employee.EmployeeRoles.RoleCode);

                return Json(new
                {
                    success = true,
                    message = "Đăng nhập thành công!",
                    redirectUrl = redirectUrl,
                    role = employee.EmployeeRoles.RoleName,
                    name = employee.Name
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // GET: Account/LogOut
        public ActionResult LogOut()
        {
            // Luu tên ngu?i dùng tru?c khi xóa session
            string userName = Session["EmployeeName"]?.ToString() ?? "Người dùng";

            // Xóa authentication và session
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();

            // Thông báo logout thành công
            TempData["SuccessMessage"] = $"Tạm biệt {userName}! Bạn đã đăng xuất thành công.";

            return RedirectToAction("LogIn");
        }

        // ==================== FORGOT PASSWORD (STAFF) ====================

        // GET: Staff/Account/ForgotPassword
        public ActionResult ForgotPassword()
        {
            return View();
        }

        // POST: Staff/Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> ForgotPassword(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                {
                    return Json(new { success = false, message = "Vui lòng nhập email." });
                }

                var employee = db.Employees.FirstOrDefault(e => e.Email == email && e.IsActive == true);

                // Luôn trả về success để tránh dò email
                if (employee == null)
                {
                    return Json(new
                    {
                        success = true,
                        message = "Nếu email tồn tại trong hệ thống, bạn sẽ nhận được link đặt lại mật khẩu."
                    });
                }

                EnsureEmployeeResetTable();

                // Tạo token
                string token = GenerateSecureToken();
                DateTime expiryDate = DateTime.Now.AddMinutes(30);

                // Lưu token
                db.Database.ExecuteSqlCommand(
                    @"INSERT INTO EmployeePasswordResetTokens (EmployeeID, Token, ExpiryDate, IsUsed, CreatedAt)
                      VALUES (@p0, @p1, @p2, @p3, @p4)",
                    employee.EmployeeID, token, expiryDate, false, DateTime.Now);

                // Link reset
                var resetLink = Url.Action("ResetPassword", "Account",
                    new { area = "Staff", token = token },
                    Request.Url.Scheme);

                string body = emailService.GetPasswordResetEmailBody(employee.Name, resetLink);
                var delivery = await emailService.SendEmailAsync(employee.Email, "Đặt Lại Mật Khẩu Nhân Viên - Self Restaurant", body);

                if (!delivery.Success)
                {
                    return Json(new { success = false, message = "Có lỗi khi gửi email. Vui lòng thử lại sau." });
                }

                return Json(new
                {
                    success = true,
                    message = delivery.UsedLocalFallback
                        ? $"Email đã được lưu cục bộ tại {delivery.SavedFilePath}. Mở file đó để lấy link đặt lại mật khẩu."
                        : "Nếu email tồn tại trong hệ thống, bạn sẽ nhận được link đặt lại mật khẩu.",
                    debugResetLink = delivery.UsedLocalFallback ? resetLink : null,
                    deliveryMode = delivery.UsedLocalFallback ? "local" : "smtp"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại sau. " + ex.Message });
            }
        }

        // GET: Staff/Account/ResetPassword
        public ActionResult ResetPassword(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                TempData["ErrorMessage"] = "Link không hợp lệ.";
                return RedirectToAction("LogIn");
            }

            EnsureEmployeeResetTable();

            var tokenData = db.Database.SqlQuery<EmployeePasswordResetTokenModel>(
                @"SELECT TokenID, EmployeeID, Token, ExpiryDate, IsUsed, CreatedAt
                  FROM EmployeePasswordResetTokens
                  WHERE Token = @p0",
                token
            ).FirstOrDefault();

            if (tokenData == null)
            {
                TempData["ErrorMessage"] = "Link đặt lại mật khẩu không hợp lệ.";
                return RedirectToAction("LogIn");
            }

            if (tokenData.IsUsed)
            {
                TempData["ErrorMessage"] = "Link này đã được sử dụng.";
                return RedirectToAction("LogIn");
            }

            if (tokenData.ExpiryDate < DateTime.Now)
            {
                TempData["ErrorMessage"] = "Link đã hết hạn. Vui lòng yêu cầu link mới.";
                return RedirectToAction("ForgotPassword");
            }

            ViewBag.Token = token;
            return View();
        }

        // POST: Staff/Account/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ResetPassword(string token, string newPassword, string confirmPassword)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token))
                {
                    return Json(new { success = false, message = "Token không hợp lệ." });
                }

                if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
                {
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ thông tin." });
                }

                if (newPassword.Length < 6)
                {
                    return Json(new { success = false, message = "Mật khẩu phải có ít nhất 6 ký tự." });
                }

                if (newPassword != confirmPassword)
                {
                    return Json(new { success = false, message = "Mật khẩu xác nhận không khớp." });
                }

                EnsureEmployeeResetTable();

                var tokenData = db.Database.SqlQuery<EmployeePasswordResetTokenModel>(
                    @"SELECT TokenID, EmployeeID, Token, ExpiryDate, IsUsed, CreatedAt
                      FROM EmployeePasswordResetTokens
                      WHERE Token = @p0",
                    token
                ).FirstOrDefault();

                if (tokenData == null || tokenData.IsUsed || tokenData.ExpiryDate < DateTime.Now)
                {
                    return Json(new { success = false, message = "Link không hợp lệ hoặc đã hết hạn." });
                }

                var employee = db.Employees.Find(tokenData.EmployeeID);
                if (employee == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tài khoản nhân viên." });
                }

                employee.Password = newPassword;
                employee.UpdatedAt = DateTime.Now;

                db.Database.ExecuteSqlCommand(
                    "UPDATE EmployeePasswordResetTokens SET IsUsed = 1 WHERE TokenID = @p0",
                    tokenData.TokenID);

                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập với mật khẩu mới.",
                    redirectUrl = Url.Action("LogIn", "Account", new { area = "Staff" })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại. " + ex.Message });
            }
        }

        // Xác d?nh URL chuy?n hu?ng theo role
        private string GetRedirectUrlByRole(string roleCode)
        {
            switch (roleCode)
            {
                case "ADMIN":
                    return Url.Action("Index", "Dashboard", new { area = "Admin" });
                case "MANAGER":
                    return Url.Action("Index", "Home");
                case "CASHIER":
                    return Url.Action("Index", "Cashier", new { area = "Staff" });
                case "WAITER":
                    return Url.Action("Index", "Table", new { area = "Staff" });
                case "CHEF":
                case "KITCHEN_STAFF":
                    return Url.Action("Index", "Chef", new { area = "Staff" });
                default:
                    return Url.Action("Index", "Home");
            }
        }

        private ActionResult RedirectToRoleDashboard()
        {
            if (Session["RoleCode"] != null)
            {
                string roleCode = Session["RoleCode"].ToString();
                string redirectUrl = GetRedirectUrlByRole(roleCode);
                return Redirect(redirectUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        // Tạo token bảo mật (copy từ CustomerController)
        private string GenerateSecureToken()
        {
            using (var rng = new System.Security.Cryptography.RNGCryptoServiceProvider())
            {
                var tokenData = new byte[32];
                rng.GetBytes(tokenData);
                return Convert.ToBase64String(tokenData)
                    .Replace("+", "-")
                    .Replace("/", "_")
                    .Replace("=", "");
            }
        }

        // Đảm bảo bảng EmployeePasswordResetTokens tồn tại
        private void EnsureEmployeeResetTable()
        {
            var sql = @"
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[EmployeePasswordResetTokens]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[EmployeePasswordResetTokens](
        [TokenID] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [EmployeeID] INT NOT NULL,
        [Token] NVARCHAR(200) NOT NULL,
        [ExpiryDate] DATETIME NOT NULL,
        [IsUsed] BIT NOT NULL,
        [CreatedAt] DATETIME NOT NULL
    );
END";
            db.Database.ExecuteSqlCommand(sql);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }

        private class EmployeePasswordResetTokenModel
        {
            public int TokenID { get; set; }
            public int EmployeeID { get; set; }
            public DateTime ExpiryDate { get; set; }
            public bool IsUsed { get; set; }
            public DateTime CreatedAt { get; set; }
            public string Token { get; set; }
        }
    }
}

