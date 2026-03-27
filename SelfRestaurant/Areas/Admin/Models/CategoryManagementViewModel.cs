using System.Collections.Generic;

namespace SelfRestaurant.Areas.Admin.Models
{
    public class UnitSummaryViewModel
    {
        public string Unit { get; set; }
        public int DishCount { get; set; }
    }

    public class CategoryManagementViewModel
    {
        public IList<UnitSummaryViewModel> Units { get; set; }
        public IList<SelfRestaurant.Categories> Categories { get; set; }

        public CategoryManagementViewModel()
        {
            Units = new List<UnitSummaryViewModel>();
            Categories = new List<SelfRestaurant.Categories>();
        }
    }
}

