using Web.Services.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
var httpClientBuilder = builder.Services.AddHttpClient<ApiClient>(client =>
{
    var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5000/";
    client.BaseAddress = new Uri($"{apiBaseUrl.TrimEnd('/')}/", UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(15);
});

if (builder.Environment.IsDevelopment() &&
    builder.Configuration.GetValue<bool>("Api:UseMock"))
{
    builder.Services.AddTransient<MockApiHttpMessageHandler>();
    httpClientBuilder.AddHttpMessageHandler<MockApiHttpMessageHandler>();
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();

app.Run();
