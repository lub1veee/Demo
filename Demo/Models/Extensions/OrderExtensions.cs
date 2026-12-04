namespace Demo.Models;

public partial class Order
{
    public string ItemsDisplay =>
        string.Join(", ", OrderProducts.Select(item => $"{item.Product?.Article}, {item.Quantity}"));

    public string StatusName => Status?.Name ?? "";

    public string AddressDisplay => AddressPoint?.Adress ?? "";

    public string ClientName => User?.FullName ?? "";

    public string OrderDateDisplay => OrderDate.ToString("dd.MM.yyyy");

    public string DeliveryDateDisplay => DeliveryDate.ToString("dd.MM.yyyy");
}