using System.Data.Entity;

namespace SelfRestaurant.Models
{
    public class RestaurantDbContext : DbContext
    {
        public RestaurantDbContext() : base("RestaurantConnection")
        {
        }

        // DbSets
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Dishes> Dishes { get; set; }
        public DbSet<Menu> Menus { get; set; }
        public DbSet<MenuCategory> MenuCategory { get; set; }
        public DbSet<CategoryDish> CategoryDish { get; set; }
        public DbSet<DiningTable> DiningTables { get; set; }
        public DbSet<OrderStatus> OrderStatus { get; set; }
        public DbSet<Orders> Orders { get; set; }
        public DbSet<OrderItems> OrderItems { get; set; }
        public DbSet<Customers> Customers { get; set; }
        public DbSet<Bills> Bills { get; set; }


        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            Database.SetInitializer<RestaurantDbContext>(null);
            base.OnModelCreating(modelBuilder);
        }
    }
}