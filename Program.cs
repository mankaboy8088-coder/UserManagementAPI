using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var users = new Dictionary<int, User>();
var gate = new object();
int nextId = 1;

// Log the outcome of each request without recording personal data.
app.Use(async (context, next) =>
{
    var timer = Stopwatch.StartNew();
    try
    {
        await next(context);
    }
    finally
    {
        app.Logger.LogInformation("{Method} {Path} returned {Status} in {Time} ms",
            context.Request.Method, context.Request.Path,
            context.Response.StatusCode, timer.ElapsedMilliseconds);
    }
});
app.UseExceptionHandler(error => error.Run(context =>
    Results.Problem("Unexpected server error.").ExecuteAsync(context)));

var api = app.MapGroup("/api/users");

api.MapGet("/", () =>
{
    lock (gate) return Results.Ok(users.Values.OrderBy(u => u.Id).ToArray());
});

api.MapGet("/{id:int}", (int id) =>
{
    lock (gate)
    {
        return users.TryGetValue(id, out var user)
            ? Results.Ok(user) : Results.NotFound();
    }
});

api.MapPost("/", (UserInput input) => Save(input, null));
api.MapPut("/{id:int}", (int id, UserInput input) => Save(input, id));

api.MapDelete("/{id:int}", (int id) =>
{
    lock (gate)
    {
        return users.Remove(id) ? Results.NoContent() : Results.NotFound();
    }
});

app.Run();

IResult Save(UserInput input, int? id)
{
    string name = input.Name?.Trim() ?? "";
    string email = input.Email?.Trim() ?? "";
    var errors = new Dictionary<string, string[]>();
    if (name.Length is < 2 or > 80)
        errors["name"] = ["Name must contain 2 to 80 characters."];
    if (email.Length > 254 || email.Any(char.IsWhiteSpace) ||
        !new EmailAddressAttribute().IsValid(email))
        errors["email"] = ["Enter a valid email address."];
    if (errors.Count > 0) return Results.ValidationProblem(errors);

    // Keep duplicate detection and the write inside the same lock.
    lock (gate)
    {
        if (id.HasValue && !users.ContainsKey(id.Value))
            return Results.NotFound();
        if (users.Values.Any(u => u.Id != id &&
            string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)))
            return Results.Conflict(new { message = "Email already registered." });

        int key = id ?? nextId++;
        var user = new User(key, name, email);
        users[key] = user;
        return id.HasValue ? Results.Ok(user)
            : Results.Created($"/api/users/{key}", user);
    }
}

record UserInput(string? Name, string? Email);
record User(int Id, string Name, string Email);
