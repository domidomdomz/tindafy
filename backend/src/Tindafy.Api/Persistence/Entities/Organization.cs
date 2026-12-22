namespace Tindafy.Api.Persistence.Entities;

public class Organization
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "PHP";
    public string? Address { get; set; }
    public string? TaxId { get; set; }
    public string TaxLabel { get; set; } = "VAT";
    public decimal TaxPercent { get; set; }
    public string AccentColorHex { get; set; } = "#4F46E5";
    public int LowStockDefaultThreshold { get; set; } = 5;
    public int ExpiryWarnWithinDays { get; set; } = 30;
    public bool LoyaltyEnabled { get; set; }
    /// <summary>Points earned per 1 unit of currency on sale grand total (floor).</summary>
    public decimal LoyaltyPointsPerCurrencyUnit { get; set; } = 1m;
    /// <summary>Currency value of 1 redeemed point.</summary>
    public decimal LoyaltyCurrencyPerPoint { get; set; } = 0.01m;
    public bool AllowCashierSameDayVoid { get; set; }
    public string PurchaseOrderPrefix { get; set; } = "PO-";
    public bool UpdateProductCostOnReceive { get; set; } = true;
    public bool IsDemo { get; set; }
    public string? ReceiptHeader { get; set; }
    public string? ReceiptFooter { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
