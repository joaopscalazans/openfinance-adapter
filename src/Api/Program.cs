using Api.Endpoints;
using Application.UseCases.Connection;
using Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddScoped<IInitiateConnection, InitiateConnection>();
builder.Services.AddScoped<IAccessConnectionSession, AccessConnectionSession>();
builder.Services.AddScoped<ICompleteConnection, CompleteConnection>();
builder.Services.AddScoped<ICloseConnection, CloseConnection>();
builder.Services.AddScoped<IProcessPluggyItemLoginSucceeded, ProcessPluggyItemLoginSucceeded>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "OpenFinance.Adapter API v1");
        options.DocumentTitle = "OpenFinance.Adapter API - Swagger UI";
    });
}

app.UseHttpsRedirection();
var api = app.MapGroup("/api/v1");
api.MapConnectionEndpoints();
api.MapConnectionSessionEndpoints();
api.MapPluggyWebhookEndpoints();
app.Run();

