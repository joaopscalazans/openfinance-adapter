using Infrastructure;
using Infrastructure.Pluggy.Authentication;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/test-auth", async (IPluggyAuthService pluggyAuthService) =>
{
    var token = await pluggyAuthService.GetApiKeyAsync();
    return Results.Ok(token);
});

app.Run();

