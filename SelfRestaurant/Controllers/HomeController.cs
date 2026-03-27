using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using SelfRestaurant.Models;

namespace SelfRestaurant.Controllers
{
    public class HomeController : Controller
    {
        private RESTAURANTEntities db = new RESTAURANTEntities();

        // GET: Home
        public ActionResult Index()
        {
            try
            {
                // Nếu khách đã đăng nhập, đồng bộ lại thông tin "bàn hiện tại" dựa trên đơn còn hoạt động.
                if (Session["CustomerID"] != null)
                {
                    int customerId = (int)Session["CustomerID"];

                    var activeOrder = db.Orders
                        .Include(o => o.DiningTables.Branches)
                        .Include(o => o.OrderStatus)
                        .Where(o => o.CustomerID == customerId
                                    && o.IsActive == true
                                    && o.TableID != null
                                    && (o.OrderStatus.StatusCode == "PENDING"
                                        || o.OrderStatus.StatusCode == "CONFIRMED"
                                        || o.OrderStatus.StatusCode == "PREPARING"
                                        || o.OrderStatus.StatusCode == "READY"
                                        || o.OrderStatus.StatusCode == "SERVING"))
                        .OrderByDescending(o => o.OrderTime)
                        .FirstOrDefault();

                    if (activeOrder != null && activeOrder.DiningTables != null)
                    {
                        int branchId = activeOrder.DiningTables.Branches.BranchID;
                        int tableId = activeOrder.TableID ?? 0;

                        var tablesInBranch = db.DiningTables
                            .Where(t => t.BranchID == branchId && t.IsActive == true)
                            .OrderBy(t => t.TableID)
                            .ToList();

                        int displayNumber = tablesInBranch.FindIndex(t => t.TableID == tableId) + 1;

                        Session["CurrentTableID"] = tableId;
                        Session["CurrentBranchID"] = branchId;
                        Session["CurrentBranchName"] = activeOrder.DiningTables.Branches.Name;
                        Session["CurrentTableNumber"] = displayNumber;
                    }
                    else
                    {
                        // Không còn đơn hoạt động nào: xoá thông tin bàn hiện tại để tránh hiện nút "Quay lại bàn"
                        Session.Remove("CurrentTableID");
                        Session.Remove("CurrentBranchID");
                        Session.Remove("CurrentBranchName");
                        Session.Remove("CurrentTableNumber");
                    }
                }

                var viewModel = new HomeViewModel
                {
                    Branches = db.Branches
                        .Where(b => b.IsActive == true)
                        .OrderBy(b => b.Name)
                        .Select(b => new BranchViewModel
                        {
                            BranchID = b.BranchID,
                            Name = b.Name,
                            Location = b.Location
                        })
                        .ToList()
                };
                return View(viewModel);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Không thể tải dữ liệu: " + ex.Message;
                return View(new HomeViewModel());
            }
        }

        // GET: Home/GetBranchTables
        public JsonResult GetBranchTables(int branchId)
        {
            try
            {
                // Yêu cầu khách hàng phải đăng nhập
                if (Session["CustomerID"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        requiresLogin = true,
                        loginUrl = Url.Action("Login", "Customer")
                    }, JsonRequestBehavior.AllowGet);
                }

                var branch = db.Branches
                    .Where(b => b.BranchID == branchId && b.IsActive == true)
                    .FirstOrDefault();

                if (branch == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không tìm thấy chi nhánh."
                    }, JsonRequestBehavior.AllowGet);
                }

                // Lấy danh sách bàn của chi nhánh
                var tablesFromDb = db.DiningTables
                    .Where(t => t.BranchID == branchId && t.IsActive == true)
                    .OrderBy(t => t.TableID)
                    .ToList();

                // Tạo display number bắt đầu từ 1
                var tables = tablesFromDb
                    .Select((t, index) => new
                    {
                        TableID = t.TableID,
                        DisplayTableNumber = index + 1,
                        NumberOfSeats = t.NumberOfSeats,
                        StatusCode = t.TableStatus.StatusCode,
                        StatusName = t.TableStatus.StatusName,
                        QRCode = t.QRCode,
                        IsAvailable = t.TableStatus.StatusCode == "AVAILABLE"
                    })
                    .ToList();

                return Json(new
                {
                    success = true,
                    branchName = branch.Name,
                    tables = tables
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Home/GetBranchMenu
        public JsonResult GetBranchMenu(int branchId, int tableId)
        {
            try
            {
                // Yêu cầu khách hàng phải đăng nhập
                if (Session["CustomerID"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        requiresLogin = true,
                        loginUrl = Url.Action("Login", "Customer")
                    }, JsonRequestBehavior.AllowGet);
                }

                // Kiểm tra bàn có tồn tại và available không
                var table = db.DiningTables
                    .Where(t => t.TableID == tableId && t.BranchID == branchId && t.IsActive == true)
                    .FirstOrDefault();

                if (table == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Bàn không tồn tại hoặc không khả dụng."
                    }, JsonRequestBehavior.AllowGet);
                }

                var today = DateTime.Today;

                // Lấy menu của chi nhánh cho ngày hôm nay
                var menu = db.Menus
                    .Where(m => m.BranchID == branchId && m.IsActive == true)
                    .OrderByDescending(m => m.Date)
                    .FirstOrDefault();

                // Nếu không có menu hoặc menu không phải ngày hôm nay, tạo menu mới
                if (menu == null || menu.Date != today)
                {
                    // Tự động tạo menu cho ngày hôm nay
                    var branch = db.Branches.Find(branchId);
                    if (branch != null)
                    {
                        menu = CreateDailyMenu(branchId, branch.Name, today);
                    }

                    if (menu == null)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Không thể tạo thực đơn cho chi nhánh này."
                        }, JsonRequestBehavior.AllowGet);
                    }
                }

                // Lấy các danh mục và món ăn
                var categories = db.MenuCategory
                    .Where(mc => mc.MenuID == menu.MenuID && mc.IsActive == true)
                    .OrderBy(mc => mc.Categories.DisplayOrder)
                    .Select(mc => new CategoryViewModel
                    {
                        CategoryID = mc.CategoryID,
                        CategoryName = mc.Categories.Name,
                        Dishes = db.CategoryDish
                            .Where(cd => cd.MenuCategoryID == mc.MenuCategoryID && cd.IsAvailable == true)
                            .OrderBy(cd => cd.DisplayOrder)
                            .Select(cd => new DishViewModel
                            {
                                DishID = cd.Dishes.DishID,
                                Name = cd.Dishes.Name,
                                Price = cd.Dishes.Price,
                                Image = cd.Dishes.Image,
                                Description = cd.Dishes.Description,
                                Unit = cd.Dishes.Unit
                            })
                            .ToList()
                    })
                    .ToList();

                return Json(new
                {
                    success = true,
                    tableNumber = tableId,
                    numberOfSeats = table.NumberOfSeats,
                    categories = categories
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: Home/CreateOrder
        [HttpPost]
        public JsonResult CreateOrder(CreateOrderRequest request)
        {
            try
            {
                // Yêu cầu khách hàng phải đăng nhập
                if (Session["CustomerID"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        requiresLogin = true,
                        loginUrl = Url.Action("Login", "Customer")
                    });
                }

                // Validate request
                if (request == null || request.Items == null || !request.Items.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = "Đơn hàng không hợp lệ. Vui lòng chọn ít nhất một món."
                    });
                }

                // Kiểm tra bàn có available không
                var table = db.DiningTables
                    .Where(t => t.TableID == request.TableID && t.BranchID == request.BranchID && t.IsActive == true)
                    .FirstOrDefault();

                if (table == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Bàn không tồn tại hoặc không khả dụng."
                    });
                }

                // Tạo mã đơn hàng
                var orderCode = "ORD-" + DateTime.Now.ToString("yyyyMMddHHmmss");

                // Tạo đơn hàng mới
                var order = new Orders
                {
                    OrderCode = orderCode,
                    OrderTime = DateTime.Now,
                    TableID = request.TableID,
                    // Lấy CustomerID từ Session để đảm bảo đúng khách hàng hiện tại
                    CustomerID = (int?)Convert.ToInt32(Session["CustomerID"]),
                    StatusID = db.OrderStatus.Where(s => s.StatusCode == "PENDING").Select(s => s.StatusID).FirstOrDefault(),
                    Note = request.Note,
                    IsActive = true
                };

                db.Orders.Add(order);
                db.SaveChanges();

                // Thêm các món vào đơn hàng
                decimal totalAmount = 0;
                foreach (var item in request.Items)
                {
                    var dish = db.Dishes.Find(item.DishID);
                    if (dish != null && dish.Available == true)
                    {
                        var orderItem = new OrderItems
                        {
                            OrderID = order.OrderID,
                            DishID = item.DishID,
                            Quantity = item.Quantity,
                            UnitPrice = dish.Price,
                            LineTotal = dish.Price * item.Quantity,
                            Note = item.Note
                        };

                        db.OrderItems.Add(orderItem);
                        totalAmount += orderItem.LineTotal;
                    }
                }

                db.SaveChanges();

                // Cập nhật trạng thái bàn
                var occupiedStatus = db.TableStatus
                    .Where(s => s.StatusCode == "OCCUPIED")
                    .Select(s => s.StatusID)
                    .FirstOrDefault();

                table.StatusID = occupiedStatus;
                table.CurrentOrderID = order.OrderID;
                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Đặt món thành công!",
                    orderCode = orderCode,
                    orderID = order.OrderID,
                    totalAmount = totalAmount
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }

        // GET: Home/GetOrderStatus
        public JsonResult GetOrderStatus(int orderId)
        {
            try
            {
                // Yêu cầu khách hàng phải đăng nhập
                if (Session["CustomerID"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        requiresLogin = true,
                        loginUrl = Url.Action("Login", "Customer")
                    }, JsonRequestBehavior.AllowGet);
                }

                var order = db.Orders
                    .Where(o => o.OrderID == orderId && o.IsActive == true)
                    .Select(o => new
                    {
                        OrderID = o.OrderID,
                        OrderCode = o.OrderCode,
                        OrderTime = o.OrderTime,
                        StatusName = o.OrderStatus.StatusName,
                        StatusCode = o.OrderStatus.StatusCode,
                        TableID = o.TableID,
                        TotalAmount = o.OrderItems.Sum(oi => oi.LineTotal),
                        Items = o.OrderItems.Select(oi => new
                        {
                            DishID = oi.DishID,
                            DishName = oi.Dishes.Name,
                            Quantity = oi.Quantity,
                            UnitPrice = oi.UnitPrice,
                            LineTotal = oi.LineTotal,
                            Unit = oi.Dishes.Unit,
                            Note = oi.Note,
                            Image = oi.Dishes.Image
                        }).ToList()
                    })
                    .FirstOrDefault();

                if (order == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Không tìm thấy đơn hàng."
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    success = true,
                    order = order
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: Home/ConfirmOrderReceived
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ConfirmOrderReceived(int orderId)
        {
            try
            {
                if (Session["CustomerID"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        requiresLogin = true,
                        loginUrl = Url.Action("Login", "Customer")
                    });
                }

                var order = db.Orders
                    .Include(o => o.OrderStatus)
                    .FirstOrDefault(o => o.OrderID == orderId && o.IsActive == true);

                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                }

                // Xác nhận đơn thuộc về khách hàng hiện tại (nếu có CustomerID)
                if (order.CustomerID.HasValue)
                {
                    int currentCustomerId = int.Parse(Session["CustomerID"].ToString());
                    if (order.CustomerID.Value != currentCustomerId)
                    {
                        return Json(new { success = false, message = "Bạn không có quyền xác nhận đơn hàng này." });
                    }
                }

                var completedStatus = db.OrderStatus.FirstOrDefault(s => s.StatusCode == "COMPLETED");
                if (completedStatus == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy trạng thái COMPLETED." });
                }

                order.StatusID = completedStatus.StatusID;
                if (!order.CompletedTime.HasValue)
                {
                    order.CompletedTime = DateTime.Now;
                }

                db.SaveChanges();

                return Json(new { success = true, message = "Cảm ơn bạn! Chúc ngon miệng." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // Helper method: Tạo menu tự động cho ngày hôm nay
        private Menus CreateDailyMenu(int branchId, string branchName, DateTime date)
        {
            try
            {
                // Tạo menu mới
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

                // Lấy tất cả categories đang active
                var allCategories = db.Categories.Where(c => c.IsActive == true).ToList();

                foreach (var category in allCategories)
                {
                    // Tạo MenuCategory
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

                    // Lấy các món ăn của category này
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
            catch (Exception)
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

        // ===== TRANG TĨNH: VỀ CHÚNG TÔI / LIÊN HỆ =====
        public ActionResult About()
        {
            return View();
        }

        public ActionResult Contact()
        {
            return View();
        }
    }
}
