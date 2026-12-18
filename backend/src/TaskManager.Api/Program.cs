using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using TaskManager.Api;
using TaskManager.Application;
using TaskManager.Infrastructure;

AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);

var builder = WebApplication.CreateBuilder(args);
var cookieSecurity = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

builder.Services.AddProblemDetails();
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<InputValidationFilter>();
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "task-manager.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = cookieSecurity;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.SecurePolicy = cookieSecurity;
});

var connectionString = builder.Configuration.GetConnectionString("Tasks")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Tasks before starting the API.");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<IPasswords, IdentityPasswords>();
builder.Services.AddScoped<IAccountStore, PostgresAccountStore>();
builder.Services.AddScoped<ITaskStore, PostgresTaskStore>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<TaskService>();

var app = builder.Build();
if (args.Contains("--seed-demo"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Demo accounts can only be seeded in Development.");
    }

    using var scope = app.Services.CreateScope();
    await DemoData.Seed(scope.ServiceProvider.GetRequiredService<AccountService>(),
        scope.ServiceProvider.GetRequiredService<TaskService>());
    return;
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
