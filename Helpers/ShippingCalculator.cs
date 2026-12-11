namespace QLDT_DT.Helpers
{
    public static class ShippingCalculator
    {
        /// <summary>
        /// Tính phí ship giao hàng tận nhà theo khoảng cách (km).
        /// Miễn phí trong bán kính &lt;= 5 km (hoặc nhận tại cửa hàng).
        /// </summary>
        public static decimal CalculateOrderShippingFee(string deliveryType, decimal distanceKm, decimal orderAmountAfterDiscount)
        {
            if (string.Equals(deliveryType, "StorePickup", StringComparison.OrdinalIgnoreCase))
            {
                return 0m;
            }

            if (distanceKm <= 5m)
            {
                return 0m; // Miễn phí giao hàng nội thành gần chi nhánh (<= 5 km)
            }

            if (distanceKm <= 15m)
            {
                return 15000m;
            }

            if (distanceKm <= 30m)
            {
                return 30000m;
            }

            if (distanceKm <= 100m)
            {
                return 45000m;
            }

            return 60000m;
        }

        /// <summary>
        /// Tính phí nhân viên đến tận nhà lấy máy &amp; giao trả sau sửa chữa (2 chiều).
        /// Miễn phí trong bán kính &lt;= 5 km (hoặc mang trực tiếp ra chi nhánh).
        /// </summary>
        public static decimal CalculateRepairPickupFee(string serviceDeliveryType, decimal distanceKm)
        {
            if (string.Equals(serviceDeliveryType, "AtBranch", StringComparison.OrdinalIgnoreCase))
            {
                return 0m;
            }

            if (distanceKm <= 5m)
            {
                return 0m; // Miễn phí đến tận nhà lấy trong bán kính <= 5 km
            }

            if (distanceKm <= 15m)
            {
                return 20000m;
            }

            if (distanceKm <= 30m)
            {
                return 40000m;
            }

            if (distanceKm <= 100m)
            {
                return 60000m;
            }

            return 80000m;
        }

        /// <summary>
        /// Ước lượng khoảng cách tự động từ chuỗi địa chỉ (nếu người dùng không nhập tay).
        /// </summary>
        public static decimal EstimateDistanceFromAddress(string? address)
        {
            if (string.IsNullOrWhiteSpace(address)) return 3m;
            var lower = address.ToLowerInvariant();

            if (lower.Contains("hoàng văn thụ") || lower.Contains("lương ngọc quyến") || lower.Contains("phan đình phùng") || lower.Contains("quang trung"))
                return 3m;
            if (lower.Contains("gang thép") || lower.Contains("tích lương") || lower.Contains("tân thịnh") || lower.Contains("thịnh đán") || lower.Contains("thái nguyên"))
                return 8m;
            if (lower.Contains("sông công") || lower.Contains("phổ yên") || lower.Contains("đại từ") || lower.Contains("phú bình"))
                return 22m;
            if (lower.Contains("hà nội") || lower.Contains("bắc giang") || lower.Contains("bắc ninh") || lower.Contains("vĩnh phúc"))
                return 75m;
            if (lower.Contains("hồ chí minh") || lower.Contains("tp. hcm") || lower.Contains("đà nẵng"))
                return 150m;

            return 12m;
        }

        public static string DescribeShippingTier(decimal distanceKm, decimal fee, bool isRepairPickup = false)
        {
            if (fee == 0)
            {
                return distanceKm <= 5m
                    ? $"Miễn phí ({distanceKm:0.#} km - Gần chi nhánh ≤ 5 km)"
                    : "Miễn phí (Nhận tại showroom)";
            }

            var label = isRepairPickup ? "Phí nhân viên lấy & giao trả 2 chiều" : "Phí giao hàng theo khoảng cách";
            return $"{label} ({distanceKm:0.#} km): {fee:N0} ₫";
        }
    }
}
