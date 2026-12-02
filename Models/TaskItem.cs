namespace EvimYonetim.Models;

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string Priority { get; set; } = "Normal";
    public DateOnly? DueDate { get; set; }
    public string Status { get; set; } = "Bekliyor";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
