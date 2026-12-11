using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLDT_DT.Data;
using QLDT_DT.Helpers;
using QLDT_DT.Models;
using QLDT_DT.ViewModels;
using System.Text.RegularExpressions;

namespace QLDT_DT.Controllers
{
    public class CartController : Controller
    {
        private readonly QLDTContext _context;
        private const string CartSessionKey = "TechCare_Cart";

        public CartController(QLDTContext context)
        {
            _context = context;
        }

        private CartViewModel GetCart()
        {
            var cart = HttpContext.Session.GetObjectFromJson<CartViewModel>(CartSessionKey);
            if (cart == null)
            {
                cart = new CartViewModel();
                HttpContext.Session.SetObjectAsJson(CartSessionKey, cart);
            }
            return cart;
        }

        private void SaveCart(CartViewModel cart)
        {
            HttpContext.Session.SetObjectAsJson(CartSessionKey, cart);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var cart = GetCart();
            var activeDiscounts = await _context.Discounts
                .Where(d => d.IsActive && (d.EndDate == null || d.EndDate >= DateTime.UtcNow) && d.UsedCount < d.UsageLimit)
                .OrderBy(d => d.MinOrderAmount)
                .ToListAsync();
            ViewBag.ActiveDiscounts = activeDiscounts;
            return View(cart);
        }

        private static void AddOrIncrementCartItem(CartViewModel cart, Product product, int quantity, bool isComboItem, decimal? overrideUnitPrice = null)
        {
            var unitPrice = overrideUnitPrice ?? product.SalePrice;
            var existing = cart.Items.FirstOrDefault(i => i.ProductId == product.Id && i.IsComboItem == isComboItem);
            if (existing != null)
            {
                existing.Quantity = Math.Min(product.StockQuantity, existing.Quantity + quantity);
                return;
            }

            cart.Items.Add(new CartItemViewModel
            {
                ProductId = product.Id,
                ProductName = isComboItem ? product.Name + " (Combo -35%)" : product.Name,
                ProductSlug = product.Slug,
                ProductImage = product.ImageUrl,
                Price = unitPrice,
                BaseSalePrice = product.SalePrice,
                OriginalPrice = product.OriginalPrice > 0 ? product.OriginalPrice : product.SalePrice,
                IsComboItem = isComboItem,
                Quantity = quantity,
                Color = isComboItem ? ((product.Color ?? "Tiêu chuẩn") + " | Mua kèm") : product.Color,
                WarrantyMonths = product.WarrantyMonths
            });
        }

        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            if (quantity <= 0) quantity = 1;

            var product = await _context.Products.FindAsync(productId);
            if (product == null || !product.IsActive)
            {
                TempData["ErrorMessage"] = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh!";
                return RedirectToAction(nameof(Index));
            }

            if (product.StockQuantity < quantity)
            {
                TempData["ErrorMessage"] = $"Rất tiếc! Số lượng trong kho chỉ còn {product.StockQuantity} sản phẩm.";
                return RedirectToAction("Detail", "Home", new { id = productId });
            }

            var cart = GetCart();
            var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == productId && !i.IsComboItem);
            if (existingItem != null && existingItem.Quantity + quantity > product.StockQuantity)
            {
                TempData["ErrorMessage"] = $"Kho chỉ còn {product.StockQuantity} sản phẩm. Bạn đã có {existingItem.Quantity} trong giỏ.";
                return RedirectToAction(nameof(Index));
            }

            AddOrIncrementCartItem(cart, product, quantity, isComboItem: false);
            SaveCart(cart);
            TempData["SuccessMessage"] = $"Đã thêm thành công '{product.Name}' vào giỏ hàng!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> AddBundleToCart(int mainProductId, string? comboProductIds, int quantity = 1, bool buyNow = false)
        {
            if (quantity <= 0) quantity = 1;

            var mainProd = await _context.Products.FindAsync(mainProductId);
            if (mainProd == null || !mainProd.IsActive)
            {
                TempData["ErrorMessage"] = "Sản phẩm không tồn tại hoặc đã ngừng kinh doanh!";
                return RedirectToAction("Index", "Home");
            }

            if (mainProd.StockQuantity < quantity)
            {
                TempData["ErrorMessage"] = $"Rất tiếc! Số lượng trong kho chỉ còn {mainProd.StockQuantity} sản phẩm.";
                return RedirectToAction("Detail", "Home", new { id = mainProductId });
            }

            var cart = GetCart();
            AddOrIncrementCartItem(cart, mainProd, quantity, isComboItem: false);

            int comboCount = 0;
            if (!string.IsNullOrWhiteSpace(comboProductIds))
            {
                var ids = comboProductIds
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => int.TryParse(s.Trim(), out var id) ? id : 0)
                    .Where(id => id > 0)
                    .Distinct()
                    .ToList();

                foreach (var cid in ids)
                {
                    var acc = await _context.Products.FindAsync(cid);
                    if (acc == null || !acc.IsActive || acc.StockQuantity <= 0) continue;

                    var comboPrice = OrderPricingHelper.RoundToThousand(acc.SalePrice * 0.65m);
                    AddOrIncrementCartItem(cart, acc, 1, isComboItem: true, overrideUnitPrice: comboPrice);
                    comboCount++;
                }
            }

            SaveCart(cart);
            TempData["SuccessMessage"] = comboCount > 0
                ? $"Đã thêm '{mainProd.Name}' cùng {comboCount} phụ kiện Combo giảm giá vào giỏ hàng!"
                : $"Đã thêm '{mainProd.Name}' vào giỏ hàng!";

            return buyNow ? RedirectToAction(nameof(Checkout)) : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Items.Remove(item);
                    TempData["SuccessMessage"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
                }
                else
                {
                    var product = await _context.Products.FindAsync(productId);
                    if (product != null && quantity > product.StockQuantity)
                    {
                        TempData["ErrorMessage"] = $"Kho chỉ còn {product.StockQuantity} sản phẩm khả dụng!";
                        item.Quantity = product.StockQuantity;
                    }
                    else
                    {
                        item.Quantity = quantity;
                    }
                }
                SaveCart(cart);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCart();
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                cart.Items.Remove(item);
                SaveCart(cart);
                TempData["SuccessMessage"] = "Đã bỏ sản phẩm khỏi giỏ hàng.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult ClearCart()
        {
            var cart = GetCart();
            cart.Items.Clear();
            cart.DiscountCode = null;
            cart.DiscountAmount = 0;
            cart.ApplyStaffDiscount = false;
            cart.StaffDiscountPercent = 0;
            cart.StaffCustomDiscountAmount = 0;
            SaveCart(cart);
            TempData["SuccessMessage"] = "Đã làm trống giỏ hàng!";
            return RedirectToAction(nameof(Index));
        }

        // Giảm giá ở giỏ hàng dành riêng cho Nhân viên / Admin
        [HttpPost]
        [Authorize(Roles = "Admin,Staff")]
        public IActionResult ApplyStaffDiscount(decimal staffDiscountPercent = 0, decimal staffCustomAmount = 0, bool remove = false)
        {
            var cart = GetCart();
            if (remove || (staffDiscountPercent <= 0 && staffCustomAmount <= 0))
            {
                cart.ApplyStaffDiscount = false;
                cart.StaffDiscountPercent = 0;
                cart.StaffCustomDiscountAmount = 0;
                SaveCart(cart);
                TempData["SuccessMessage"] = "Đã hủy ưu đãi giảm giá nhân viên tại giỏ hàng.";
                return RedirectToAction(nameof(Index));
            }

            cart.ApplyStaffDiscount = true;
            cart.StaffDiscountPercent = Math.Clamp(staffDiscountPercent, 0, 50);
            cart.StaffCustomDiscountAmount = Math.Max(0, staffCustomAmount);
            SaveCart(cart);

            TempData["SuccessMessage"] = $"Đã áp dụng Giảm giá Nhân viên TechCare ({cart.StaffDiscountAmount:N0} ₫) vào giỏ hàng!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ApplyVoucher(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập mã voucher giảm giá!";
                return RedirectToAction(nameof(Index));
            }

            var cart = GetCart();
            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng đang trống! Vui lòng chọn sản phẩm trước.";
                return RedirectToAction(nameof(Index));
            }

            var normalizedCode = code.Trim().ToUpper();

            if (normalizedCode == "SINHVIEN" || normalizedCode == "SINHVIEN30")
            {
                if (string.IsNullOrWhiteSpace(cart.StudentIdCard))
                {
                    TempData["ErrorMessage"] = "Vui lòng tự nhập Mã số thẻ sinh viên của bạn vào ô 'Đặc Quyền Thẻ Sinh Viên' ở bên phải để kích hoạt ưu đãi -30%!";
                    return RedirectToAction(nameof(Index));
                }
                cart.IsStudent = true;
                cart.DiscountCode = "SINHVIEN30";
                SaveCart(cart);
                TempData["SuccessMessage"] = $"Đặc quyền Thẻ Sinh Viên [{cart.StudentIdCard}] kích hoạt thành công: Giảm ngay 30% (+ Giảm giá theo ngày)!";
                return RedirectToAction(nameof(Index));
            }

            if (normalizedCode == "GIAMNGAY")
            {
                cart.ApplyDailyDiscount = true;
                cart.DailyDiscountPercent = 10;
                SaveCart(cart);
                TempData["SuccessMessage"] = "Ưu đãi theo ngày áp dụng thành công: Giảm thêm 10% đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            var discount = await _context.Discounts
                .FirstOrDefaultAsync(d => d.Code == normalizedCode && d.IsActive);

            if (discount == null)
            {
                TempData["ErrorMessage"] = $"Mã giảm giá '{normalizedCode}' không hợp lệ hoặc đã hết hạn!";
                return RedirectToAction(nameof(Index));
            }

            if (discount.StartDate > DateTime.UtcNow || (discount.EndDate != null && discount.EndDate < DateTime.UtcNow))
            {
                TempData["ErrorMessage"] = $"Mã giảm giá '{normalizedCode}' chưa đến thời điểm áp dụng hoặc đã hết hạn!";
                return RedirectToAction(nameof(Index));
            }

            if (discount.UsedCount >= discount.UsageLimit)
            {
                TempData["ErrorMessage"] = $"Mã giảm giá '{normalizedCode}' đã đạt giới hạn số lượt sử dụng!";
                return RedirectToAction(nameof(Index));
            }

            if (cart.SubTotal < discount.MinOrderAmount)
            {
                TempData["ErrorMessage"] = $"Đơn hàng cần đạt tối thiểu {discount.MinOrderAmount:N0} ₫ để áp dụng mã giảm giá này!";
                return RedirectToAction(nameof(Index));
            }

            decimal discountAmount = 0;
            if (discount.DiscountType == "Percentage")
            {
                discountAmount = Math.Round(cart.SubTotal * (discount.DiscountValue / 100m), 0);
                if (discount.MaxDiscountAmount.HasValue && discountAmount > discount.MaxDiscountAmount.Value)
                {
                    discountAmount = discount.MaxDiscountAmount.Value;
                }
            }
            else
            {
                discountAmount = discount.DiscountValue;
            }

            cart.DiscountCode = discount.Code;
            cart.DiscountAmount = discountAmount;
            SaveCart(cart);

            TempData["SuccessMessage"] = $"Áp dụng voucher '{discount.Code}' thành công! Giảm ngay {discountAmount:N0} ₫ (VAT được tính lại trên giá sau trừ voucher).";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult RemoveVoucher()
        {
            var cart = GetCart();
            cart.DiscountCode = null;
            cart.DiscountAmount = 0;
            cart.IsStudent = false;
            cart.StudentIdCard = null;
            SaveCart(cart);
            TempData["SuccessMessage"] = "Đã hủy áp dụng mã giảm giá.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult ApplyStudentCard(string studentIdCard)
        {
            var cart = GetCart();
            if (string.IsNullOrWhiteSpace(studentIdCard))
            {
                cart.IsStudent = false;
                cart.StudentIdCard = null;
                SaveCart(cart);
                TempData["SuccessMessage"] = "Đã bỏ chọn ưu đãi sinh viên.";
                return RedirectToAction(nameof(Index));
            }

            cart.IsStudent = true;
            cart.StudentIdCard = studentIdCard.Trim().ToUpper();
            SaveCart(cart);
            TempData["SuccessMessage"] = $"Xác thực Thẻ Sinh Viên [{cart.StudentIdCard}] thành công! Được giảm ngay 30% (+ Giảm giá theo ngày).";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống! Vui lòng chọn sản phẩm.";
                return RedirectToAction("Index", "Home");
            }

            var model = new CheckoutViewModel
            {
                Cart = cart,
                PaymentMethod = "COD",
                DeliveryType = "HomeDelivery",
                DistanceKm = 3
            };

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == User.Identity.Name);
                if (user != null)
                {
                    model.CustomerName = user.FullName;
                    model.CustomerPhone = user.PhoneNumber ?? "";
                    model.CustomerEmail = user.Email;
                    if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
                    {
                        var cust = await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == user.PhoneNumber);
                        if (cust != null && !string.IsNullOrWhiteSpace(cust.Address))
                        {
                            model.ShippingAddress = cust.Address;
                            model.DistanceKm = ShippingCalculator.EstimateDistanceFromAddress(cust.Address);
                        }
                    }
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessCheckout(CheckoutViewModel model)
        {
            var cart = GetCart();

            // Đồng bộ tùy chọn Sinh viên từ Checkout form (bắt buộc tự nhập mã số thẻ sinh viên)
            if (model.IsStudent)
            {
                var cardVal = !string.IsNullOrWhiteSpace(model.StudentIdCard)
                    ? model.StudentIdCard.Trim().ToUpper()
                    : cart.StudentIdCard;
                if (string.IsNullOrWhiteSpace(cardVal) || cardVal.Length < 4)
                {
                    ModelState.AddModelError("StudentIdCard", "Vui lòng tự nhập mã số thẻ sinh viên của bạn (tối thiểu 4 ký tự)!");
                }
                else
                {
                    cart.IsStudent = true;
                    cart.StudentIdCard = cardVal;
                }
            }
            else if (!model.IsStudent && cart.IsStudent && Request.Form.ContainsKey("StudentSectionPresent"))
            {
                cart.IsStudent = false;
                cart.StudentIdCard = null;
            }

            model.Cart = cart;

            if (!cart.Items.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng rỗng! Không thể thanh toán.";
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrWhiteSpace(model.CustomerName) || model.CustomerName.Trim().Length < 3)
            {
                ModelState.AddModelError("CustomerName", "Vui lòng nhập họ và tên khách hàng (tối thiểu 3 ký tự).");
            }

            if (string.IsNullOrWhiteSpace(model.CustomerPhone))
            {
                ModelState.AddModelError("CustomerPhone", "Vui lòng nhập số điện thoại người nhận hàng.");
            }
            else
            {
                var phone = model.CustomerPhone.Trim();
                var phoneRegex = new Regex(@"^(0[3|5|7|8|9])[0-9]{8}$");
                if (!phoneRegex.IsMatch(phone))
                {
                    ModelState.AddModelError("CustomerPhone", "Số điện thoại không đúng định dạng Việt Nam! (Phải gồm 10 chữ số bắt đầu bằng 03, 05, 07, 08, 09).");
                }
            }

            if (model.DeliveryType != "StorePickup" && (string.IsNullOrWhiteSpace(model.ShippingAddress) || model.ShippingAddress.Trim().Length < 6))
            {
                ModelState.AddModelError("ShippingAddress", "Vui lòng nhập đầy đủ địa chỉ giao hàng (số nhà, đường, phường/xã, quận/huyện, tỉnh/thành phố).");
            }

            var allowedPayments = new[] { "COD", "Transfer", "VNPay", "MoMo" };
            if (string.IsNullOrWhiteSpace(model.PaymentMethod) || !allowedPayments.Contains(model.PaymentMethod))
            {
                ModelState.AddModelError("PaymentMethod", "Phương thức thanh toán được chọn không hợp lệ!");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Dữ liệu đặt hàng chưa đầy đủ hoặc không hợp lệ. Vui lòng kiểm tra lại thông tin bên dưới!";
                return View("Checkout", model);
            }

            // Chỉ kiểm tra tồn kho khả dụng (CHƯA trừ kho — chờ nhân viên xác nhận đơn đã thanh toán mới trừ kho!)
            var productMap = new Dictionary<int, Product>();
            foreach (var item in cart.Items)
            {
                var prod = await _context.Products.FindAsync(item.ProductId);
                if (prod == null || !prod.IsActive)
                {
                    TempData["ErrorMessage"] = $"Sản phẩm '{item.ProductName}' hiện không khả dụng!";
                    return View("Checkout", model);
                }
                if (prod.StockQuantity < item.Quantity)
                {
                    TempData["ErrorMessage"] = $"Sản phẩm '{prod.Name}' chỉ còn tồn {prod.StockQuantity} máy trong kho!";
                    return View("Checkout", model);
                }
                productMap[item.ProductId] = prod;
            }

            // Tính khoảng cách & phí ship theo khoảng cách
            decimal distanceKm = model.DeliveryType == "StorePickup"
                ? 0m
                : (model.DistanceKm > 0 ? model.DistanceKm : ShippingCalculator.EstimateDistanceFromAddress(model.ShippingAddress));
            decimal shippingFee = ShippingCalculator.CalculateOrderShippingFee(model.DeliveryType, distanceKm, cart.NetAfterDiscount);

            var cleanAddress = model.DeliveryType == "StorePickup"
                ? "Nhận trực tiếp tại Showroom TechCare (TP. Thái Nguyên)"
                : model.ShippingAddress.Trim();

            // Tìm hoặc tạo/cập nhật hồ sơ khách hàng
            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == model.CustomerPhone.Trim());
            if (customer == null)
            {
                customer = new Customer
                {
                    FullName = model.CustomerName.Trim(),
                    PhoneNumber = model.CustomerPhone.Trim(),
                    Email = model.CustomerEmail?.Trim(),
                    Address = cleanAddress
                };
                await _context.Customers.AddAsync(customer);
                await _context.SaveChangesAsync();
            }
            else if (model.DeliveryType != "StorePickup" && !string.IsNullOrWhiteSpace(cleanAddress))
            {
                customer.Address = cleanAddress;
                if (!string.IsNullOrWhiteSpace(model.CustomerEmail)) customer.Email = model.CustomerEmail.Trim();
            }

            var orderCode = "TC-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N")[..5].ToUpper();
            var warrantyCode = "BH-" + orderCode;
            decimal discountRatio = cart.SubTotal > 0 ? cart.NetAfterDiscount / cart.SubTotal : 1m;
            int rewardPoints = Math.Max(2, (int)(cart.NetAfterDiscount / 100000m));

            var isStaffSession = User.IsInRole("Admin") || User.IsInRole("Staff");
            var order = new Order
            {
                OrderCode = orderCode,
                CustomerId = customer.Id,
                CustomerName = model.CustomerName.Trim(),
                CustomerPhone = model.CustomerPhone.Trim(),
                CustomerEmail = model.CustomerEmail?.Trim(),
                ShippingAddress = cleanAddress,
                DeliveryType = model.DeliveryType,
                DistanceKm = distanceKm,
                ShippingFee = shippingFee,
                TotalAmount = cart.SubTotal,
                DiscountAmount = cart.TotalDiscount,
                StaffDiscountAmount = cart.StaffDiscountAmount,
                ComboDiscountAmount = cart.ComboDiscountAmount,
                SubTotalAfterDiscount = cart.NetAfterDiscount,
                VatAmount = cart.VatAmount,
                FinalAmount = cart.NetAfterDiscount + shippingFee,
                DiscountCode = ((cart.IsStudent ? "SINHVIEN30" : "")
                                + (cart.ApplyDailyDiscount ? " + GIAMNGAY" : "")
                                + (cart.ApplyStaffDiscount ? " + NHANVIEN" : "")
                                + (!string.IsNullOrEmpty(cart.DiscountCode) && cart.DiscountCode != "SINHVIEN30" && cart.DiscountCode != "GIAMNGAY" ? $" + {cart.DiscountCode}" : ""))
                               .TrimStart(' ', '+'),
                Note = (cart.IsStudent ? $"[Thẻ SV -30%: {cart.StudentIdCard ?? "Đã xác thực"}] " : "")
                       + (cart.ApplyDailyDiscount ? "[Ưu đãi ngày -10%] " : "")
                       + (cart.ApplyStaffDiscount ? $"[Giảm giá NV -{cart.StaffDiscountAmount:N0}₫] " : "")
                       + model.Note?.Trim(),
                PaymentMethod = model.PaymentMethod,
                PaymentStatus = (model.PaymentMethod == "Transfer" || model.PaymentMethod == "VNPay" || model.PaymentMethod == "MoMo")
                    ? "ChoThanhToan"
                    : "ChuaThanhToan",
                OrderStatus = "ChoXacNhan",
                IsStockDeducted = false, // QUAN TRỌNG: Chờ nhân viên xác nhận đã thanh toán mới trừ vào kho!
                StaffName = isStaffSession ? User.Identity?.Name : null,
                WarrantyCode = warrantyCode,
                RewardPoints = rewardPoints,
                OrderDate = DateTime.UtcNow
            };

            await _context.Orders.AddAsync(order);
            await _context.SaveChangesAsync();

            int lineIndex = 1;
            foreach (var item in cart.Items)
            {
                var prod = productMap[item.ProductId];
                var discountedUnit = Math.Round(item.Price * discountRatio, 0);
                var unitDiscount = Math.Max(0, item.Price - discountedUnit);

                var orderDetail = new OrderDetail
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    VariantInfo = item.Color,
                    OriginalUnitPrice = item.OriginalPrice > 0 ? item.OriginalPrice : prod.OriginalPrice,
                    UnitPrice = item.Price,
                    DiscountedUnitPrice = discountedUnit,
                    UnitDiscountAmount = unitDiscount,
                    IsComboItem = item.IsComboItem,
                    WarrantyMonths = item.WarrantyMonths > 0 ? item.WarrantyMonths : prod.WarrantyMonths,
                    WarrantyCode = $"{warrantyCode}-{lineIndex:00}",
                    Quantity = item.Quantity,
                    TotalPrice = discountedUnit * item.Quantity
                };
                lineIndex++;
                await _context.OrderDetails.AddAsync(orderDetail);
            }

            if (!string.IsNullOrEmpty(cart.DiscountCode))
            {
                var discount = await _context.Discounts.FirstOrDefaultAsync(d => d.Code == cart.DiscountCode);
                if (discount != null)
                {
                    discount.UsedCount += 1;
                }
            }

            await _context.SaveChangesAsync();
            HttpContext.Session.Remove(CartSessionKey);

            return RedirectToAction(nameof(OrderSuccess), new { id = order.Id });
        }

        [HttpGet]
        public async Task<IActionResult> OrderSuccess(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(order);
        }
    }
}
