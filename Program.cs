var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Urls.Add("http://localhost:5050");

// Serve wwwroot/index.html as the home page
app.UseDefaultFiles();
app.UseStaticFiles();

// In-memory task list (resets when the app stops)
var tasks = new List<TodoItem>();
var nextId = 1;
var gate = new object();

app.MapGet("/api/tasks", () =>
{
    lock (gate) return Results.Ok(tasks.ToList());
});

app.MapPost("/api/tasks", (NewTask input) =>
{
    var title = input.Title?.Trim();
    if (string.IsNullOrEmpty(title))
        return Results.BadRequest(new { error = "Title cannot be empty." });

    lock (gate)
    {
        var item = new TodoItem { Id = nextId++, Title = title };
        tasks.Add(item);
        return Results.Ok(item);
    }
});

app.MapPut("/api/tasks/{id:int}/toggle", (int id) =>
{
    lock (gate)
    {
        var item = tasks.FirstOrDefault(t => t.Id == id);
        if (item is null) return Results.NotFound();
        item.IsDone = !item.IsDone;
        return Results.Ok(item);
    }
});

app.MapDelete("/api/tasks/{id:int}", (int id) =>
{
    lock (gate)
    {
        var removed = tasks.RemoveAll(t => t.Id == id);
        return removed > 0 ? Results.NoContent() : Results.NotFound();
    }
});

Console.WriteLine("Open http://localhost:5050 in your browser");
app.Run();

record NewTask(string? Title);

class TodoItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public bool IsDone { get; set; }
}
