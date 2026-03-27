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
    public class TablesQRController : BaseController
    {
        private RESTAURANTEntities db = new RESTAURANTEntities();

        // GET: Admin/TablesQR
        public ActionResult Index(int? branchId, string search, int page = 1)
        {
            ViewBag.ActiveNav = "TablesQR";

            var query = db.DiningTables
                .Include(t => t.Branches)
                .Where(t => t.IsActive == true);

            if (branchId.HasValue)
            {
                query = query.Where(t => t.BranchID == branchId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(t =>
                    (t.QRCode != null && t.QRCode.Contains(search)) ||
                    t.TableID.ToString().Contains(search));
            }

            const int pageSize = 10;
            if (page < 1) page = 1;

            var ordered = query
                .OrderBy(t => t.BranchID)
                .ThenBy(t => t.TableID);

            var totalItems = ordered.Count();
            var tables = ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.BranchId = branchId;
            ViewBag.Search = search;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.Branches = new SelectList(
                db.Branches.Where(b => b.IsActive ?? false)
                    .OrderBy(b => b.Name)
                    .ToList(),
                "BranchID",
                "Name",
                branchId);

            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            ViewBag.ErrorMessage = TempData["ErrorMessage"];

            // Sử dụng view tên "QR" thay vì Index
            return View("QR", tables);
        }

        // GET: Admin/TablesQR/Edit/5
        public ActionResult Edit(int? id)
        {
            ViewBag.ActiveNav = "TablesQR";
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var table = db.DiningTables
                .Include(t => t.Branches)
                .FirstOrDefault(t => t.TableID == id.Value);

            if (table == null)
            {
                return HttpNotFound();
            }

            ViewBag.BranchName = table.Branches != null ? table.Branches.Name : null;
            return View(table);
        }

        // POST: Admin/TablesQR/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "TableID,NumberOfSeats,QRCode,IsActive")] DiningTables table)
        {
            ViewBag.ActiveNav = "TablesQR";

            var existing = db.DiningTables
                .Include(t => t.Branches)
                .FirstOrDefault(t => t.TableID == table.TableID);

            if (existing == null)
            {
                return HttpNotFound();
            }

            if (ModelState.IsValid)
            {
                existing.NumberOfSeats = table.NumberOfSeats;
                existing.QRCode = string.IsNullOrWhiteSpace(table.QRCode)
                    ? null
                    : table.QRCode.Trim();
                existing.IsActive = table.IsActive;
                existing.UpdatedAt = DateTime.Now;

                db.SaveChanges();
                TempData["SuccessMessage"] = "Cập nhật bàn và mã QR thành công.";
                return RedirectToAction("Index");
            }

            ViewBag.BranchName = existing.Branches != null ? existing.Branches.Name : null;
            return View(existing);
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
