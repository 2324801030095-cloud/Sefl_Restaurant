using System.Collections.Generic;
using SelfRestaurant.Models;

namespace SelfRestaurant.Areas.Admin.Models
{
    public class EmployeeWorkHistoryViewModel
    {
        public Employees Employee { get; set; }

        // Lịch sử đơn/bếp (nếu là CHEF / KITCHEN_STAFF)
        public List<ChefWorkHistoryViewModel> ChefHistory { get; set; }

        // Lịch sử bill thu ngân (nếu là CASHIER)
        public List<CashierBillHistoryViewModel> CashierHistory { get; set; }

        public EmployeeWorkHistoryViewModel()
        {
            ChefHistory = new List<ChefWorkHistoryViewModel>();
            CashierHistory = new List<CashierBillHistoryViewModel>();
        }
    }
}

