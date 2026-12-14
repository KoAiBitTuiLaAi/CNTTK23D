using CalcGrpcService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();

var app = builder.Build();

// Tuyen /calc.Calculator/* sinh tu package + service trong .proto, khong tu dat URL
app.MapGrpcService<CalculatorService>();
app.MapGet("/", () => "CalcGrpcService dang chay.");

app.Run();
