using Microsoft.AspNetCore.Authentication.Cookies;
using SV22T1020565.Shop;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// 1. Add services to the container.
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews()
                .AddMvcOptions(option =>
                {
                    option.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                });

// 2. Configure Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(option =>
                {
                    option.Cookie.Name = "LiteCommerce.Shop";
                    option.LoginPath = "/Account/Login";
                    option.AccessDeniedPath = "/Account/AccessDenied";
                    option.ExpireTimeSpan = TimeSpan.FromDays(7);
                    option.SlidingExpiration = true;
                    option.Cookie.HttpOnly = true;
                });

// 3. Configure Session
builder.Services.AddSession(option =>
{
    option.IdleTimeout = TimeSpan.FromHours(2);
    option.Cookie.HttpOnly = true;
    option.Cookie.IsEssential = true;
});

var app = builder.Build();

// --- TH? T? MIDDLEWARE ---
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseSession(); // ??A LÊN ??Y: Ph?i có session tr??c khi x? lý Routing/Auth
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// --- C?U HÌNH H? TH?NG ---

// Kh?i t?o ApplicationContext an toàn h?n
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    ApplicationContext.Configure
    (
        httpContextAccessor: services.GetRequiredService<IHttpContextAccessor>(),
        webHostEnvironment: services.GetRequiredService<IWebHostEnvironment>(),
        configuration: app.Configuration
    );
}

// Thi?t l?p Culture (Ti?ng Vi?t)
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// K?t n?i Database
string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB")
    ?? throw new InvalidOperationException("ConnectionString 'LiteCommerceDB' not found.");

SV22T1020565.BusinessLayers.Configuration.Initialize(connectionString);


app.MapControllerRoute(
    name: "cart",
    pattern: "Cart",
    defaults: new { controller = "Order", action = "ShowCart" });
// Mapping Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();