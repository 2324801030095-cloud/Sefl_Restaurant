using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using SelfRestaurant.Areas.Admin.Models;
using SelfRestaurant.Controllers;
using SelfRestaurant.Filters;

namespace SelfRestaurant.Areas.Admin.Controllers
{
    [Authorize]
    [AdminOnly]
    public class CategoriesController : BaseController
    {
        private readonly RESTAURANTEntities db = new RESTAURANTEntities();

        // GET: Admin/Categories
        public ActionResult Index()
        {
            ViewBag.ActiveNav = "Categories";

            var model = new CategoryManagementViewModel();

            // Đơn vị (unit) được lấy từ tất cả món ăn hiện có
            var units = db.Dishes
                .GroupBy(d => d.Unit)
                .Where(g => g.Key != null && g.Key != "")
                .Select(g => new UnitSummaryViewModel
                {
                    Unit = g.Key,
                    DishCount = g.Count()
                })
                .OrderBy(u => u.Unit)
                .ToList();

            model.Units = units;

            // Danh mục món ăn
            model.Categories = db.Categories
                .OrderBy(c => c.DisplayOrder ?? int.MaxValue)
                .ThenBy(c => c.Name)
                .ToList();

            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            ViewBag.ErrorMessage = TempData["ErrorMessage"];

            return View(model);
        }

        // POST: Admin/Categories/RenameUnit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RenameUnit(string oldUnit, string newUnit)
        {
            if (string.IsNullOrWhiteSpace(oldUnit) || string.IsNullOrWhiteSpace(newUnit))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ đơn vị cũ và mới.";
                return RedirectToAction("Index");
            }

            newUnit = newUnit.Trim();

            var dishes = db.Dishes.Where(d => d.Unit == oldUnit).ToList();
            foreach (var d in dishes)
            {
                d.Unit = newUnit;
                d.UpdatedAt = DateTime.Now;
            }

            if (dishes.Any())
            {
                db.SaveChanges();
                TempData["SuccessMessage"] = $"Đã đổi đơn vị '{oldUnit}' thành '{newUnit}' cho {dishes.Count} món ăn.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không tìm thấy món nào sử dụng đơn vị này.";
            }

            return RedirectToAction("Index");
        }

        // POST: Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string name, string description, int? displayOrder)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập tên danh mục.";
                return RedirectToAction("Index");
            }

            var category = new Categories
            {
                Name = name.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                DisplayOrder = displayOrder,
                IsActive = true,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            db.Categories.Add(category);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã tạo danh mục món ăn mới.";
            return RedirectToAction("Index");
        }

        // POST: Admin/Categories/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Update(int id, string name, string description, int? displayOrder, bool? isActive)
        {
            var category = db.Categories.Find(id);
            if (category == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy danh mục.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Tên danh mục không được để trống.";
                return RedirectToAction("Index");
            }

            category.Name = name.Trim();
            category.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            category.DisplayOrder = displayOrder;
            category.IsActive = isActive ?? true;
            category.UpdatedAt = DateTime.Now;

            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã cập nhật danh mục.";
            return RedirectToAction("Index");
        }

        // POST: Admin/Categories/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var category = db.Categories
                .Include(c => c.Dishes)
                .FirstOrDefault(c => c.CategoryID == id);

            if (category == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy danh mục.";
                return RedirectToAction("Index");
            }

            if (category.Dishes != null && category.Dishes.Any())
            {
                TempData["ErrorMessage"] = "Không thể xóa danh mục đang có món ăn. Vui lòng chuyển hoặc xóa món trước.";
                return RedirectToAction("Index");
            }

            db.Categories.Remove(category);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã xóa danh mục.";
            return RedirectToAction("Index");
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

