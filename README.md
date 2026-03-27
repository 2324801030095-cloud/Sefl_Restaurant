# SelfRestaurant

## Chạy project sau khi clone

1. Mở `SelfRestaurant.sln` bằng Visual Studio.
2. Khôi phục package NuGet nếu Visual Studio chưa tự làm.
3. Tạo database SQL Server từ file `sqlchuan.sql` hoặc `test.sql`.
4. Cập nhật chuỗi kết nối trong `SelfRestaurant/Web.config` nếu tên server hoặc database của bạn khác.
5. Chạy project.

## Những gì đã được chuẩn hóa để clone về dùng được

- Không còn hardcode credential thật trong `Web.config`.
- Email đặt lại mật khẩu có cơ chế fallback:
  - Nếu bạn cấu hình SMTP thật, hệ thống sẽ gửi email như bình thường.
  - Nếu chưa cấu hình SMTP, email sẽ được lưu tại `SelfRestaurant/App_Data/MailOutbox/` để bạn mở link reset ngay trên máy local.
- Upload ảnh món ăn dùng thư mục dự án `~/Images`, không phụ thuộc đường dẫn máy cá nhân.

## Cấu hình email

Nếu muốn gửi email thật, điền các giá trị sau trong `SelfRestaurant/Web.config`:

- `EmailFrom`
- `SmtpHost`
- `SmtpUsername`
- `SmtpPassword`
- `AdminEmail`

## Cấu hình local mặc định

- `PublicBaseUrl` đang để `http://localhost:44318`
- `VNPAY_*` và `GoogleClient*` đang để placeholder để tránh lộ secret

Nếu bạn muốn bật VNPay hoặc Google OAuth thật, điền lại các giá trị tương ứng trong `Web.config`.
