# BAO CAO TONG HOP DE TAI SELF RESTAURANT

## 1. Thong tin chung

- Ten de tai: He thong nha hang tu phuc vu `Self Restaurant`
- Thoi diem tong hop bao cao: `22/03/2026`
- Co so danh gia: toan bo ma nguon trong thu muc du an, cau truc module, file CSDL `sqlchuan.sql`, cac file giao dien, cau hinh he thong va moc cap nhat cua file ke hoach `Project.mpp`
- Ghi chu ve tien do: file `D:\Quản lí dự án cntt\Q3\Project.mpp` co thoi gian cap nhat `22/03/2026 22:43`, tuy nhien moi truong hien tai khong doc duoc noi dung chi tiet cua file `.mpp`; vi vay phan tien do duoi day duoc tong hop dua tren ma nguon va cac moc cap nhat trong du an

## 2. Muc tieu de tai

De tai `Self Restaurant` huong toi xay dung mot he thong quan ly va phuc vu nha hang theo mo hinh tu phuc vu. Khach hang co the dang nhap, chon chi nhanh, chon ban thong qua ma QR hoac giao dien web, xem menu theo ngay, dat mon, gui yeu cau xuong bep va theo doi trang thai don hang. O phia noi bo, he thong tach thanh cac khu vuc quan tri va nhan vien de xu ly mon an, thanh toan, bao cao doanh thu va quan ly du lieu van hanh.

Muc tieu cua de tai khong chi dung lai o dat mon online, ma con tao ra mot quy trinh khap kin gom:

- Khach hang tu thao tac tren giao dien web
- Bep tiep nhan va cap nhat trang thai che bien
- Thu ngan xu ly hoa don, diem tich luy va ket thuc don
- Quan tri vien quan ly nhan su, mon an, nguyen lieu, danh muc, ban an va bao cao

## 3. Tong quan hien trang ma nguon

Qua trinh doc ma nguon cho thay du an duoc phat trien theo kien truc ASP.NET MVC truyen thong tren `.NET Framework 4.7.2`, su dung `Entity Framework 6.4.4`, `SQL Server`, `Bootstrap 5`, `jQuery` va mo hinh `Areas` de tach phan quyen.

Thong ke tong quan tai thoi diem bao cao:

- `74` file C# khong tinh `bin/obj`
- `18` controller
- `46` file view `.cshtml`
- Khoang `8446` dong ma C# khong tinh file build sinh tu dong
- Co it nhat `25` bang du lieu trong `sqlchuan.sql`
- Co cac view CSDL phuc vu tong hop du lieu nhu `ActiveOrders`, `DishDetails`, `BranchRevenue`, `CustomerLoyalty`, `TableNumbers`

Du an duoc chia thanh 3 khu vuc lon:

- Khu vuc cong khai va khach hang: `Home`, `Menu`, `Order`, `Customer`
- Khu vuc nhan vien: `Areas/Staff`
- Khu vuc quan tri: `Areas/Admin`

## 4. Kien truc va cong nghe su dung

### 4.1. Tang ung dung

Du an ap dung mo hinh MVC:

- `Models`: luu cac ViewModel va mot so model mapping bo sung
- `Controllers`: xu ly nghiep vu, phan quyen va luong thao tac
- `Views`: hien thi giao dien cho khach hang, bep, thu ngan va quan tri

Ngoai ra, du an con su dung:

- `BaseController` de dong bo kiem tra session nhan vien
- `CustomAuthorizeAttribute` de phan quyen theo `RoleCode`
- `EmailService` de gui email quen mat khau
- `FormsAuthentication` cho dang nhap khach hang va nhan vien

### 4.2. Tang du lieu

He thong dung `RESTAURANTEntities` theo kieu `Database First` voi `EDMX`. Trong file `sqlchuan.sql`, co the thay ro cac thanh phan:

- Bang chi nhanh, ban an, menu, danh muc, mon an
- Bang don hang, chi tiet don, hoa don, thanh toan
- Bang khach hang, the thanh vien, token khoi phuc mat khau
- Bang nhan vien, vai tro nhan vien
- Bang nguyen lieu, thanh phan mon, cau hinh nguyen lieu cho tung mon trong don

### 4.3. Tuyyen duong va phan khu

He thong dang ky route mac dinh:

- Route goc: `{controller}/{action}/{id}`
- Area `Admin`: mac dinh vao `Admin/Dashboard/Index`
- Area `Staff`: mac dinh vao `Staff/Account/LogIn`

Dieu nay cho thay de tai da duoc to chuc theo huong san pham hoan chinh, co tach biet giua nguoi dung ben ngoai va nguoi dung noi bo.

## 5. Phan tich chuc nang da xay dung

### 5.1. Chuc nang danh cho khach hang

Doc cac file `CustomerController.cs`, `HomeController.cs`, `MenuController.cs`, `OrderController.cs` cho thay he thong da hoan thien mot luong nghiep vu kha day du:

- Dang ky tai khoan khach hang
- Dang nhap bang username, email hoac so dien thoai
- Dang xuat va cap nhat thong tin ca nhan
- Doi mat khau, quen mat khau, dat lai mat khau qua email
- Chon chi nhanh va xem danh sach ban dang kha dung
- Quet QR de vao dung ban
- Tu dong tao menu theo ngay cho tung chi nhanh
- Xem menu theo danh muc, hinh anh, gia, mo ta, mon chay
- Dat mon, them ghi chu mon
- Gui don xuong bep
- Theo doi trang thai don hang
- Xac nhan da nhan mon
- Xem lich su don hang va diem tich luy tai Dashboard

Mot diem noi bat la he thong luu thong tin ban hien tai vao `Session`, nhờ do khach co the quay lai dung ban dang su dung va tiep tuc theo doi don.

### 5.2. Chuc nang danh cho bep

Qua `ChefController.cs` va cac `ChefViewModels`, module bep khong chi dung o xem danh sach don:

- Theo doi don theo 3 nhom: cho xu ly, dang che bien, san sang
- Cap nhat trang thai don `PENDING`, `CONFIRMED`, `PREPARING`, `READY`, `SERVING`, `COMPLETED`
- Huy don va luu ly do huy
- Quan ly menu hom nay cua chi nhanh
- Them mon moi truc tiep tu khu vuc bep
- Sua mon, an mon, mo ban lai mon
- Gan va luu thanh phan nguyen lieu cho tung mon trong don
- Theo doi ton kho nguyen lieu de phuc vu van hanh bep
- Xem lich su xu ly don da hoan thanh
- Quan ly thong tin tai khoan nhan vien bep

Chuc nang nay cho thay de tai da vuot qua muc dat mon co ban, tien toi bai toan van hanh thuc te trong nha hang.

### 5.3. Chuc nang danh cho thu ngan

Qua `CashierController.cs`, he thong da co mot khu vuc thu ngan tuong doi day du:

- Xem toan bo ban va don dang hoat dong theo chi nhanh
- Theo doi danh sach mon cua tung don
- Quet/gan khach hang vao don qua so dien thoai
- Xu ly giam gia truc tiep
- Cho phep su dung diem thuong toi da 10% gia tri hoa don
- Cong lai diem thuong sau thanh toan
- Tao hoa don `Bills`
- Ho tro thanh toan tien mat va tinh tien thua
- Ket thuc don va dua ban ve trang thai `AVAILABLE`
- Xem lich su bill, doanh thu trong ngay
- Cap nhat ho so va doi mat khau cua thu ngan

Phan nay la bang chung ro rang cho viec de tai da duoc trien khai theo huong co tinh ung dung quan ly nghiep vu thuc te.

### 5.4. Chuc nang quan tri

Khu vuc `Admin` gom nhieu controller chuyen biet:

- `DashboardController`: thong ke tong nhan vien, chi nhanh, don trong ngay, doanh thu
- `EmployeesController`: quan ly nhan vien, vai tro, chi nhanh, khoa/vo hieu hoa nhan vien
- `DishesController`: quan ly mon an, upload hinh, loc theo danh muc, phan trang
- `CategoriesController`: quan ly danh muc mon
- `IngredientsController`: quan ly nguyen lieu
- `CustomersController`: quan ly khach hang
- `ReportsController`: bao cao doanh thu va mon ban chay
- `SettingsController`: cap nhat thong tin tai khoan admin
- `TablesQRController`/`Tables`: quan ly ban va ma QR

Nhin tu mat bang chuc nang, de tai da hinh thanh mot he thong quan ly nha hang da vai tro, da chi nhanh, co bao cao, co phan van hanh noi bo va co giao dien cho khach hang.

## 6. Co so du lieu va mo hinh nghiep vu

File `sqlchuan.sql` cho thay co so du lieu duoc xay dung kha ky:

- Nhom cau hinh co so: `Restaurants`, `Branches`, `DiningTables`, `TableStatus`
- Nhom thuc don: `Categories`, `Dishes`, `Menus`, `MenuCategory`, `CategoryDish`
- Nhom don hang: `Orders`, `OrderItems`, `OrderStatus`
- Nhom thanh toan: `Bills`, `Payments`, `PaymentMethod`, `PaymentStatus`
- Nhom khach hang: `Customers`, `LoyaltyCards`, `PasswordResetTokens`
- Nhom nhan vien: `Employees`, `EmployeeRoles`
- Nhom bep va nguyen lieu: `Ingredients`, `DishIngredients`, `OrderItemIngredients`
- Nhom bao cao: `Reports` va cac view tong hop

He thong cung da khoi tao cac trang thai nghiep vu ro rang:

- Trang thai don hang: `PENDING`, `CONFIRMED`, `PREPARING`, `READY`, `SERVING`, `COMPLETED`, `CANCELLED`
- Trang thai ban: `AVAILABLE`, `OCCUPIED`, `RESERVED`
- Vai tro nhan vien: `ADMIN`, `MANAGER`, `CASHIER`, `WAITER`, `CHEF`, `KITCHEN_STAFF`

Du lieu mau trong SQL cho thay du an duoc xay dung huong toi mo hinh nha hang co nhieu chi nhanh tai TP.HCM, co menu mon Viet, do uong, mon trang mieng va co nhan su phan bo theo chi nhanh.

## 7. Qua trinh xay dung de tai va thuc hien

Do khong co lich su commit Git di kem, qua trinh duoc suy luan tu moc thoi gian file SQL, ma nguon va tai lieu ke hoach hien co. Co the chia thanh cac giai doan chinh sau:

### Giai doan 1: Xay dung nen tang du lieu va mo hinh nghiep vu

Can cu vao `sqlchuan.sql`, nhieu du lieu goc mang moc `16/11/2025`. Day co the xem la giai doan dat nen mong:

- Dinh nghia cac bang du lieu co ban
- Tao vai tro nhan vien, trang thai don, trang thai ban
- Khoi tao chi nhanh, nhan vien, mon an, menu, the thanh vien
- Xay dung cac view tong hop phuc vu bao cao va truy van nhanh

Day la buoc quan trong nhat vi quyet dinh toan bo mo hinh nghiep vu cua de tai.

### Giai doan 2: Hoan thien cau truc web MVC va khu vuc quan tri

Nhom file nhu `DashboardController.cs`, `OrderController.cs`, `SelfRestaurant.sln` va mot so view co moc `30/11/2025`. Giai doan nay co the hieu la:

- Dung khung du an ASP.NET MVC
- Cau hinh route, area, view, layout
- Tao cac trang tong quan va giao dien co ban
- Tich hop ket noi CSDL vao he thong web

No danh dau viec chuyen tu thiet ke CSDL sang xay dung he thong phan mem co giao dien.

### Giai doan 3: Phat trien module nhan vien va bao mat dang nhap

Ngay `02/12/2025`, cac file lien quan den `Staff/Account` va `CashierController` duoc cap nhat manh. Giai doan nay kha nang cao gom:

- Dang nhap nhan vien bang `FormsAuthentication`
- Phan quyen theo role
- Khoi phuc mat khau nhan vien qua email
- Hoan thien dashboard thu ngan
- Dua nghiep vu thanh toan, bill, diem thuong vao he thong

Dieu nay cho thay de tai da bat dau chuyen tu san pham demo sang san pham co quy trinh van hanh ro rang.

### Giai doan 4: Hoan thien luong khach hang, menu, bep va du lieu thuc don

Ngay `03/12/2025` la moc cap nhat dam dac nhat:

- `CustomerController.cs` cap nhat `00:44`
- `MenuController.cs` cap nhat `01:09`
- `ChefController.cs` cap nhat `01:56`
- `DishesController.cs` cap nhat `01:55`
- `EmployeesController.cs` cap nhat `02:25`
- `sqlchuan.sql` cap nhat `14:10`
- View `Menu/Index.cshtml` cap nhat `13:28`
- View `Cashier/Index.cshtml` cap nhat `13:43`

Day co the xem la giai doan tong hoan thien san pham, trong do nhom thuc hien:

- Bo sung dang ky, dang nhap, dashboard khach hang
- Hoan thien luong chon ban, quet QR, menu theo ngay
- Bo sung xu ly mon chay, mon dac biet, upload hinh mon an
- Hoan thien thao tac cua bep va thu ngan
- Cap nhat lai script CSDL de dong bo voi he thong

### Giai doan 5: Theo doi, bao cao va danh gia hien trang

Den `22/03/2026`, file ke hoach `Project.mpp` van con duoc cap nhat, cho thay de tai van duoc theo doi quan ly tien do. Tuy nhien, trong workspace hien tai khong thay cac file code co moc cap nhat moi hon thang `12/2025`. Vi vay co the nhan dinh:

- Phan lap trinh cot loi cua de tai da dat muc hoan thien tu cuoi thang 11 den dau thang 12/2025
- Den ngay `22/03/2026`, cong viec co the tap trung vao tong hop, bao cao, chinh sua tai lieu, kiem thu hoac chuan bi nghiem thu

## 8. Danh gia ket qua dat duoc

Qua doc ma nguon, de tai da dat duoc nhieu ket qua tich cuc:

- Xay dung duoc he thong web co cau truc ro rang, tach phan quyen tot
- Bao phu ca 3 doi tuong su dung: khach hang, nhan vien, quan tri
- Co mo hinh CSDL kha day du cho bai toan nha hang
- Ho tro da chi nhanh, ban an, menu theo ngay, quy trinh bep, thu ngan va bao cao
- Da tich hop email khoi phuc mat khau
- Da co nghiep vu diem thuong va bill
- Da co giao dien va du lieu mau de demo he thong

Neu xet trong boi canh de tai hoc phan hoac do an, day la mot san pham co pham vi chuc nang rong va co tinh thuc te cao.

## 9. Han che va van de can neu trong bao cao

De bao cao trung thuc va chat luong hon, can ghi ro mot so diem han che quan sat duoc tu ma nguon:

- Mat khau khach hang va nhan vien dang duoc so sanh truc tiep, chua bam hash
- Thong tin nhay cam trong `Web.config` dang de dang ro nhu SMTP, OAuth, VNPay
- Chua thay bo test tu dong cho controller va nghiep vu
- Co mot so dau hieu chua dong bo hoan toan giua model thu cong, EDMX va script SQL
- Mot so file co loi ma hoa ky tu tieng Viet
- Chua thay quy trinh CI/CD hoac logging tap trung

Phan nay nen dua vao muc "han che" va "huong phat trien" de bao cao thuyet phuc hon.

## 10. Huong phat trien de xuat

Neu tiep tuc phat trien de tai, nen uu tien:

- Bam hash mat khau bang `BCrypt` hoac co che tuong duong
- Dua secret ra khoi `Web.config`, su dung bien moi truong
- Tach service cho order, payment, loyalty de de test va bao tri
- Bo sung test nghiep vu quan trong
- Tich hop thanh toan online hoan chinh va xac nhan giao dich
- Bo sung module waiter/manager con thieu trong giao dien
- Toi uu giao dien mobile cho thao tac tai ban
- Them nhat ky thao tac va thong ke theo thoi gian thuc

## 11. Ket luan

Tinh den ngay `22/03/2026`, de tai `Self Restaurant` da duoc xay dung den muc mot he thong quan ly nha hang tu phuc vu co du cac thanh phan chinh: quan ly chi nhanh, ban, menu, khach hang, nhan vien, bep, thu ngan, hoa don va bao cao. Qua ma nguon hien co, co the ket luan de tai da vuot qua muc mo phong co ban va da hinh thanh mot san pham co nghiep vu tuong doi day du, co kha nang demo va bao cao tot trong boi canh hoc tap hoac nghien cuu ung dung.

Ve mat tien do, giai doan phat trien cot loi nhieu kha nang tap trung trong khoang `16/11/2025` den `03/12/2025`; den `22/03/2026`, he thong dang o trang thai tong hop, danh gia va hoan thien tai lieu. Neu duoc chinh sua them cac diem ve bao mat, kiem thu va trien khai, de tai co the nang cap thanh mot san pham thuc te on dinh hon.
