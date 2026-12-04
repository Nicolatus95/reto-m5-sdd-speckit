using Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AgregarApi();

var app = builder.Build();
await app.InicializarAsync();
app.UsarApi();
app.Run();

public partial class Program;
