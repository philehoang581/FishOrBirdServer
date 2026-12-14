using FishOrBirdServer.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký dịch vụ cho Web API và Game Server
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddHostedService<GameSocketServer>();

var app = builder.Build();

// Bật OpenAPI & Scalar UI cho môi trường dev (hoặc khi bật cờ cho phép)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();

// Lắng nghe HTTP API ở port 5000 (TCP Socket chạy nền ở port 7777)
app.Run("http://0.0.0.0:5000");