namespace EvimYonetim.Models;

public class CalendarEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public DateOnly EventDate { get; set; }
    public string? EventTime { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
