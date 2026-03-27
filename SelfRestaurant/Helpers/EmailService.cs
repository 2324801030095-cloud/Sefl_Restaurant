using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;

namespace SelfRestaurant.Services
{
    public sealed class EmailDeliveryResult
    {
        public bool Success { get; set; }
        public bool UsedLocalFallback { get; set; }
        public string SavedFilePath { get; set; }
        public string Message { get; set; }
    }

    public class EmailService
    {
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;
        private readonly bool _enableSSL;
        private readonly string _emailFrom;
        private readonly string _emailFromName;

        public EmailService()
        {
            _smtpHost = GetSetting("SmtpHost", string.Empty);
            _smtpPort = GetIntSetting("SmtpPort", 587);
            _smtpUsername = GetSetting("SmtpUsername", string.Empty);
            _smtpPassword = GetSetting("SmtpPassword", string.Empty);
            _enableSSL = GetBoolSetting("SmtpEnableSSL", true);
            _emailFrom = GetSetting("EmailFrom", "no-reply@example.com");
            _emailFromName = GetSetting("EmailFromName", "Self Restaurant");
        }

        public async Task<EmailDeliveryResult> SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                if (ShouldUseLocalFallback())
                {
                    var savedFile = SaveEmailToLocalOutbox(toEmail, subject, body);
                    return new EmailDeliveryResult
                    {
                        Success = true,
                        UsedLocalFallback = true,
                        SavedFilePath = savedFile,
                        Message = "Email đã được lưu vào outbox cục bộ."
                    };
                }

                using (var message = new MailMessage())
                {
                    message.From = new MailAddress(_emailFrom, _emailFromName);
                    message.To.Add(new MailAddress(toEmail));
                    message.Subject = subject;
                    message.Body = body;
                    message.IsBodyHtml = true;

                    using (var smtp = new SmtpClient(_smtpHost, _smtpPort))
                    {
                        if (!string.IsNullOrWhiteSpace(_smtpUsername))
                        {
                            smtp.Credentials = new NetworkCredential(_smtpUsername, _smtpPassword);
                        }

                        smtp.EnableSsl = _enableSSL;
                        await smtp.SendMailAsync(message);
                    }
                }

                return new EmailDeliveryResult
                {
                    Success = true,
                    UsedLocalFallback = false,
                    Message = "Email đã được gửi thành công."
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Email Error: {ex.Message}");

                try
                {
                    var savedFile = SaveEmailToLocalOutbox(toEmail, subject, body);
                    return new EmailDeliveryResult
                    {
                        Success = true,
                        UsedLocalFallback = true,
                        SavedFilePath = savedFile,
                        Message = $"Không gửi được qua SMTP, email đã được lưu cục bộ. {ex.Message}"
                    };
                }
                catch (Exception fallbackEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Email Fallback Error: {fallbackEx.Message}");
                    return new EmailDeliveryResult
                    {
                        Success = false,
                        UsedLocalFallback = false,
                        Message = ex.Message
                    };
                }
            }
        }

        public string GetPasswordResetEmailBody(string customerName, string resetLink)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{
            font-family: 'Arial', sans-serif;
            background-color: #f4f4f4;
            margin: 0;
            padding: 0;
        }}
        .container {{
            max-width: 600px;
            margin: 20px auto;
            background-color: #ffffff;
            border-radius: 8px;
            overflow: hidden;
            box-shadow: 0 2px 8px rgba(0,0,0,0.1);
        }}
        .header {{
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            color: white;
            padding: 30px;
            text-align: center;
        }}
        .header h1 {{
            margin: 0;
            font-size: 28px;
        }}
        .content {{
            padding: 30px;
            color: #333333;
        }}
        .content h2 {{
            color: #d9534f;
            margin-top: 0;
        }}
        .content p {{
            line-height: 1.6;
            margin: 15px 0;
        }}
        .btn {{
            display: inline-block;
            padding: 12px 30px;
            background-color: #d9534f;
            color: white;
            text-decoration: none;
            border-radius: 5px;
            margin: 20px 0;
            font-weight: bold;
        }}
        .btn:hover {{
            background-color: #c9423f;
        }}
        .footer {{
            background-color: #f8f9fa;
            padding: 20px;
            text-align: center;
            font-size: 12px;
            color: #6c757d;
        }}
        .warning {{
            background-color: #fff3cd;
            border-left: 4px solid #ffc107;
            padding: 12px;
            margin: 20px 0;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Self Restaurant</h1>
        </div>
        <div class='content'>
            <h2>Đặt Lại Mật Khẩu</h2>
            <p>Xin chào <strong>{HttpUtility.HtmlEncode(customerName)}</strong>,</p>
            <p>Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn.</p>
            <p>Vui lòng nhấp vào nút bên dưới để đặt lại mật khẩu:</p>
            
            <div style='text-align: center;'>
                <a href='{HttpUtility.HtmlAttributeEncode(resetLink)}' class='btn'>Đặt Lại Mật Khẩu</a>
            </div>

            <div class='warning'>
                <strong>⚠️ Lưu ý:</strong>
                <ul style='margin: 10px 0; padding-left: 20px;'>
                    <li>Link này chỉ có hiệu lực trong vòng <strong>30 phút</strong></li>
                    <li>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này</li>
                    <li>Không chia sẻ link này với bất kỳ ai</li>
                </ul>
            </div>

            <p>Hoặc copy và paste link sau vào trình duyệt:</p>
            <p style='word-break: break-all; color: #667eea;'>{HttpUtility.HtmlEncode(resetLink)}</p>

            <p style='margin-top: 30px;'>
                Trân trọng,<br>
                <strong>Đội ngũ Self Restaurant</strong>
            </p>
        </div>
        <div class='footer'>
            <p>© 2025 Self Restaurant. All rights reserved.</p>
            <p>Đây là email tự động, vui lòng không trả lời email này.</p>
        </div>
    </div>
</body>
</html>";
        }

        private string SaveEmailToLocalOutbox(string toEmail, string subject, string body)
        {
            var outboxRoot = HostingEnvironment.MapPath("~/App_Data/MailOutbox")
                ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "MailOutbox");

            Directory.CreateDirectory(outboxRoot);

            var safeSubject = MakeSafeFileName(string.IsNullOrWhiteSpace(subject) ? "Email" : subject);
            var fileName = $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_{safeSubject}.html";
            var filePath = Path.Combine(outboxRoot, fileName);

            var html = $@"<!doctype html>
<html>
<head>
  <meta charset=""utf-8"">
  <title>{HttpUtility.HtmlEncode(subject)}</title>
</head>
<body style=""font-family: Arial, sans-serif;"">
  <h2>Local Mail Outbox</h2>
  <p><strong>To:</strong> {HttpUtility.HtmlEncode(toEmail)}</p>
  <p><strong>Subject:</strong> {HttpUtility.HtmlEncode(subject)}</p>
  <hr />
  {body}
</body>
</html>";

            File.WriteAllText(filePath, html);
            return filePath;
        }

        private bool ShouldUseLocalFallback()
        {
            return IsMissingOrPlaceholder(_smtpHost)
                || IsMissingOrPlaceholder(_emailFrom)
                || IsMissingOrPlaceholder(_smtpUsername)
                || IsMissingOrPlaceholder(_smtpPassword);
        }

        private static string MakeSafeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }

            return name.Length > 80 ? name.Substring(0, 80) : name;
        }

        private static bool IsMissingOrPlaceholder(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            return value.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetSetting(string key, string defaultValue)
        {
            var value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        }

        private static int GetIntSetting(string key, int defaultValue)
        {
            int value;
            return int.TryParse(ConfigurationManager.AppSettings[key], out value) ? value : defaultValue;
        }

        private static bool GetBoolSetting(string key, bool defaultValue)
        {
            bool value;
            return bool.TryParse(ConfigurationManager.AppSettings[key], out value) ? value : defaultValue;
        }
    }
}
