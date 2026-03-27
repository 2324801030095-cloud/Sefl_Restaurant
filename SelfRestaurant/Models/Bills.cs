using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SelfRestaurant.Models
{
    [Table("Bills")]
    public class Bills
    {
        [Key]
        public int BillID { get; set; }

        public int OrderID { get; set; }

        [StringLength(50)]
        public string BillCode { get; set; }

        public DateTime BillTime { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Subtotal { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal Discount { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal PointsDiscount { get; set; }

        public int? PointsUsed { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal TotalAmount { get; set; }

        [StringLength(20)]
        public string PaymentMethod { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? PaymentAmount { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal? ChangeAmount { get; set; }

        public int? EmployeeID { get; set; }

        public int? CustomerID { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedTime { get; set; }


        // Navigation Properties
        [ForeignKey("OrderID")]
        public virtual Orders Orders { get; set; }

        [ForeignKey("EmployeeID")]
        public virtual Employees Employees { get; set; }

        [ForeignKey("CustomerID")]
        public virtual Customers Customers { get; set; }
    }
}