using DataShare.Api.Errors;
using DataShare.Api.Setup;
using DataShare.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddDotEnv();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddSensitiveRateLimit();
builder.Services.AddApiErrors();
builder.Services.AddControllers();
builder.Services.AddOpenApi(); 

var app = builder.Build();

app.UseRequestMetrics();     // en premier : il voit le code final, même après une erreur
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();            
    app.MapScalarApiReference(); 
}

app.Run();
