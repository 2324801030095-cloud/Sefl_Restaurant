using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using System.Web.Script.Serialization;
using SelfRestaurant.Controllers;
using SelfRestaurant.Models;

namespace SelfRestaurant.Areas.Staff.Controllers
{
    [Authorize]
    public class ChefController : BaseController
    {
        private RESTAURANTEntities db = new RESTAURANTEntities();

        // GET: Chef
        public ActionResult Index()
        {
            // Chỉ cho phép CHEF, KITCHEN_STAFF, MANAGER, ADMIN
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                TempData["ErrorMessage"] = "Bạn không có quyền truy cập trang Bếp.";
                return AccessDenied();
            }

            var model = BuildDashboardViewModel();

            // Chuẩn bị JSON cho View (dùng trong script ở Chef/Index)
            var allOrders = model.PendingOrders
                .Concat(model.PreparingOrders)
                .Concat(model.ReadyOrders);

            var flatOrders = allOrders
                .SelectMany(o => o.Items.Select(i => new
                {
                    id = i.ItemID,
                    orderId = o.OrderID,
                    orderCode = o.OrderCode,
                    table = o.TableName,
                    dish = i.DishName,
                    quantity = i.Quantity,
                    status = (o.StatusCode == "PENDING" || o.StatusCode == "CONFIRMED") ? "pending"
                            : (o.StatusCode == "PREPARING") ? "preparing"
                            : (o.StatusCode == "READY" || o.StatusCode == "SERVING") ? "ready"
                            : "completed",
                    time = o.OrderTime.ToString("HH:mm"),
                    note = i.Note ?? string.Empty
                }))
                .ToList();

            var todayMenuItems = model.TodayMenu != null
                ? model.TodayMenu.Dishes
                    .Select(d => new
                    {
                        id = d.DishID,
                        name = d.Name,
                        price = d.Price,
                        unit = d.Unit,
                        categoryId = d.CategoryID,
                        categoryName = d.CategoryName,
                        available = d.Available,
                        image = d.Image ?? string.Empty,
                        description = d.Description ?? string.Empty,
                        isVegetarian = d.IsVegetarian,
                        isDailySpecial = d.IsDailySpecial
                    })
                    .Cast<object>()
                    .ToList()
                : new List<object>();

            var ingredients = db.Ingredients
                .Where(i => i.IsActive)
                .OrderBy(i => i.Name)
                .Select(i => new
                {
                    id = i.IngredientID,
                    name = i.Name,
                    unit = i.Unit,
                    stock = i.CurrentStock,
                    reorderLevel = i.ReorderLevel
                })
                .ToList();

            var serializer = new JavaScriptSerializer();
            ViewBag.ChefOrdersJson = serializer.Serialize(flatOrders);
            ViewBag.ChefMenuJson = serializer.Serialize(todayMenuItems);
            ViewBag.ChefIngredientsJson = serializer.Serialize(ingredients);

            ViewBag.EmployeeName = CurrentEmployeeName;
            ViewBag.RoleName = Session["RoleName"];
            ViewBag.BranchName = Session["BranchName"];

            return View(model);
        }

        // GET: Staff/Chef/History
        public ActionResult History()
        {
            // Chỉ cho phép CHEF, KITCHEN_STAFF, MANAGER, ADMIN
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                TempData["ErrorMessage"] = "Bạn không có quyền truy cập trang Bếp.";
                return AccessDenied();
            }

            ViewBag.EmployeeName = CurrentEmployeeName;
            ViewBag.RoleName = Session["RoleName"];
            ViewBag.BranchName = Session["BranchName"];

            var model = BuildDashboardViewModel();
            return View(model);
        }

        /// <summary>
        /// Xác nhận cập nhật trạng thái đơn (PENDING/CONFIRMED/PREPARING/READY/COMPLETED,...)
        /// </summary>
        [HttpPost]
        public JsonResult UpdateOrderStatus(int orderId, string statusCode)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            if (string.IsNullOrWhiteSpace(statusCode))
            {
                return Json(new { success = false, message = "Mã trạng thái không hợp lệ." });
            }

            try
            {
                var order = db.Orders
                    .Include(o => o.OrderStatus)
                    .FirstOrDefault(o => o.OrderID == orderId && o.IsActive == true);

                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                }

                var newStatus = db.OrderStatus.FirstOrDefault(s => s.StatusCode == statusCode);
                if (newStatus == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy trạng thái cần cập nhật." });
                }

                order.StatusID = newStatus.StatusID;

                // Nếu đơn đã sẵn sàng hoặc hoàn thành thì ghi nhận thời gian hoàn thành
                if (statusCode == "READY" || statusCode == "COMPLETED")
                {
                    order.CompletedTime = DateTime.Now;
                }

                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Cập nhật trạng thái đơn hàng thành công.",
                    statusCode = newStatus.StatusCode,
                    statusName = newStatus.StatusName
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Hủy đơn hàng từ bếp, yêu cầu nhập lý do.
        /// Chỉ cho phép hủy các đơn chưa hoàn thành/thanh toán.
        /// </summary>
        [HttpPost]
        public JsonResult CancelOrder(int orderId, string reason)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                return Json(new { success = false, message = "Vui lòng nhập lý do hủy đơn." });
            }

            reason = reason.Trim();
            if (reason.Length > 500)
            {
                reason = reason.Substring(0, 500);
            }

            try
            {
                var order = db.Orders
                    .Include(o => o.OrderStatus)
                    .FirstOrDefault(o => o.OrderID == orderId && o.IsActive == true);

                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                }

                var currentCode = order.OrderStatus != null ? order.OrderStatus.StatusCode : null;
                var cancellableStatuses = new[] { "PENDING", "CONFIRMED", "PREPARING", "READY", "SERVING" };

                if (string.IsNullOrEmpty(currentCode) || !cancellableStatuses.Contains(currentCode))
                {
                    return Json(new { success = false, message = "Chỉ có thể hủy các đơn chưa hoàn thành hoặc chưa thanh toán." });
                }

                var cancelStatus = db.OrderStatus.FirstOrDefault(s => s.StatusCode == "CANCELLED");
                if (cancelStatus == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy trạng thái hủy đơn trong hệ thống." });
                }

                order.StatusID = cancelStatus.StatusID;
                order.CompletedTime = DateTime.Now;

                var cancelNotePrefix = "[Bếp hủy đơn] " + reason;
                if (string.IsNullOrWhiteSpace(order.Note))
                {
                    order.Note = cancelNotePrefix;
                }
                else
                {
                    order.Note = order.Note + " | " + cancelNotePrefix;
                }

                db.SaveChanges();

                return Json(new { success = true, message = "Đã hủy đơn hàng." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Thêm món ăn mới vào hệ thống và menu hiện tại của chi nhánh.
        /// </summary>
        [HttpPost]
        public JsonResult AddDish(string name,
                                  string price, // nhận dạng chuỗi để tự kiểm tra định dạng
                                  string unit,
                                  int categoryId,
                                  string description,
                                  bool available = true,
                                  bool isVegetarian = false,
                                  bool isDailySpecial = false,
                                  string image = null)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            try
            {
                // ===== VALIDATION =====
                if (string.IsNullOrWhiteSpace(name))
                {
                    return Json(new { success = false, message = "Vui lòng nhập tên món ăn." });
                }

                if (string.IsNullOrWhiteSpace(price))
                {
                    return Json(new { success = false, message = "Vui lòng nhập giá món ăn." });
                }

                decimal parsedPrice;
                if (!decimal.TryParse(
                        price.Replace(",", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator)
                             .Replace(".", System.Globalization.CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator),
                        System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out parsedPrice) || parsedPrice <= 0)
                {
                    return Json(new { success = false, message = "Giá món ăn phải là số lớn hơn 0 và không được chứa chữ." });
                }

                if (string.IsNullOrWhiteSpace(unit))
                {
                    return Json(new { success = false, message = "Vui lòng nhập đơn vị (ví dụ: Dĩa, Tô...). " });
                }

                if (categoryId <= 0 || !db.Categories.Any(c => c.CategoryID == categoryId && c.IsActive == true))
                {
                    return Json(new { success = false, message = "Danh mục món ăn không hợp lệ." });
                }

                if (CurrentBranchId == null)
                {
                    return Json(new { success = false, message = "Không xác định được chi nhánh hiện tại." });
                }

                // Không cho trùng tên món (đang hoạt động)
                var existingDishByName = db.Dishes
                    .FirstOrDefault(d => d.IsActive == true && d.Name.Trim().ToLower() == name.Trim().ToLower());
                if (existingDishByName != null)
                {
                    return Json(new { success = false, message = "Tên món ăn đã tồn tại. Vui lòng chọn tên khác." });
                }

                // Xử lý ảnh base64 (nếu có)
                string imagePath = null;
                if (!string.IsNullOrWhiteSpace(image) && image.StartsWith("data:image", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = image.Split(',');
                    if (parts.Length == 2)
                    {
                        var header = parts[0];
                        var dataPart = parts[1];
                        string ext = ".jpg";
                        if (header.Contains("jpeg")) ext = ".jpg";
                        else if (header.Contains("png")) ext = ".png";
                        else if (header.Contains("gif")) ext = ".gif";
                        else if (header.Contains("webp")) ext = ".webp";
                        else
                        {
                            return Json(new { success = false, message = "Định dạng hình ảnh không hợp lệ. Vui lòng chọn file jpg, png, gif hoặc webp." });
                        }

                        var bytes = Convert.FromBase64String(dataPart);
                        var fileName = "dish_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ext;
                        var relativePath = "~/Images/" + fileName;
                        var physicalPath = System.Web.Hosting.HostingEnvironment.MapPath(relativePath);
                        System.IO.File.WriteAllBytes(physicalPath, bytes);
                        imagePath = System.Web.VirtualPathUtility.ToAbsolute(relativePath);
                    }
                }

                // Tạo món ăn mới
                var dish = new Dishes
                {
                    Name = name.Trim(),
                    Price = parsedPrice,
                    Unit = unit.Trim(),
                    CategoryID = categoryId,
                    Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                    Available = available,
                    IsVegetarian = isVegetarian,
                    IsDailySpecial = isDailySpecial,
                    IsActive = true,
                    Image = imagePath,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                db.Dishes.Add(dish);
                db.SaveChanges();

                // Đảm bảo có menu hôm nay cho chi nhánh hiện tại
                var today = DateTime.Today;
                int branchId = CurrentBranchId.Value;

                var menu = db.Menus
                    .Where(m => m.BranchID == branchId && m.IsActive == true)
                    .OrderByDescending(m => m.Date)
                    .FirstOrDefault();

                if (menu == null || (menu.Date.HasValue && menu.Date.Value.Date != today.Date))
                {
                    menu = CreateDailyMenu(branchId, db.Branches.Find(branchId)?.Name ?? "Chi nhánh", today);
                }

                if (menu == null)
                {
                    return Json(new { success = false, message = "Không thể tạo/khởi tạo menu cho hôm nay." });
                }

                // Tìm hoặc tạo MenuCategory cho Category này
                var menuCategory = db.MenuCategory
                    .Include(mc => mc.Categories)
                    .FirstOrDefault(mc => mc.MenuID == menu.MenuID && mc.CategoryID == categoryId);

                if (menuCategory == null)
                {
                    menuCategory = new MenuCategory
                    {
                        MenuID = menu.MenuID,
                        CategoryID = categoryId,
                        IsActive = true,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };
                    db.MenuCategory.Add(menuCategory);
                    db.SaveChanges();
                }

                // Xác định thứ tự hiển thị
                int displayOrder = 1;
                var existingDishes = db.CategoryDish
                    .Where(cd => cd.MenuCategoryID == menuCategory.MenuCategoryID)
                    .ToList();
                if (existingDishes.Any())
                {
                    displayOrder = (existingDishes.Max(cd => cd.DisplayOrder) ?? 0) + 1;
                }

                // Thêm liên kết CategoryDish cho menu hôm nay
                var categoryDish = new CategoryDish
                {
                    MenuCategoryID = menuCategory.MenuCategoryID,
                    DishID = dish.DishID,
                    DisplayOrder = displayOrder,
                    IsAvailable = available,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                db.CategoryDish.Add(categoryDish);
                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Đã thêm món mới vào menu hôm nay.",
                    dish = new
                    {
                        dishId = dish.DishID,
                        name = dish.Name,
                        price = dish.Price,
                        unit = dish.Unit,
                        categoryId = dish.CategoryID,
                        description = dish.Description,
                        available = dish.Available,
                        isVegetarian = dish.IsVegetarian,
                        isDailySpecial = dish.IsDailySpecial,
                        image = dish.Image
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Sửa thông tin món ăn (tên, giá, đơn vị, mô tả, cờ chay/đặc biệt).
        /// </summary>
        [HttpPost]
        public JsonResult EditDish(int dishId,
                                   string name,
                                   string price,
                                   string unit,
                                   string description,
                                   bool isVegetarian = false,
                                   bool isDailySpecial = false,
                                   string image = null)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            try
            {
                var dish = db.Dishes.FirstOrDefault(d => d.DishID == dishId);
                if (dish == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy món ăn." });
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    return Json(new { success = false, message = "Vui lòng nhập tên món ăn." });
                }

                if (string.IsNullOrWhiteSpace(price))
                {
                    return Json(new { success = false, message = "Vui lòng nhập giá món ăn." });
                }

                decimal parsedPrice;
                if (!decimal.TryParse(
                        price.Replace(",", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator)
                             .Replace(".", System.Globalization.CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator),
                        System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out parsedPrice) || parsedPrice <= 0)
                {
                    return Json(new { success = false, message = "Giá món ăn phải là số lớn hơn 0 và không được chứa chữ." });
                }

                if (string.IsNullOrWhiteSpace(unit))
                {
                    return Json(new { success = false, message = "Vui lòng nhập đơn vị (ví dụ: Dĩa, Tô...). " });
                }

                // Không cho trùng tên với món khác đang hoạt động
                var exists = db.Dishes.Any(d =>
                    d.DishID != dishId &&
                    d.IsActive == true &&
                    d.Name.Trim().ToLower() == name.Trim().ToLower());
                if (exists)
                {
                    return Json(new { success = false, message = "Tên món ăn đã tồn tại. Vui lòng chọn tên khác." });
                }

                // Xử lý ảnh nếu có hình mới
                if (!string.IsNullOrWhiteSpace(image) && image.StartsWith("data:image", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = image.Split(',');
                    if (parts.Length == 2)
                    {
                        var header = parts[0];
                        var dataPart = parts[1];
                        string ext = ".jpg";
                        if (header.Contains("jpeg")) ext = ".jpg";
                        else if (header.Contains("png")) ext = ".png";
                        else if (header.Contains("gif")) ext = ".gif";
                        else if (header.Contains("webp")) ext = ".webp";
                        else
                        {
                            return Json(new { success = false, message = "Định dạng hình ảnh không hợp lệ. Vui lòng chọn file jpg, png, gif hoặc webp." });
                        }

                        var bytes = Convert.FromBase64String(dataPart);
                        var fileName = "dish_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ext;
                        var relativePath = "~/Images/" + fileName;
                        var physicalPath = System.Web.Hosting.HostingEnvironment.MapPath(relativePath);
                        System.IO.File.WriteAllBytes(physicalPath, bytes);
                        var imagePath = System.Web.VirtualPathUtility.ToAbsolute(relativePath);
                        dish.Image = imagePath;
                    }
                }

                dish.Name = name.Trim();
                dish.Price = parsedPrice;
                dish.Unit = unit.Trim();
                dish.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
                dish.IsVegetarian = isVegetarian;
                dish.IsDailySpecial = isDailySpecial;
                dish.UpdatedAt = DateTime.Now;

                db.SaveChanges();

                return Json(new { success = true, message = "Đã cập nhật thông tin món ăn." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Lấy danh sách thành phần của một món ăn (Chef xem).
        /// </summary>
        [HttpGet]
        public JsonResult GetDishIngredients(int dishId)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." }, JsonRequestBehavior.AllowGet);
            }

            var items = db.DishIngredients
                .Where(di => di.DishID == dishId)
                .Select(di => new
                {
                    id = di.DishIngredientID,
                    ingredientId = di.IngredientID,
                    ingredientName = di.Ingredients.Name,
                    unit = di.Ingredients.Unit,
                    quantity = di.QuantityPerDish
                })
                .OrderBy(x => x.ingredientName)
                .ToList();

            return Json(new { success = true, items }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// Thêm hoặc cập nhật thành phần cho món ăn.
        /// </summary>
        [HttpPost]
        public JsonResult AddDishIngredient(int dishId, int ingredientId, string quantityPerDish)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            if (dishId <= 0 || ingredientId <= 0)
            {
                return Json(new { success = false, message = "Món ăn hoặc nguyên liệu không hợp lệ." });
            }

            if (string.IsNullOrWhiteSpace(quantityPerDish))
            {
                return Json(new { success = false, message = "Số lượng mỗi phần phải lớn hơn 0." });
            }

            // Tự parse chuỗi số để tránh lỗi culture / binding
            decimal parsedQuantity;
            var raw = quantityPerDish.Trim();
            if (!decimal.TryParse(
                    raw.Replace(",", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator)
                       .Replace(".", System.Globalization.CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator),
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out parsedQuantity) || parsedQuantity <= 0)
            {
                return Json(new { success = false, message = "Số lượng mỗi phần phải là số lớn hơn 0." });
            }

            try
            {
                var dish = db.Dishes.Find(dishId);
                if (dish == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy món ăn." });
                }

                var ingredient = db.Ingredients.Find(ingredientId);
                if (ingredient == null || !ingredient.IsActive)
                {
                    return Json(new { success = false, message = "Không tìm thấy nguyên liệu hoặc đã ngưng sử dụng." });
                }

                var existing = db.DishIngredients
                    .FirstOrDefault(di => di.DishID == dishId && di.IngredientID == ingredientId);

                if (existing == null)
                {
                    existing = new DishIngredients
                    {
                        DishID = dishId,
                        IngredientID = ingredientId,
                        QuantityPerDish = parsedQuantity
                    };
                    db.DishIngredients.Add(existing);
                }
                else
                {
                    existing.QuantityPerDish = parsedQuantity;
                }

                db.SaveChanges();
                return Json(new { success = true, message = "Đã lưu thành phần món ăn." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Xóa thành phần khỏi món ăn.
        /// </summary>
        [HttpPost]
        public JsonResult RemoveDishIngredient(int id)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            try
            {
                var item = db.DishIngredients.Find(id);
                if (item == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy thành phần." });
                }

                db.DishIngredients.Remove(item);
                db.SaveChanges();

                return Json(new { success = true, message = "Đã xóa thành phần khỏi món ăn." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Lấy thành phần đang áp dụng cho một món trong đơn (OrderItem).
        /// Nếu có cấu hình riêng trong OrderItemIngredients thì dùng, ngược lại dùng công thức gốc DishIngredients.
        /// </summary>
        [HttpGet]
        public JsonResult GetOrderItemIngredients(int orderItemId)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." }, JsonRequestBehavior.AllowGet);
            }

            try
            {
                var orderItem = db.OrderItems
                    .Include(oi => oi.Dishes)
                    .Include(oi => oi.Orders.DiningTables.Branches)
                    .FirstOrDefault(oi => oi.ItemID == orderItemId);

                if (orderItem == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy món trong đơn." }, JsonRequestBehavior.AllowGet);
                }

                // Nếu có chi nhánh hiện tại thì chỉ cho phép xem/sửa đơn trong chi nhánh đó
                if (CurrentBranchId.HasValue &&
                    (orderItem.Orders == null ||
                     orderItem.Orders.DiningTables == null ||
                     orderItem.Orders.DiningTables.Branches == null ||
                     orderItem.Orders.DiningTables.Branches.BranchID != CurrentBranchId.Value))
                {
                    return Json(new { success = false, message = "Đơn hàng không thuộc chi nhánh hiện tại." }, JsonRequestBehavior.AllowGet);
                }

                // Kiểm tra đã có cấu hình riêng chưa
                var overrides = db.OrderItemIngredients
                    .Include(oii => oii.Ingredients)
                    .Where(oii => oii.OrderItemID == orderItemId)
                    .ToList();

                bool fromOverride = overrides.Any();
                var items = new List<object>();

                if (fromOverride)
                {
                    items = overrides
                        .Select(oii => new
                        {
                            ingredientId = oii.IngredientID,
                            ingredientName = oii.Ingredients != null ? oii.Ingredients.Name : "",
                            unit = oii.Ingredients != null ? oii.Ingredients.Unit : "",
                            quantity = oii.Quantity,
                            isRemoved = oii.IsRemoved
                        })
                        .ToList<object>();
                }
                else
                {
                    // Lấy công thức gốc từ DishIngredients
                    var baseIngredients = db.DishIngredients
                        .Include(di => di.Ingredients)
                        .Where(di => di.DishID == orderItem.DishID)
                        .ToList();

                    items = baseIngredients
                        .Select(di => new
                        {
                            ingredientId = di.IngredientID,
                            ingredientName = di.Ingredients != null ? di.Ingredients.Name : "",
                            unit = di.Ingredients != null ? di.Ingredients.Unit : "",
                            quantity = di.QuantityPerDish,
                            isRemoved = false
                        })
                        .ToList<object>();
                }

                return Json(new
                {
                    success = true,
                    dishName = orderItem.Dishes != null ? orderItem.Dishes.Name : "",
                    fromOverride = fromOverride,
                    items
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// Lưu cấu hình thành phần riêng cho một món trong đơn (OrderItem).
        /// Không thay đổi công thức gốc của món.
        /// </summary>
        [HttpPost]
        public JsonResult SaveOrderItemIngredients(int orderItemId, string itemsJson)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            if (orderItemId <= 0)
            {
                return Json(new { success = false, message = "Món trong đơn không hợp lệ." });
            }

            if (string.IsNullOrWhiteSpace(itemsJson))
            {
                return Json(new { success = false, message = "Danh sách thành phần không hợp lệ." });
            }

            try
            {
                var orderItem = db.OrderItems
                    .Include(oi => oi.Orders.DiningTables.Branches)
                    .FirstOrDefault(oi => oi.ItemID == orderItemId);

                if (orderItem == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy món trong đơn." });
                }

                if (CurrentBranchId.HasValue &&
                    (orderItem.Orders == null ||
                     orderItem.Orders.DiningTables == null ||
                     orderItem.Orders.DiningTables.Branches == null ||
                     orderItem.Orders.DiningTables.Branches.BranchID != CurrentBranchId.Value))
                {
                    return Json(new { success = false, message = "Đơn hàng không thuộc chi nhánh hiện tại." });
                }

                // Parse JSON danh sách thành phần
                List<OrderItemIngredientDto> items;
                try
                {
                    items = Newtonsoft.Json.JsonConvert.DeserializeObject<List<OrderItemIngredientDto>>(itemsJson);
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Dữ liệu thành phần không hợp lệ: " + ex.Message });
                }

                if (items == null || items.Count == 0)
                {
                    return Json(new { success = false, message = "Danh sách thành phần không được rỗng." });
                }

                // Xóa cấu hình cũ
                var existing = db.OrderItemIngredients.Where(oii => oii.OrderItemID == orderItemId).ToList();
                foreach (var oii in existing)
                {
                    db.OrderItemIngredients.Remove(oii);
                }

                // Thêm cấu hình mới
                foreach (var dto in items)
                {
                    if (dto.IngredientId <= 0) continue;

                    if (dto.Quantity < 0)
                    {
                        return Json(new { success = false, message = "Số lượng thành phần phải >= 0." });
                    }

                    var entity = new OrderItemIngredients
                    {
                        OrderItemID = orderItemId,
                        IngredientID = dto.IngredientId,
                        Quantity = dto.Quantity,
                        IsRemoved = dto.IsRemoved,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };
                    db.OrderItemIngredients.Add(entity);
                }

                db.SaveChanges();
                return Json(new { success = true, message = "Đã lưu thành phần riêng cho đơn này." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Tạm ngưng bán món ăn: cập nhật trạng thái không còn phục vụ cho khách.
        /// </summary>
        [HttpPost]
        public JsonResult HideDish(int dishId)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            try
            {
                var dish = db.Dishes.FirstOrDefault(d => d.DishID == dishId);
                if (dish == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy món ăn." });
                }

                // Đánh dấu món ăn tạm ngưng bán
                dish.Available = false;
                dish.IsActive = true;
                dish.UpdatedAt = DateTime.Now;

                // Ẩn khỏi tất cả menu hiện có (khách không order thêm được)
                var categoryDishes = db.CategoryDish.Where(cd => cd.DishID == dishId).ToList();
                foreach (var cd in categoryDishes)
                {
                    cd.IsAvailable = false;
                    cd.UpdatedAt = DateTime.Now;
                }

                db.SaveChanges();

                return Json(new { success = true, message = "Đã tạm ngưng bán món ăn." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Bán lại món ăn: cho phép khách hàng order món trở lại.
        /// </summary>
        [HttpPost]
        public JsonResult ShowDish(int dishId)
        {
            if (!HasRole("CHEF", "KITCHEN_STAFF", "MANAGER", "ADMIN"))
            {
                return Json(new { success = false, message = "Không có quyền thực hiện thao tác này." });
            }

            try
            {
                var dish = db.Dishes.FirstOrDefault(d => d.DishID == dishId);
                if (dish == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy món ăn." });
                }

                dish.Available = true;
                dish.IsActive = true;
                dish.UpdatedAt = DateTime.Now;

                var categoryDishes = db.CategoryDish.Where(cd => cd.DishID == dishId).ToList();
                foreach (var cd in categoryDishes)
                {
                    cd.IsAvailable = true;
                    cd.UpdatedAt = DateTime.Now;
                }

                db.SaveChanges();

                return Json(new { success = true, message = "Đã mở bán lại món ăn." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // POST: Staff/Chef/UpdateAccount
        [HttpPost]
        public JsonResult UpdateAccount(ChefAccountViewModel model)
        {
            try
            {
                if (!CurrentEmployeeId.HasValue)
                {
                    return Json(new { success = false, message = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại." });
                }

                var employee = db.Employees.Find(CurrentEmployeeId.Value);
                if (employee == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tài khoản nhân viên." });
                }

                if (string.IsNullOrWhiteSpace(model.Name) ||
                    string.IsNullOrWhiteSpace(model.Email) ||
                    string.IsNullOrWhiteSpace(model.Phone))
                {
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ họ tên, email và số điện thoại." });
                }

                employee.Name = model.Name.Trim();
                employee.Email = model.Email.Trim();
                employee.Phone = model.Phone.Trim();
                employee.UpdatedAt = DateTime.Now;

                db.SaveChanges();

                // Cập nhật lại Session hiển thị tên
                Session["EmployeeName"] = employee.Name;

                return Json(new { success = true, message = "Cập nhật thông tin tài khoản thành công." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // POST: Staff/Chef/ChangePassword
        [HttpPost]
        public JsonResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            try
            {
                if (!CurrentEmployeeId.HasValue)
                {
                    return Json(new { success = false, message = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại." });
                }

                if (string.IsNullOrWhiteSpace(currentPassword) ||
                    string.IsNullOrWhiteSpace(newPassword) ||
                    string.IsNullOrWhiteSpace(confirmPassword))
                {
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ thông tin mật khẩu." });
                }

                if (newPassword.Length < 6)
                {
                    return Json(new { success = false, message = "Mật khẩu mới phải có ít nhất 6 ký tự." });
                }

                if (newPassword != confirmPassword)
                {
                    return Json(new { success = false, message = "Mật khẩu mới và xác nhận không khớp." });
                }

                var employee = db.Employees.Find(CurrentEmployeeId.Value);
                if (employee == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy tài khoản nhân viên." });
                }

                if (employee.Password != currentPassword)
                {
                    return Json(new { success = false, message = "Mật khẩu hiện tại không đúng." });
                }

                employee.Password = newPassword;
                employee.UpdatedAt = DateTime.Now;
                db.SaveChanges();

                return Json(new { success = true, message = "Đổi mật khẩu thành công." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        /// <summary>
        /// Xây dựng ViewModel dashboard cho Chef.
        /// </summary>
        private ChefDashboardViewModel BuildDashboardViewModel()
        {
            var model = new ChefDashboardViewModel();

            int? branchId = CurrentBranchId;
            var today = DateTime.Today;

            // Lấy các đơn hàng đang hoạt động trong ngày
            var ordersQuery = db.Orders
                .Include(o => o.DiningTables.Branches)
                .Include(o => o.OrderStatus)
                .Include(o => o.OrderItems.Select(oi => oi.Dishes))
                .Where(o => o.IsActive == true && DbFunctions.TruncateTime(o.OrderTime) == today);

            if (branchId.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.DiningTables.Branches.BranchID == branchId.Value);
            }

            var orders = ordersQuery.ToList();

            var orderViewModels = new List<ChefOrderViewModel>();

            foreach (var order in orders)
            {
                var orderVm = new ChefOrderViewModel
                {
                    OrderID = order.OrderID,
                    OrderCode = order.OrderCode,
                    OrderTime = order.OrderTime,
                    TableName = order.DiningTables != null ? order.DiningTables.QRCode : "N/A",
                    TableSeats = order.DiningTables != null ? order.DiningTables.NumberOfSeats : 0,
                    BranchName = order.DiningTables != null && order.DiningTables.Branches != null
                        ? order.DiningTables.Branches.Name
                        : string.Empty,
                    StatusCode = order.OrderStatus?.StatusCode,
                    StatusName = order.OrderStatus?.StatusName
                };

                foreach (var item in order.OrderItems)
                {
                    orderVm.Items.Add(new ChefOrderItemViewModel
                    {
                        ItemID = item.ItemID,
                        DishID = item.DishID,
                        DishName = item.Dishes?.Name,
                        Quantity = item.Quantity,
                        Unit = item.Dishes?.Unit,
                        Note = item.Note,
                        IsVegetarian = item.Dishes?.IsVegetarian ?? false,
                        CreatedAt = order.OrderTime
                    });
                }

                orderViewModels.Add(orderVm);
            }

            // Phân nhóm theo trạng thái
            model.PendingOrders = orderViewModels
                .Where(o => o.StatusCode == "PENDING" || o.StatusCode == "CONFIRMED")
                .ToList();

            model.PreparingOrders = orderViewModels
                .Where(o => o.StatusCode == "PREPARING")
                .ToList();

            model.ReadyOrders = orderViewModels
                .Where(o => o.StatusCode == "READY" || o.StatusCode == "SERVING")
                .ToList();

            model.PendingOrdersCount = model.PendingOrders.Count;
            model.PreparingOrdersCount = model.PreparingOrders.Count;
            model.ReadyOrdersCount = model.ReadyOrders.Count;

            // Lấy menu hôm nay
            if (branchId.HasValue)
            {
                var menu = db.Menus
                    .Include(m => m.Branches)
                    .Where(m => m.BranchID == branchId.Value && m.IsActive == true)
                    .OrderByDescending(m => m.Date)
                    .FirstOrDefault();

                if (menu != null)
                {
                    var menuVm = new ChefMenuViewModel
                    {
                        MenuID = menu.MenuID,
                        MenuName = menu.MenuName,
                        MenuDate = menu.Date ?? today,
                        BranchID = menu.BranchID,
                        BranchName = menu.Branches?.Name
                    };

                    var menuCategories = db.MenuCategory
                        .Include(mc => mc.Categories)
                        .Where(mc => mc.MenuID == menu.MenuID && mc.IsActive == true)
                        .ToList();

                    foreach (var mc in menuCategories)
                    {
                        var dishes = db.CategoryDish
                            .Include(cd => cd.Dishes)
                            .Where(cd => cd.MenuCategoryID == mc.MenuCategoryID)
                            .OrderBy(cd => cd.DisplayOrder)
                            .ToList();

                        foreach (var cd in dishes)
                        {
                            if (cd.Dishes == null) continue;

                            menuVm.Dishes.Add(new ChefDishViewModel
                            {
                                DishID = cd.Dishes.DishID,
                                Name = cd.Dishes.Name,
                                Price = cd.Dishes.Price,
                                Unit = cd.Dishes.Unit,
                                CategoryID = mc.CategoryID,
                                CategoryName = mc.Categories?.Name,
                                Image = cd.Dishes.Image,
                                Description = cd.Dishes.Description,
                                Available = cd.IsAvailable ?? true,
                                IsVegetarian = cd.Dishes.IsVegetarian ?? false,
                                IsDailySpecial = cd.Dishes.IsDailySpecial ?? false
                            });
                        }
                    }

                    model.TodayMenu = menuVm;
                }
            }

            // Lịch sử các đơn đã hoàn thành tại chi nhánh (gần đây)
            if (CurrentEmployeeId.HasValue)
            {
                int employeeId = CurrentEmployeeId.Value;

                var historyQuery = db.Orders
                    .Include(o => o.DiningTables.Branches)
                    .Include(o => o.OrderStatus)
                    .Include(o => o.OrderItems.Select(oi => oi.Dishes))
                    .Where(o => o.IsActive == true && o.CompletedTime != null);

                if (branchId.HasValue)
                {
                    historyQuery = historyQuery.Where(o => o.DiningTables.Branches.BranchID == branchId.Value);
                }

                var historyOrders = historyQuery
                    .OrderByDescending(o => o.CompletedTime ?? o.OrderTime)
                    .Take(100)
                    .ToList();

                foreach (var order in historyOrders)
                {
                    var dishesSummary = string.Join(", ",
                        order.OrderItems.Select(oi =>
                            string.Format("{0}x {1}", oi.Quantity, oi.Dishes != null ? oi.Dishes.Name : "Món")));

                    model.History.Add(new ChefWorkHistoryViewModel
                    {
                        OrderID = order.OrderID,
                        OrderCode = order.OrderCode,
                        OrderTime = order.OrderTime,
                        CompletedTime = order.CompletedTime,
                        TableName = order.DiningTables != null
                            ? (order.DiningTables.QRCode ?? ("Bàn " + order.DiningTables.TableID))
                            : null,
                        BranchName = order.DiningTables != null && order.DiningTables.Branches != null
                            ? order.DiningTables.Branches.Name
                            : null,
                        StatusCode = order.OrderStatus != null ? order.OrderStatus.StatusCode : null,
                        StatusName = order.OrderStatus != null ? order.OrderStatus.StatusName : null,
                        DishesSummary = dishesSummary
                    });
                }

                // Thông tin tài khoản nhân viên bếp
                var emp = db.Employees.Find(employeeId);
                if (emp != null)
                {
                    model.Account = new ChefAccountViewModel
                    {
                        EmployeeID = emp.EmployeeID,
                        Name = emp.Name,
                        Username = emp.Username,
                        Email = emp.Email,
                        Phone = emp.Phone,
                        BranchName = Session["BranchName"] != null ? Session["BranchName"].ToString() : null,
                        RoleName = Session["RoleName"] != null ? Session["RoleName"].ToString() : null
                    };
                }
            }

            return model;
        }

        /// <summary>
        /// Helper: Tạo menu tự động cho một chi nhánh (copy từ MenuController).
        /// </summary>
        private Menus CreateDailyMenu(int branchId, string branchName, DateTime date)
        {
            try
            {
                var newMenu = new Menus
                {
                    MenuName = $"Menu {branchName} - {date:dd/MM/yyyy}",
                    Date = date,
                    IsActive = true,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now,
                    BranchID = branchId
                };

                db.Menus.Add(newMenu);
                db.SaveChanges();

                var allCategories = db.Categories.Where(c => c.IsActive == true).ToList();

                foreach (var category in allCategories)
                {
                    var menuCategory = new MenuCategory
                    {
                        MenuID = newMenu.MenuID,
                        CategoryID = category.CategoryID,
                        IsActive = true,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };

                    db.MenuCategory.Add(menuCategory);
                    db.SaveChanges();

                    var dishes = db.Dishes
                        .Where(d => d.CategoryID == category.CategoryID && d.IsActive == true && d.Available == true)
                        .OrderBy(d => d.Name)
                        .ToList();

                    int displayOrder = 1;
                    foreach (var dish in dishes)
                    {
                        var categoryDish = new CategoryDish
                        {
                            MenuCategoryID = menuCategory.MenuCategoryID,
                            DishID = dish.DishID,
                            DisplayOrder = displayOrder++,
                            IsAvailable = true,
                            CreatedAt = DateTime.Now,
                            UpdatedAt = DateTime.Now
                        };

                        db.CategoryDish.Add(categoryDish);
                    }

                    db.SaveChanges();
                }

                return newMenu;
            }
            catch
            {
                return null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>
        /// DTO dùng để nhận dữ liệu JSON thành phần món trong đơn.
        /// </summary>
        private class OrderItemIngredientDto
        {
            public int IngredientId { get; set; }
            public decimal Quantity { get; set; }
            public bool IsRemoved { get; set; }
        }
    }
}
