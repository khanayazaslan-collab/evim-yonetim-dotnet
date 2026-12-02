namespace EvimYonetim.Models;

public class Expense
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Category { get; set; } = "Diğer";
    public decimal Amount { get; set; }
    public DateOnly ExpenseDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
