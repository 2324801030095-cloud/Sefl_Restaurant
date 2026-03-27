using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using SelfRestaurant.Models;
using SelfRestaurant.Services;
using SelfRestaurant.ViewModels;

namespace SelfRestaurant.Controllers
{
    public class CustomerController : Controller
    {
        private RESTAURANTEntities db = new RESTAURANTEntities();
        private EmailService emailService = new EmailService();

        // ==================== LOGIN ====================

        // GET: Customer/Login
        public ActionResult Login(string returnUrl)
        {
            // Chỉ coi là đã đăng nhập khách hàng khi có CustomerID trong Session
            if (Session["CustomerID"] != null)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction("Dashboard");
            }
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: Customer/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Login(LoginViewModel model)
        {
            try
            {
                if (string.IsNullOrEmpty(model?.Username) || string.IsNullOrEmpty(model?.Password))
                {
                    return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin." });
                }

                var customer = db.Customers
                    .FirstOrDefault(c =>
                        c.IsActive == true &&
                        (c.Username == model.Username
                         || c.Email == model.Username
                         || c.PhoneNumber == model.Username));

                if (customer == null)
                {
                    return Json(new { success = false, message = "Tên đăng nhập/Email/SĐT không tồn tại." });
                }

                // So sánh mật khẩu (trong thực tế phải dùng hashing)
                if (customer.Password != model.Password)
                {
                    return Json(new { success = false, message = "Mật khẩu không chính xác." });
                }

                // Lưu vào Session
                Session["CustomerID"] = customer.CustomerID;
                Session["CustomerUsername"] = customer.Username ?? customer.Email ?? customer.PhoneNumber;
                Session["CustomerName"] = customer.Name;
                Session["CustomerPhoneNumber"] = customer.PhoneNumber;
                Session["CustomerLoyaltyPoints"] = customer.LoyaltyPoints ?? 0;
                Session["CustomerEmail"] = customer.Email;

                // Tạo authentication ticket
                var principalName = customer.Username ?? customer.Email ?? customer.PhoneNumber;
                var userData = $"{customer.CustomerID}|{principalName}|{customer.PhoneNumber}";
                var authTicket = new FormsAuthenticationTicket(
                    1,
                    principalName,
                    DateTime.Now,
                    DateTime.Now.AddHours(24),
                    model.RememberMe,
                    userData,
                    FormsAuthentication.FormsCookiePath
                );

                var encryptedTicket = FormsAuthentication.Encrypt(authTicket);
                var authCookie = new HttpCookie(FormsAuthentication.FormsCookieName, encryptedTicket)
                {
                    HttpOnly = true,
                    Secure = FormsAuthentication.RequireSSL,
                    Path = FormsAuthentication.FormsCookiePath
                };

                if (model.RememberMe)
                {
                    authCookie.Expires = authTicket.Expiration;
                }

                Response.Cookies.Add(authCookie);

                customer.UpdatedAt = DateTime.Now;
                db.SaveChanges();

                // Xác định trang cần chuyển hướng sau khi đăng nhập
                string redirectUrl;
                var returnUrl = Request["returnUrl"];
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    redirectUrl = returnUrl;
                }
                else
                {
                    redirectUrl = Url.Action("Index", "Home");
                }

                return Json(new
                {
                    success = true,
                    message = "Đăng nhập thành công!",
                    redirectUrl = redirectUrl,
                    name = customer.Name
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Login Error: {ex.Message}\n{ex.StackTrace}");
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // ==================== REGISTER ====================

        // GET: Customer/Register
        public ActionResult Register()
        {
            return View();
        }

        // POST: Customer/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                    return Json(new { success = false, message = string.Join(", ", errors) });
                }

                if (db.Customers.Any(c => c.Username == model.Username))
                {
                    return Json(new { success = false, message = "Tên đăng nhập đã tồn tại." });
                }

                if (db.Customers.Any(c => c.Email == model.Email))
                {
                    return Json(new { success = false, message = "Email đã được sử dụng." });
                }

                var newCustomer = new Customers
                {
                    Name = model.Name,
                    Username = model.Username,
                    Password = model.Password, // Trong thực tế nên hash
                    PhoneNumber = model.PhoneNumber,
                    Email = model.Email,
                    Gender = model.Gender,
                    Address = model.Address,
                    DateOfBirth = model.DateOfBirth,
                    LoyaltyPoints = 0,
                    IsActive = true,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                db.Customers.Add(newCustomer);
                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Đăng ký thành công! Vui lòng đăng nhập.",
                    redirectUrl = Url.Action("Login")
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Register Error: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // ==================== DASHBOARD ====================

        // GET: Customer/Dashboard
        [Authorize]
        public ActionResult Dashboard()
        {
            try
            {
                if (Session["CustomerID"] == null)
                {
                    return RedirectToAction("Login");
                }

                int customerId = (int)Session["CustomerID"];
                var customer = db.Customers.Find(customerId);

                if (customer == null)
                {
                    return RedirectToAction("Login");
                }

                // Lấy danh sách đơn hàng
                var orders = db.Orders
                    .Include(o => o.OrderStatus)
                    .Include(o => o.OrderItems)
                    .Where(o => o.CustomerID == customerId && o.IsActive == true)
                    .OrderByDescending(o => o.OrderTime)
                    .Take(10)
                    .ToList()
                    .Select(o => new OrderSummaryViewModel
                    {
                        OrderID = o.OrderID,
                        OrderCode = o.OrderCode,
                        OrderTime = o.OrderTime,
                        StatusCode = o.OrderStatus != null ? o.OrderStatus.StatusCode : "UNKNOWN",
                        StatusName = o.OrderStatus != null ? o.OrderStatus.StatusName : "Không xác định",
                        TotalAmount = o.OrderItems != null ? o.OrderItems.Sum(oi => oi.LineTotal) : 0m,
                        ItemCount = o.OrderItems != null ? o.OrderItems.Count : 0
                    })
                    .ToList();

                // Tạo ViewModel với đầy đủ thông tin
                var viewModel = new DashboardViewModel
                {
                    CustomerID = customer.CustomerID,
                    CustomerName = customer.Name,
                    CustomerPhone = customer.PhoneNumber,
                    CustomerEmail = customer.Email,
                    CustomerAddress = customer.Address,
                    Gender = customer.Gender,
                    DateOfBirth = customer.DateOfBirth,
                    LoyaltyPoints = customer.LoyaltyPoints ?? 0,
                    Orders = orders,
                    TotalOrders = orders.Count,
                    TotalSpent = orders.Sum(o => o.TotalAmount),
                    PendingOrders = orders.Count(o => o.StatusCode == "PENDING" || o.StatusCode == "CONFIRMED"),
                    CompletedOrders = orders.Count(o => o.StatusCode == "COMPLETED")
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Login");
            }
        }

        // ==================== PROFILE ====================

        // GET: Customer/Profile (chuyển về Dashboard)
        [Authorize]
        public ActionResult Profile()
        {
            return RedirectToAction("Dashboard");
        }

        // POST: Customer/UpdateProfile
        [HttpPost]
        [Authorize]
        public ActionResult UpdateProfile(Customers model)
        {
            try
            {
                if (Session["CustomerID"] == null)
                {
                    return RedirectToAction("Login");
                }

                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
                    return RedirectToAction("Dashboard");
                }

                int cId = (int)Session["CustomerID"];
                var cust = db.Customers.Find(cId);

                if (cust == null)
                {
                    TempData["Error"] = "Không tìm thấy khách hàng.";
                    return RedirectToAction("Dashboard");
                }

                cust.Name = model.Name;
                cust.Email = model.Email;
                cust.PhoneNumber = model.PhoneNumber;
                cust.Address = model.Address;
                cust.Gender = model.Gender;
                cust.DateOfBirth = model.DateOfBirth;
                cust.UpdatedAt = DateTime.Now;

                db.SaveChanges();

                Session["CustomerName"] = cust.Name;
                Session["CustomerPhoneNumber"] = cust.PhoneNumber;
                Session["CustomerEmail"] = cust.Email;

                TempData["Success"] = "Cập nhật thông tin thành công!";
                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra khi cập nhật thông tin: " + ex.Message;
                return RedirectToAction("Dashboard");
            }
        }

        // POST: Customer/ChangePassword
        [HttpPost]
        [Authorize]
        public ActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            try
            {
                if (Session["CustomerID"] == null)
                {
                    return RedirectToAction("Login");
                }

                if (string.IsNullOrWhiteSpace(currentPassword) ||
                    string.IsNullOrWhiteSpace(newPassword) ||
                    string.IsNullOrWhiteSpace(confirmPassword))
                {
                    TempData["Error"] = "Vui lòng điền đầy đủ thông tin mật khẩu.";
                    return RedirectToAction("Dashboard");
                }

                if (newPassword.Length < 6)
                {
                    TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                    return RedirectToAction("Dashboard");
                }

                if (newPassword != confirmPassword)
                {
                    TempData["Error"] = "Mật khẩu mới và xác nhận không khớp.";
                    return RedirectToAction("Dashboard");
                }

                int customerId = (int)Session["CustomerID"];
                var customer = db.Customers.Find(customerId);

                if (customer == null)
                {
                    TempData["Error"] = "Không tìm thấy khách hàng.";
                    return RedirectToAction("Dashboard");
                }

                if (customer.Password != currentPassword)
                {
                    TempData["Error"] = "Mật khẩu hiện tại không đúng.";
                    return RedirectToAction("Dashboard");
                }

                customer.Password = newPassword;
                customer.UpdatedAt = DateTime.Now;
                db.SaveChanges();

                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("Dashboard");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra khi đổi mật khẩu: " + ex.Message;
                return RedirectToAction("Dashboard");
            }
        }

        // ==================== FORGOT PASSWORD ====================

        // GET: Customer/ForgotPassword
        public ActionResult ForgotPassword()
        {
            return View();
        }

        // POST: Customer/ForgotPassword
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

                // Kiểm tra email có tồn tại không
                var customer = db.Customers.FirstOrDefault(c => c.Email == email && c.IsActive == true);

                // Luôn trả về success để tránh bị dò email
                if (customer == null)
                {
                    return Json(new
                    {
                        success = true,
                        message = "Nếu email tồn tại trong hệ thống, bạn sẽ nhận được link đặt lại mật khẩu."
                    });
                }

                // Tạo token reset password
                string token = GenerateSecureToken();
                DateTime expiryDate = DateTime.Now.AddMinutes(30);

                // Lưu token vào database
                db.Database.ExecuteSqlCommand(
                    @"INSERT INTO PasswordResetTokens (CustomerID, Token, ExpiryDate, IsUsed, CreatedAt) 
                      VALUES (@p0, @p1, @p2, @p3, @p4)",
                    customer.CustomerID, token, expiryDate, false, DateTime.Now
                );

                // Tạo link reset password
                var resetLink = Url.Action("ResetPassword", "Customer",
                    new { token = token },
                    Request.Url.Scheme);

                // Gửi email
                string emailBody = emailService.GetPasswordResetEmailBody(customer.Name, resetLink);
                var delivery = await emailService.SendEmailAsync(
                    customer.Email,
                    "Đặt Lại Mật Khẩu - Self Restaurant",
                    emailBody
                );

                if (!delivery.Success)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Có lỗi khi gửi email. Vui lòng thử lại sau."
                    });
                }

                var response = new
                {
                    success = true,
                    message = delivery.UsedLocalFallback
                        ? $"Email đã được lưu cục bộ tại {delivery.SavedFilePath}. Mở file đó để lấy link đặt lại mật khẩu."
                        : "Nếu email tồn tại trong hệ thống, bạn sẽ nhận được link đặt lại mật khẩu.",
                    debugResetLink = delivery.UsedLocalFallback ? resetLink : null,
                    deliveryMode = delivery.UsedLocalFallback ? "local" : "smtp"
                };

                return Json(response);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ForgotPassword Error: {ex.Message}\n{ex.StackTrace}");
                return Json(new
                {
                    success = false,
                    message = "Có lỗi xảy ra. Vui lòng thử lại sau."
                });
            }
        }

        // ==================== RESET PASSWORD ====================

        // GET: Customer/ResetPassword
        public ActionResult ResetPassword(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "Link không hợp lệ.";
                return RedirectToAction("Login");
            }

            // Kiểm tra token
            var tokenData = db.Database.SqlQuery<PasswordResetTokenModel>(
                @"SELECT TokenID, CustomerID, Token, ExpiryDate, IsUsed 
                  FROM PasswordResetTokens 
                  WHERE Token = @p0",
                token
            ).FirstOrDefault();

            if (tokenData == null)
            {
                TempData["Error"] = "Link đặt lại mật khẩu không hợp lệ.";
                return RedirectToAction("Login");
            }

            if (tokenData.IsUsed)
            {
                TempData["Error"] = "Link này đã được sử dụng.";
                return RedirectToAction("Login");
            }

            if (tokenData.ExpiryDate < DateTime.Now)
            {
                TempData["Error"] = "Link đã hết hạn. Vui lòng yêu cầu link mới.";
                return RedirectToAction("ForgotPassword");
            }

            ViewBag.Token = token;
            return View();
        }

        // POST: Customer/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(string token, string newPassword, string confirmPassword)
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

                // Kiểm tra token
                var tokenData = db.Database.SqlQuery<PasswordResetTokenModel>(
                    @"SELECT TokenID, CustomerID, Token, ExpiryDate, IsUsed 
                      FROM PasswordResetTokens 
                      WHERE Token = @p0",
                    token
                ).FirstOrDefault();

                if (tokenData == null || tokenData.IsUsed || tokenData.ExpiryDate < DateTime.Now)
                {
                    return Json(new { success = false, message = "Link không hợp lệ hoặc đã hết hạn." });
                }

                // Cập nhật mật khẩu
                var customer = db.Customers.Find(tokenData.CustomerID);
                if (customer == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy khách hàng." });
                }

                customer.Password = newPassword; // Trong thực tế nên hash password
                customer.UpdatedAt = DateTime.Now;

                // Đánh dấu token đã sử dụng
                db.Database.ExecuteSqlCommand(
                    "UPDATE PasswordResetTokens SET IsUsed = 1 WHERE TokenID = @p0",
                    tokenData.TokenID
                );

                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập với mật khẩu mới.",
                    redirectUrl = Url.Action("Login", "Customer")
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ResetPassword Error: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại." });
            }
        }

        // ==================== LOGOUT ====================

        // GET: Customer/Logout
        public ActionResult Logout()
        {
            string customerName = Session["CustomerName"]?.ToString() ?? "Khách hàng";

            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();

            TempData["SuccessMessage"] = $"Tạm biệt {customerName}! Bạn đã đăng xuất thành công.";

            return RedirectToAction("Index", "Home");
        }

        // ==================== TEST EMAIL ====================

        // GET: Customer/TestEmail
        public async Task<ActionResult> TestEmail()
        {
            try
            {
                var result = await emailService.SendEmailAsync(
                    "nguyenvinhquang9a8@gmail.com", // Thay bằng email test của bạn
                    "Test Email - Self Restaurant",
                    @"<h1 style='color: #d9534f;'>🍽️ Test Email Self Restaurant</h1>
                      <p>Nếu bạn nhận được email này, cấu hình email đã hoạt động!</p>
                      <p><strong>Thời gian:</strong> " + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + @"</p>"
                );

                if (result.Success)
                    return Content(result.UsedLocalFallback
                        ? $"✅ Email đã được lưu cục bộ tại: {result.SavedFilePath}"
                        : "✅ Email đã gửi thành công! Vui lòng kiểm tra hộp thư.");
                else
                    return Content("❌ Gửi email thất bại! Vui lòng kiểm tra cấu hình Web.config.");
            }
            catch (Exception ex)
            {
                return Content($"❌ Lỗi: {ex.Message}");
            }
        }

        // ==================== HELPER METHODS ====================

        // Tạo token bảo mật
        private string GenerateSecureToken()
        {
            using (var rng = new RNGCryptoServiceProvider())
            {
                var tokenData = new byte[32];
                rng.GetBytes(tokenData);
                return Convert.ToBase64String(tokenData)
                    .Replace("+", "-")
                    .Replace("/", "_")
                    .Replace("=", "");
            }
        }

        // ==================== DISPOSE ====================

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
