using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using vize_proje_ödevi_20_.Veri;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF Ücretsiz Topluluk Lisansı Aktivasyonu
QuestPDF.Settings.License = LicenseType.Community;

builder.Services.AddControllersWithViews();

// Entity Framework Core - SQL Server LocalDB bağlantısı
builder.Services.AddDbContext<VeriTabaniBaglantisi>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("VarsayilanBaglanti")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Kimlik/GirisYap";
        options.AccessDeniedPath = "/Kimlik/ErisimReddedildi";
    });

var app = builder.Build();

// Veritabanını oluştur ve başlangıç verilerini (Seed Data) yükle
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VeriTabaniBaglantisi>();
    VeriBaslatici.Baslat(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/AnaSayfa/Hata");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=AnaSayfa}/{action=Index}/{id?}");

app.Run();
