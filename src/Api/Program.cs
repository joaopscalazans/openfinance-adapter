using Api.Endpoints;
using Application.UseCases.Connection;
using Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddScoped<IInitiateConnection, InitiateConnection>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
var api = app.MapGroup("/api/v1");
api.MapConnectionEndpoints();
app.Run();

