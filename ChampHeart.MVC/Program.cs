using ChampHeart.MVC.Models;
using ChampHeart.MVC.Services;
using ChampHeart.MVC.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Session state used to keep the JWT returned by the API
// (must be called before AddControllersWithViews())
builder.Services.AddDistributedMemoryCache(); 
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add services to the container.
builder.Services.AddControllersWithViews();

// Lets the API services read the session outside of a controller
builder.Services.AddHttpContextAccessor();

// Cookie sign-in for the MVC app. Users and roles live in the API (Identity),
// so the MVC only keeps the claims from the JWT in an auth cookie.
// This is what makes [Authorize] and [Authorize(Roles = "Admin")] work here.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        options.Cookie.HttpOnly = true;

        // Log the user out of the MVC when the JWT in session is missing or expired,
        // so the MVC never shows a user as logged in while the API would return 401
        options.Events.OnValidatePrincipal = async context =>
        {
            var token = new ChampHeartSession(context.HttpContext.Session).GetToken();

            if (token == null || token.ExpiresAt <= DateTime.UtcNow)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization();

// HttpClient for calling the WebAPI (base URL comes from appsettings.json)
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"]
    ?? throw new InvalidOperationException(
        "API base URL is missing.");

//register API services
builder.Services.AddHttpClient<IAuthApiService, AuthApiService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

builder.Services.AddHttpClient<IResourceApiService, ResourceApiService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

builder.Services.AddHttpClient<IBookingApiService, BookingApiService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

builder.Services.AddHttpClient<IAdminResourceApiService, AdminResourceApiService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

builder.Services.AddHttpClient<IAdminBookingApiService, AdminBookingApiService>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

// must be called before routes are mapped, and before authentication
// because the cookie check above reads the JWT from session
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
