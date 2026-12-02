
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace aznews.Models
{
    [Table("tblOrder")]
    public class tblOrder
    {
        [Key]
        public long OrderID { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string Address { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public string PaymentMethod { get; set; } = "COD";

        public int PaymentStatus { get; set; }

        public string? TransactionNo { get; set; }

        // 0: Mới đặt
        // 1: Đang xử lý
        // 2: Đang giao hàng
        // 3: Hoàn thành
        // 4: Đã hủy
        public int OrderStatus { get; set; }

        // Thời hạn thanh toán VNPay
        public DateTime? PaymentExpireDate { get; set; }

        public virtual ICollection<tblOrderDetail> Details { get; set; }
            = new List<tblOrderDetail>();
    }
}
