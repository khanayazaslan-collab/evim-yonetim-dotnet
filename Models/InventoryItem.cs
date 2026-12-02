namespace EvimYonetim.Models;

public class InventoryItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "adet";
    public decimal MinimumQuantity { get; set; }
}
