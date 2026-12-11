namespace QLDT_DT.Helpers
{
    public static class OrderPricingHelper
    {
        public const decimal VatRate = 0.10m;

        /// <summary>
        /// Tính tách phần Tiền trước thuế và Thuế VAT 10% trên giá SAU KHI ĐÃ TRỪ Voucher &amp; ưu đãi.
        /// Đảm bảo PreVat + Vat == netAfterDiscount chính xác đến từng đồng.
        /// </summary>
        public static (decimal PreVat, decimal Vat) CalculateVatBreakdown(decimal netAfterDiscount)
        {
            if (netAfterDiscount <= 0) return (0m, 0m);
            var preVat = Math.Round(netAfterDiscount / (1m + VatRate), 0);
            var vat = netAfterDiscount - preVat;
            return (preVat, vat);
        }

        public static decimal RoundToThousand(decimal amount) => Math.Round(amount / 1000m, 0) * 1000m;
    }
}
