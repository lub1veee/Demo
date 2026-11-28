using System;
using System.Collections.Generic;
using System.Text;

namespace Demo.Models;

public partial class Order
{
    public string ItemsDisplay =>
        string.Join(", ", OrderProducts.Select(item => $"{item.Product?.Article}, {item.Quantity}"));

    public string StatusName => Status?.Name ?? "";

    public string AddressDisplay => AdressPoint?.Adress ?? "";

    public string ClientName => User?.FullName ?? "";

    public string DateOrderDisplay => DateOrder.ToString("dd.MM.yyyy");

    public string DateDeliveryDisplay => DateDelivery.ToString("dd.MM.yyyy");
}
