namespace EvimYonetim.Models;

public class MealPlan
{
    public int Id { get; set; }
    public DateOnly PlanDate { get; set; }
    public string MealType { get; set; } = "Akşam";
    public string Dish { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
