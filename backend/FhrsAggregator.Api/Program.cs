var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/api/hello", () => Results.Ok(new
{
    message = "Hello from the .NET 10 API!"
}));

app.Run();
