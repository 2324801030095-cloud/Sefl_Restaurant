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
    public class IngredientsController : BaseController
    {
        private readonly RESTAURANTEntities db = new RESTAURANTEntities();

        // GET: Admin/Ingredients
        public ActionResult Index(string search, bool? onlyActive, int page = 1)
        {
            ViewBag.ActiveNav = "Ingredients";

            var query = db.Ingredients.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(i =>
                    i.Name.Contains(search) ||
                    (i.Unit != null && i.Unit.Contains(search)));
            }

            if (onlyActive.HasValue && onlyActive.Value)
            {
                query = query.Where(i => i.IsActive);
            }

            const int pageSize = 10;
            if (page < 1) page = 1;

            var ordered = query
                .OrderByDescending(i => i.IsActive)
                .ThenBy(i => i.Name);

            var totalItems = ordered.Count();
            var items = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Search = search;
            ViewBag.OnlyActive = onlyActive;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            ViewBag.ErrorMessage = TempData["ErrorMessage"];

            return View(items);
        }

        // GET: Admin/Ingredients/Create
        public ActionResult Create()
        {
            ViewBag.ActiveNav = "Ingredients";

            var model = new Ingredients
            {
                IsActive = true,
                CurrentStock = 0,
                ReorderLevel = 0
            };

            return View(model);
        }

        // POST: Admin/Ingredients/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Name,Unit,CurrentStock,ReorderLevel,IsActive")] Ingredients ingredient)
        {
            ViewBag.ActiveNav = "Ingredients";

            ValidateIngredient(ingredient, null);

            if (ModelState.IsValid)
            {
                db.Ingredients.Add(ingredient);
                db.SaveChanges();

                TempData["SuccessMessage"] = "Đã thêm nguyên liệu mới.";
                return RedirectToAction("Index");
            }

            return View(ingredient);
        }

        // GET: Admin/Ingredients/Edit/5
        public ActionResult Edit(int? id)
        {
            ViewBag.ActiveNav = "Ingredients";

            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var ingredient = db.Ingredients.Find(id);
            if (ingredient == null)
            {
                return HttpNotFound();
            }

            return View(ingredient);
        }

        // POST: Admin/Ingredients/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "IngredientID,Name,Unit,CurrentStock,ReorderLevel,IsActive")] Ingredients ingredient)
        {
            ViewBag.ActiveNav = "Ingredients";

            var existing = db.Ingredients.Find(ingredient.IngredientID);
            if (existing == null)
            {
                return HttpNotFound();
            }

            ValidateIngredient(ingredient, ingredient.IngredientID);

            if (ModelState.IsValid)
            {
                existing.Name = ingredient.Name;
                existing.Unit = ingredient.Unit;
                existing.CurrentStock = ingredient.CurrentStock;
                existing.ReorderLevel = ingredient.ReorderLevel;
                existing.IsActive = ingredient.IsActive;

                db.SaveChanges();

                TempData["SuccessMessage"] = "Đã cập nhật nguyên liệu.";
                return RedirectToAction("Index");
            }

            return View(ingredient);
        }

        // POST: Admin/Ingredients/Deactivate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Deactivate(int id)
        {
            var ingredient = db.Ingredients.Find(id);
            if (ingredient == null)
            {
                return HttpNotFound();
            }

            ingredient.IsActive = false;
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đã vô hiệu hóa nguyên liệu.";
            return RedirectToAction("Index");
        }

        private void ValidateIngredient(Ingredients ingredient, int? currentId)
        {
            if (string.IsNullOrWhiteSpace(ingredient.Name))
            {
                ModelState.AddModelError("Name", "Vui lòng nhập tên nguyên liệu.");
            }

            var exists = db.Ingredients.Any(i => i.Name == ingredient.Name && i.IngredientID != currentId);
            if (exists)
            {
                ModelState.AddModelError("Name", "Tên nguyên liệu đã tồn tại.");
            }

            if (ingredient.CurrentStock < 0)
            {
                ModelState.AddModelError("CurrentStock", "Tồn kho không được âm.");
            }

            if (ingredient.ReorderLevel < 0)
            {
                ModelState.AddModelError("ReorderLevel", "Mức cảnh báo không được âm.");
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
    }
}

