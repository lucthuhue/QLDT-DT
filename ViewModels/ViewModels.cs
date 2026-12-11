using System.ComponentModel.DataAnnotations;
using QLDT_DT.Helpers;
using QLDT_DT.Models;

namespace QLDT_DT.ViewModels
{
    // Giỏ hàng
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new();

        // Ưu đãi Thẻ Sinh Viên: Giảm 30%
        public bool IsStudent { get; set; } = false;
        public string? StudentIdCard { get; set; }
        public decimal StudentDiscountAmount => IsStudent ? Math.Round(SubTotal * 0.30m, 0) : 0;

        // Ưu đãi theo ngày: Giảm 10%
        public bool ApplyDailyDiscount { get; set; } = true;
        public decimal DailyDiscountPercent { get; set; } = 10;
        public decimal DailyDiscountAmount => ApplyDailyDiscount ? Math.Round((SubTotal - StudentDiscountAmount) * (DailyDiscountPercent / 100m), 0) : 0;

        // Ưu đãi Nhân viên nội bộ tại giỏ hàng (khi tài khoản Staff/Admin đặt hàng)
        public bool ApplyStaffDiscount { get; set; } = false;
        public decimal StaffDiscountPercent { get; set; } = 0;
        public decimal StaffCustomDiscountAmount { get; set; } = 0;
        public decimal StaffDiscountAmount
        {
            get
            {
                if (!ApplyStaffDiscount) return 0;
                if (StaffCustomDiscountAmount > 0) return Math.Min(StaffCustomDiscountAmount, Math.Max(0, SubTotal - StudentDiscountAmount - DailyDiscountAmount));
                if (StaffDiscountPercent > 0) return Math.Round(Math.Max(0, SubTotal - StudentDiscountAmount - DailyDiscountAmount) * (StaffDiscountPercent / 100m), 0);
                return 0;
            }
        }

        // Giảm giá Combo mua kèm phụ kiện
        public decimal ComboDiscountAmount => Items.Where(i => i.IsComboItem).Sum(i => Math.Max(0, (i.OriginalPrice - i.Price) * i.Quantity));

        // Mã voucher bổ sung (nếu có)
        public string? DiscountCode { get; set; }
        public decimal DiscountAmount { get; set; }

        public decimal SubTotal => Items.Sum(i => i.TotalPrice);

        // Tổng giảm giá (trước VAT) = Thẻ SV (30%) + Theo ngày (10%) + Nhân viên + Voucher
        public decimal TotalDiscount => Math.Min(SubTotal, StudentDiscountAmount + DailyDiscountAmount + StaffDiscountAmount + DiscountAmount);

        // Thành tiền sau khi trừ toàn bộ ưu đãi & Voucher
        public decimal NetAfterDiscount => Math.Max(0, SubTotal - TotalDiscount);

        // VAT 10% tính đúng trên giá SAU KHI TRỪ VOUCHER & ƯU ĐÃI (giá niêm yết đã gồm VAT)
        public decimal PreVatAmount => OrderPricingHelper.CalculateVatBreakdown(NetAfterDiscount).PreVat;
        public decimal VatAmount => OrderPricingHelper.CalculateVatBreakdown(NetAfterDiscount).Vat;

        public decimal Total => NetAfterDiscount;
    }

    public class CartItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductSlug { get; set; }
        public string? ProductImage { get; set; }
        public decimal Price { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal BaseSalePrice { get; set; }
        public bool IsComboItem { get; set; } = false;
        public int Quantity { get; set; }
        public string? Color { get; set; }
        public int WarrantyMonths { get; set; } = 12;
        public decimal TotalPrice => Price * Quantity;
    }

    // Thanh toán
    public class CheckoutViewModel
    {
        public CartViewModel Cart { get; set; } = new();

        [Required(ErrorMessage = "Vui lòng nhập họ và tên người nhận!")]
        [MinLength(3, ErrorMessage = "Họ và tên phải có tối thiểu 3 ký tự!")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại!")]
        [RegularExpression(@"^(0[3|5|7|8|9])[0-9]{8}$", ErrorMessage = "Số điện thoại di động không đúng định dạng Việt Nam (10 chữ số bắt đầu bằng 03, 05, 07, 08, 09)!")]
        public string CustomerPhone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ!")]
        public string? CustomerEmail { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao nhận hàng!")]
        [MinLength(6, ErrorMessage = "Địa chỉ giao hàng quá ngắn!")]
        public string ShippingAddress { get; set; } = string.Empty;

        public string DeliveryType { get; set; } = "HomeDelivery"; // HomeDelivery | StorePickup

        [Range(0, 2000, ErrorMessage = "Khoảng cách không hợp lệ")]
        public decimal DistanceKm { get; set; } = 3;

        public string? Note { get; set; }

        // Xác thực Thẻ Sinh Viên giảm 30%
        public bool IsStudent { get; set; }
        public string? StudentIdCard { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán!")]
        public string PaymentMethod { get; set; } = "COD";
    }

    // Đăng nhập
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập!")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu!")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }

    // Đăng ký
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập!")]
        [MinLength(4, ErrorMessage = "Tên đăng nhập phải có tối thiểu 4 ký tự!")]
        [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Tên đăng nhập chỉ bao gồm chữ cái, số và dấu gạch dưới!")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu!")]
        [MinLength(6, ErrorMessage = "Mật khẩu phải từ 6 ký tự trở lên!")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu!")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp với mật khẩu đã nhập!")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập họ và tên!")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại!")]
        [RegularExpression(@"^(0[3|5|7|8|9])[0-9]{8}$", ErrorMessage = "Số điện thoại không đúng định dạng Việt Nam (10 chữ số)!")]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Email không hợp lệ!")]
        public string? Email { get; set; }
    }

    // Dashboard
    public class DashboardViewModel
    {
        public int TotalOrders { get; set; }
        public int TotalProducts { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalRepairs { get; set; }
        public decimal TotalRevenue { get; set; }
        public int PendingOrders { get; set; }
        public int ActiveRepairs { get; set; }
        public List<Product> LowStockProducts { get; set; } = new();
        public List<Order> RecentOrders { get; set; } = new();
        public List<RepairRequest> RecentRepairs { get; set; } = new();
    }

    // POS
    public class PosViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
    }

    public class PosCheckoutRequest
    {
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? PaymentMethod { get; set; }
        public decimal DiscountAmount { get; set; }
        public List<PosCartItem> Items { get; set; } = new();
    }

    public class PosCartItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    // Sửa chữa
    public class RepairBookingViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên của bạn!")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại nhận thông báo!")]
        [RegularExpression(@"^(0[3|5|7|8|9])[0-9]{8}$", ErrorMessage = "Số điện thoại di động không đúng chuẩn!")]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Email không đúng định dạng!")]
        public string? CustomerEmail { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập dòng máy (VD: iPhone 15 Pro Max, Galaxy S23...)!")]
        public string DeviceModel { get; set; } = string.Empty;

        public string? IMEI { get; set; }
        public int? ServiceId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn chi nhánh gần bạn nhất!")]
        public int BranchId { get; set; }

        public string ServiceDeliveryType { get; set; } = "AtBranch"; // AtBranch | HomePickup

        [StringLength(300)]
        public string? PickupAddress { get; set; }

        [Range(0, 2000)]
        public decimal DistanceKm { get; set; } = 3;

        [Required(ErrorMessage = "Vui lòng mô tả hiện tượng/lỗi của thiết bị!")]
        public string IssueDescription { get; set; } = string.Empty;
    }

    public class WarrantyLookupItemViewModel
    {
        public string OrderCode { get; set; } = string.Empty;
        public string WarrantyCode { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? ProductImage { get; set; }
        public int Quantity { get; set; }
        public DateTime PurchaseDate { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public int WarrantyMonths { get; set; }
        public DateTime ExpiryDate { get; set; }
        public int RemainingDays { get; set; }
        public bool IsValid { get; set; }
        public bool IsVerified { get; set; }
        public string StatusLabel { get; set; } = string.Empty;
    }

    // Hồ sơ người dùng
    public class ProfileViewModel
    {
        public User User { get; set; } = null!;
        public Customer? Customer { get; set; }
        public List<Order> Orders { get; set; } = new();
        public List<ClaimDto> Claims { get; set; } = new();
    }

    public class ClaimDto
    {
        public string Type { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    // Quản lý người dùng Admin
    public class CreateUserViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập!")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu!")]
        [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự!")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập họ tên nhân viên!")]
        public string FullName { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }

        [Required]
        public string Role { get; set; } = "Staff";

        public string? Department { get; set; }
    }
}

// Namespace alias compatibility for views
namespace QLDT_DT.Views.ViewModels
{
    public class ProfileViewModel : QLDT_DT.ViewModels.ProfileViewModel { }
    public class ClaimDto : QLDT_DT.ViewModels.ClaimDto { }
}
