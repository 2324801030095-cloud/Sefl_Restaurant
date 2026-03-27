using System;
using System.Collections.Generic;

namespace SelfRestaurant.Models
{
    public class CashierDashboardViewModel
    {
        public List<CashierTableViewModel> Tables { get; set; }
        public List<CashierOrderViewModel> Orders { get; set; }
        public int TodayOrders { get; set; }
        public decimal TodayRevenue { get; set; }

        // Lịch sử bill của thu ngân hiện tại
        public List<CashierBillHistoryViewModel> Bills { get; set; }

        // Thông tin tài khoản thu ngân hiện tại
        public CashierAccountViewModel Account { get; set; }

        public CashierDashboardViewModel()
        {
            Tables = new List<CashierTableViewModel>();
            Orders = new List<CashierOrderViewModel>();
            Bills = new List<CashierBillHistoryViewModel>();
            Account = new CashierAccountViewModel();
        }
    }

    public class CashierTableViewModel
    {
        public int TableID { get; set; }
        public string Number { get; set; }
        public int Seats { get; set; }
        public string Status { get; set; }
        public int? OrderID { get; set; }
    }

    public class CashierOrderViewModel
    {
        public int OrderID { get; set; }
        public string OrderCode { get; set; }
        public string StatusCode { get; set; }
        public string StatusName { get; set; }
        public int? CustomerID { get; set; }
        public int CustomerCreditPoints { get; set; }
        public List<CashierOrderItemViewModel> Items { get; set; }

        public CashierOrderViewModel()
        {
            Items = new List<CashierOrderItemViewModel>();
        }
    }

    public class CashierOrderItemViewModel
    {
        public string DishName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public string Image { get; set; }
    }

    public class CashierBillHistoryViewModel
    {
        public int BillID { get; set; }
        public string BillCode { get; set; }
        public DateTime BillTime { get; set; }
        public string OrderCode { get; set; }
        public string TableName { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal PointsDiscount { get; set; }
        public int? PointsUsed { get; set; }
        public decimal TotalAmount { get; set; }
        public string PaymentMethod { get; set; }
        public decimal? PaymentAmount { get; set; }
        public decimal? ChangeAmount { get; set; }
        public string CustomerName { get; set; }
    }

    public class CashierAccountViewModel
    {
        public int EmployeeID { get; set; }
        public string Name { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string BranchName { get; set; }
        public string RoleName { get; set; }
    }
}
