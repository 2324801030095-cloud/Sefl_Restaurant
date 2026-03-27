using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using SelfRestaurant.Controllers;
using SelfRestaurant.Filters;

namespace SelfRestaurant.Areas.Admin.Controllers
{
    [Authorize]
    [AdminOnly]
    public class DishesController : BaseController
    {
        private readonly RESTAURANTEntities db = new RESTAURANTEntities();

        // GET: Admin/Dishes
        public ActionResult Index(string search, int? categoryId, bool? onlyVegetarian, int page = 1)
        {
            ViewBag.ActiveNav = "Dishes";

            var query = db.Dishes.Include(d => d.Categories).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(d =>
                    d.Name.Contains(search) ||
                    (d.Description != null && d.Description.Contains(search)));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(d => d.CategoryID == categoryId.Value);
            }

            if (onlyVegetarian.HasValue && onlyVegetarian.Value)
            {
                query = query.Where(d => d.IsVegetarian == true);
            }

            const int pageSize = 10;
            if (page < 1) page = 1;

            var ordered = query
                .OrderBy(d => d.Categories.Name)
                .ThenBy(d => d.Name);

            var totalItems = ordered.Count();
            var dishes = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.OnlyVegetarian = onlyVegetarian;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.Categories = new SelectList(db.Categories
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.Name)
                .ToList(), "CategoryID", "Name");

            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            ViewBag.ErrorMessage = TempData["ErrorMessage"];

            return View(dishes);
        }

        // GET: Admin/Dishes/Create
        public ActionResult Create()
        {
            ViewBag.ActiveNav = "Dishes";
            ViewBag.Categories = new SelectList(db.Categories
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.Name)
                .ToList(), "CategoryID", "Name");

            var model = new Dishes
            {
                IsActive = true,
                Available = true,
                CreatedAt = DateTime.Now
            };

            return View(model);
        }

        // POST: Admin/Dishes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Name,Price,Available,Image,Description,Unit,IsVegetarian,IsDailySpecial,IsActive,CategoryID")] Dishes dish, System.Web.HttpPostedFileBase imageFile)
        {
            ViewBag.ActiveNav = "Dishes";
            ViewBag.Categories = new SelectList(db.Categories
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.Name)
                .ToList(), "CategoryID", "Name", dish.CategoryID);

            if (string.IsNullOrWhiteSpace(dish.Name))
            {
                ModelState.AddModelError("Name", "Vui lòng nhập tên món ăn.");
            }

            if (dish.Price <= 0)
            {
                ModelState.AddModelError("Price", "Giá phải lớn hơn 0.");
            }

            if (ModelState.IsValid)
            {
                // Xử lý upload hình ảnh nếu có
                if (imageFile != null && imageFile.ContentLength > 0)
                {
                    var fileName = System.IO.Path.GetFileName(imageFile.FileName);
                    var ext = System.IO.Path.GetExtension(fileName);
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    if (!allowed.Contains(ext.ToLower()))
                    {
                        ModelState.AddModelError("Image", "Vui lòng chọn file hình ảnh (jpg, png, gif, webp).");
                        return View(dish);
                    }

                    var newFileName = "dish_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ext;
                    var relativePath = "~/Images/" + newFileName;
                    var physicalPath = System.Web.Hosting.HostingEnvironment.MapPath(relativePath);
                    imageFile.SaveAs(physicalPath);

                    dish.Image = System.Web.VirtualPathUtility.ToAbsolute(relativePath);
                }

                dish.CreatedAt = DateTime.Now;
                dish.UpdatedAt = DateTime.Now;

                db.Dishes.Add(dish);
                db.SaveChanges();

                TempData["SuccessMessage"] = "Đã thêm món ăn mới.";
                return RedirectToAction("Index");
            }

            return View(dish);
        }

        // GET: Admin/Dishes/Edit/5
        public ActionResult Edit(int? id)
        {
            ViewBag.ActiveNav = "Dishes";
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var dish = db.Dishes.Find(id);
            if (dish == null)
            {
                return HttpNotFound();
            }

            ViewBag.Categories = new SelectList(db.Categories
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.Name)
                .ToList(), "CategoryID", "Name", dish.CategoryID);

            return View(dish);
        }

        // POST: Admin/Dishes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "DishID,Name,Price,Available,Image,Description,Unit,IsVegetarian,IsDailySpecial,IsActive,CategoryID")] Dishes dish, System.Web.HttpPostedFileBase imageFile)
        {
            ViewBag.ActiveNav = "Dishes";
            ViewBag.Categories = new SelectList(db.Categories
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.Name)
                .ToList(), "CategoryID", "Name", dish.CategoryID);

            if (string.IsNullOrWhiteSpace(dish.Name))
            {
                ModelState.AddModelError("Name", "Vui lòng nhập tên món ăn.");
            }

            if (dish.Price <= 0)
            {
                ModelState.AddModelError("Price", "Giá phải lớn hơn 0.");
            }

            var existing = db.Dishes.Find(dish.DishID);
            if (existing == null)
            {
                return HttpNotFound();
            }

            if (ModelState.IsValid)
            {
                // Xử lý upload hình mới (nếu có); nếu không có thì giữ link cũ
                if (imageFile != null && imageFile.ContentLength > 0)
                {
                    var fileName = System.IO.Path.GetFileName(imageFile.FileName);
                    var ext = System.IO.Path.GetExtension(fileName);
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    if (!allowed.Contains(ext.ToLower()))
                    {
                        ModelState.AddModelError("Image", "Vui lòng chọn file hình ảnh (jpg, png, gif, webp).");
                        return View(dish);
                    }

                    var newFileName = "dish_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ext;
                    var relativePath = "~/Images/" + newFileName;
                    var physicalPath = System.Web.Hosting.HostingEnvironment.MapPath(relativePath);
                    imageFile.SaveAs(physicalPath);

                    existing.Image = System.Web.VirtualPathUtility.ToAbsolute(relativePath);
                }

                existing.Name = dish.Name;
                existing.Price = dish.Price;
                existing.Available = dish.Available;
                existing.Description = dish.Description;
                existing.Unit = dish.Unit;
                existing.IsVegetarian = dish.IsVegetarian;
                existing.IsDailySpecial = dish.IsDailySpecial;
                existing.IsActive = dish.IsActive;
                existing.CategoryID = dish.CategoryID;
                existing.UpdatedAt = DateTime.Now;

                db.SaveChanges();

                TempData["SuccessMessage"] = "Đã cập nhật món ăn.";
                return RedirectToAction("Index");
            }

            return View(dish);
        }

        // GET: Admin/Dishes/Delete/5
        public ActionResult Delete(int? id)
        {
            ViewBag.ActiveNav = "Dishes";
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var dish = db.Dishes.Include(d => d.Categories).FirstOrDefault(d => d.DishID == id);
            if (dish == null)
            {
                return HttpNotFound();
            }

            return View(dish);
        }

        // POST: Admin/Dishes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            // Xóa cứng món ăn khỏi hệ thống (nếu không bị ràng buộc bởi đơn hàng)
            var dish = db.Dishes
                .Include(d => d.DishIngredients)
                .Include(d => d.CategoryDish)
                .FirstOrDefault(d => d.DishID == id);

            if (dish == null)
            {
                return HttpNotFound();
            }

            // Nếu món đã phát sinh trong đơn hàng thì không cho xóa cứng
            bool hasOrderItems = db.OrderItems.Any(oi => oi.DishID == id);
            if (hasOrderItems)
            {
                TempData["ErrorMessage"] = "Món ăn này đã tồn tại trong các đơn hàng, không thể xóa khỏi database. Vui lòng dùng chức năng tạm ngưng bán.";
                return RedirectToAction("Index");
            }

            // Xóa các thành phần và liên kết menu trước
            foreach (var di in dish.DishIngredients.ToList())
            {
                db.DishIngredients.Remove(di);
            }

            foreach (var cd in dish.CategoryDish.ToList())
            {
                db.CategoryDish.Remove(cd);
            }

            db.Dishes.Remove(dish);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã xóa món ăn khỏi hệ thống.";
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Đổi trạng thái bán / tạm ngưng của món ăn (Admin).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleAvailability(int id, bool available)
        {
            var dish = db.Dishes
                .Include(d => d.CategoryDish)
                .FirstOrDefault(d => d.DishID == id);

            if (dish == null)
            {
                return HttpNotFound();
            }

            dish.Available = available;
            dish.IsActive = available; // nếu tạm ngưng thì cũng xem như ngưng hoạt động
            dish.UpdatedAt = DateTime.Now;

            // Cập nhật tất cả CategoryDish liên quan để khách không thấy món trong menu
            var categoryDishes = dish.CategoryDish.ToList();
            foreach (var cd in categoryDishes)
            {
                cd.IsAvailable = available;
                cd.UpdatedAt = DateTime.Now;
            }

            db.SaveChanges();

            TempData["SuccessMessage"] = available
                ? "Đã mở bán lại món ăn."
                : "Đã tạm ngưng bán món ăn.";

            return RedirectToAction("Index");
        }

        // GET: Admin/Dishes/Ingredients/5
        public ActionResult Ingredients(int? id)
        {
            ViewBag.ActiveNav = "Dishes";
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var dish = db.Dishes.Include(d => d.DishIngredients.Select(di => di.Ingredients))
                .FirstOrDefault(d => d.DishID == id);
            if (dish == null)
            {
                return HttpNotFound();
            }

            // Danh sách nguyên liệu đang sử dụng để chọn làm thành phần
            var ingredients = db.Ingredients
                .Where(i => i.IsActive)
                .OrderBy(i => i.Name)
                .ToList();

            ViewBag.AllIngredients = ingredients;

            return View(dish);
        }

        // POST: Admin/Dishes/AddIngredient
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddIngredient(int dishId, int ingredientId, string quantityPerDish)
        {
            var dish = db.Dishes.Find(dishId);
            if (dish == null)
            {
                return HttpNotFound();
            }

            // Chuyển đổi chuỗi sang số thập phân, hỗ trợ cả dấu . và ,
            decimal parsedQuantity;
            if (string.IsNullOrWhiteSpace(quantityPerDish) ||
                !decimal.TryParse(
                    quantityPerDish.Replace(",", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator)
                                   .Replace(".", System.Globalization.CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator),
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out parsedQuantity) ||
                parsedQuantity <= 0)
            {
                TempData["ErrorMessage"] = "Số lượng mỗi khẩu phần phải lớn hơn 0.";
                return RedirectToAction("Ingredients", new { id = dishId });
            }

            var existing = db.DishIngredients.FirstOrDefault(di => di.DishID == dishId && di.IngredientID == ingredientId);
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

            TempData["SuccessMessage"] = "Đã lưu thành phần món ăn.";
            return RedirectToAction("Ingredients", new { id = dishId });
        }

        // Admin/Dishes/RemoveIngredient/5
        public ActionResult RemoveIngredient(int id, int dishId)
        {
            var item = db.DishIngredients.Find(id);
            if (item == null)
            {
                return HttpNotFound();
            }

            db.DishIngredients.Remove(item);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã xóa thành phần khỏi món ăn.";
            return RedirectToAction("Ingredients", new { id = dishId });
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
