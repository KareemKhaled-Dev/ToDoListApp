using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToDoListApp.Data;
using ToDoListApp.Models;

namespace ToDoListApp.Controllers;

public class TodoItemController : Controller
{
    private readonly ApplicationDbContext _context;

    public TodoItemController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index(DateTime? searchDate, int currentPage = 1)
    {
        var query = _context.TodoItems.AsQueryable();

        if (searchDate.HasValue)
        {
            var start = searchDate.Value.Date;
            var end = start.AddDays(1);
            query = query.Where(t => t.Deadline >= start && t.Deadline < end);
        }

        int pageSize = 5;
        int totalPages = Math.Max(1, (int)Math.Ceiling(query.Count() / (double)pageSize));
        int page = Math.Clamp(currentPage, 1, totalPages);

        var tasks = query.OrderBy(t => t.Deadline).ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TodoItem
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Deadline = t.Deadline,
                FileName = t.FileName
            })
            .ToList();

        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.SearchDate = searchDate?.ToString("yyyy-MM-dd") ?? "";

        return View(tasks);
    }

    public IActionResult Create()
    {
        return View(new TodoItem());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create([Bind("Title,Description,Deadline")] TodoItem task,
        IFormFile? upload)
    {
        ValidateFile(upload);

        if (!ModelState.IsValid)
            return View(task);

        SaveFile(task, upload);
        _context.TodoItems.Add(task);
        _context.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        var task = _context.TodoItems.Find(id);
        if (task == null)
            return NotFound();

        return View(task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id,
        [Bind("Title,Description,Deadline")] TodoItem input, IFormFile? upload)
    {
        var task = _context.TodoItems.Find(id);
        if (task == null)
            return NotFound();

        ValidateFile(upload);

        task.Title = input.Title;
        task.Description = input.Description;
        task.Deadline = input.Deadline;

        if (!ModelState.IsValid)
            return View(task);

        SaveFile(task, upload);
        _context.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var task = _context.TodoItems.Find(id);
        if (task == null)
            return NotFound();

        _context.TodoItems.Remove(task);
        _context.SaveChanges();

        return RedirectToAction(nameof(Index));
    }

    public IActionResult Download(int id)
    {
        var task = _context.TodoItems.Find(id);

        if (task?.FileData == null || string.IsNullOrEmpty(task.FileName))
            return NotFound();

        return File(task.FileData, "application/octet-stream", task.FileName);
    }

    private void ValidateFile(IFormFile? upload)
    {
        if (upload != null && upload.Length > 10 * 1024 * 1024)
            ModelState.AddModelError("upload", "Maximum file size is 10 MB.");
    }

    private void SaveFile(TodoItem task, IFormFile? upload)
    {
        if (upload == null || upload.Length == 0)
            return;

        using var stream = new MemoryStream();
        upload.CopyTo(stream);
        task.FileName = Path.GetFileName(upload.FileName.Replace('\\', '/'));
        task.FileData = stream.ToArray();
    }
}
