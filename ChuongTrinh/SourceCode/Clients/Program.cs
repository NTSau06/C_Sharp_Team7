using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using SportZoneWeb.BLL;
using SportZoneWeb.DAL;
using SportZoneWeb.Utils;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews().AddRazorOptions(o =>
{
    o.ViewLocationFormats.Clear();
    o.ViewLocationFormats.Add("/GUI/Views/{1}/{0}.cshtml");
    o.ViewLocationFormats.Add("/GUI/Views/Shared/{0}.cshtml");
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(2);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.Cookie.Name = "SportZone.Session";
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = o.AccessDeniedPath = "/Account/Login";
    o.LogoutPath = "/Account/Logout";
    o.ExpireTimeSpan = TimeSpan.FromDays(7);
    o.SlidingExpiration = true;
    o.Cookie.Name = "SportZone.Auth";
});

var app = builder.Build();

EmailService.Nap(builder.Configuration);
EmailService.Logger = app.Logger;
CongThanhToan.Cfg = builder.Configuration;
CongThanhToan.DemoMode = app.Environment.IsDevelopment() && builder.Configuration.GetValue("DemoPayment:Enabled", false);

string connectionString = builder.Configuration.GetConnectionString("SportZoneDB");
DBConnect.ConnectionString = connectionString;
bool autoDetect = builder.Configuration.GetValue("Database:AutoDetectServer", true);
bool autoCreate = builder.Configuration.GetValue("Database:AutoCreate", true);
_ = Task.Run(() =>
{
    try
    {
        DBConnect.ConnectionString = DatabaseInitializer.Prepare(connectionString, autoDetect, autoCreate, msg =>
        {
            DbStatus.Message = msg;
            app.Logger.LogInformation("{Message}", msg);
        });
        DbStatus.Ready = true;
        app.Logger.LogInformation("CSDL SportZoneDB đã sẵn sàng.");
    }
    catch (Exception ex)
    {
        DbStatus.Error = ex.Message;
        app.Logger.LogError("Không chuẩn bị được CSDL SportZoneDB: {Message}", ex.Message);
    }
});

app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}");

app.Use(async (context, next) =>
{
    if (DbStatus.Ready) { await next(); return; }
    string err = DbStatus.Error;
    string body = err == null
        ? $"<h1>Đang chuẩn bị cơ sở dữ liệu...</h1><p>{WebUtility.HtmlEncode(DbStatus.Message)}</p>" +
          "<p class=m>Lần chạy đầu có thể mất 20–40 giây (dò SQL Server và tạo CSDL SportZoneDB). Trang sẽ tự tải lại.</p>"
        : $"<h1>Không kết nối được SQL Server</h1><p>{WebUtility.HtmlEncode(err)}</p>" +
          "<ul><li>Cài <b>SQL Server Express LocalDB</b>: Visual Studio Installer → Modify → Individual components.</li>" +
          "<li>Hoặc sửa <code>Data Source</code> trong <code>appsettings.json</code> cho đúng tên máy chủ, rồi chạy lại (F5).</li></ul>";
    context.Response.StatusCode = 503;
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.WriteAsync(
        "<!DOCTYPE html><html lang=vi><head><meta charset=utf-8><title>SportZone</title>" +
        (err == null ? "<meta http-equiv=refresh content=3>" : "") +
        "<style>body{font-family:Segoe UI,Arial,sans-serif;background:#f4f6f8;display:grid;place-items:center;min-height:90vh;margin:0}" +
        "div{background:#fff;padding:32px 40px;border-radius:14px;box-shadow:0 4px 18px rgba(0,0,0,.08);max-width:640px}" +
        "h1{color:#00795a;font-size:1.4rem}.m{color:#6b7785}code{background:#eef2f5;padding:1px 6px;border-radius:5px}</style></head>" +
        $"<body><div>{body}</div></body></html>");
});

app.UseRouting();
var vi = new CultureInfo("vi-VN");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(vi),
    SupportedCultures = new[] { vi },
    SupportedUICultures = new[] { vi }
});

app.UseSession();
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (!context.Request.Path.StartsWithSegments("/Home/Error") &&
        !context.Request.Path.StartsWithSegments("/Home/StatusCode") &&
        context.User.Identity?.IsAuthenticated == true &&
        (context.User.MaKH() is not int maKH || !new TaiKhoanBLL().TaiKhoanConHoatDong(maKH)))
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        context.Session.Clear();
        context.Response.Redirect("/Account/Login?blocked=1");
        return;
    }
    await next();
});
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
