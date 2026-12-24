namespace PurchaseManagement.Shared.DTOs.Quotation;

public class UpdateQuotationPricesRequest
{
    public List<UpdateQuotationPriceItemRequest> Items { get; set; } = new();
}

public class UpdateQuotationPriceItemRequest
{
    public int QuotationItemId { get; set; }

    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "VND";

    public int DeliveryDays { get; set; }
}
