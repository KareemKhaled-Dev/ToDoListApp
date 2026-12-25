using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Models;

public class TodoItem
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = "";

    [Required]
    public string Description { get; set; } = "";

    [Required]
    public DateTime? Deadline { get; set; }

    public string? FileName { get; set; }
    public byte[]? FileData { get; set; }
}
