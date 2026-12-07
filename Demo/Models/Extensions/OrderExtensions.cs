using System.Printing;

namespace Demo.Models;

public partial class Order
{
    public string ItemsDisplay =>
        string.Join(", ", OrderProducts.Select(op => $"{op.Product?.Article}, {op.Quantity}"));

    public string StatusName => OrderStatus?.Name?.Trim() ?? "";

    public string AddressDisplay => OrderPoint?.Address ?? "";

    public string ClientName => User?.Fullname ?? "";

    public string OrderDateDisplay => OrderDate.ToString("dd.MM.yyyy");

    public string DeliveryDateDisplay => DeliveryDate.ToString("dd.MM.yyyy");
}