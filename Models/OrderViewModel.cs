using System.ComponentModel.DataAnnotations;

namespace GoogleReportBuy.Models
{
    public class OrderViewModel
    {
        [Required(ErrorMessage = "請輸入姓名")]
        [Display(Name = "姓名")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "請輸入電子郵件")]
        [EmailAddress(ErrorMessage = "電子郵件格式不正確")]
        [Display(Name = "電子郵件")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "請輸入電話")]
        [Phone(ErrorMessage = "電話格式不正確")]
        [Display(Name = "聯絡電話")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "請輸入地址")]
        [Display(Name = "收件地址")]
        public string Address { get; set; } = string.Empty;

        [Display(Name = "備註")]
        public string? Notes { get; set; }

        public List<CartItem> CartItems { get; set; } = new();

        public decimal TotalAmount => CartItems.Sum(x => x.Subtotal);
    }
}
