using Microsoft.EntityFrameworkCore;
using NeoCinema.Data;
using NeoCinema.Data.Services;

var builder = WebApplication.CreateBuilder(args);

//Connect to database SQL Server Admin
builder.Services.AddDbContext<NeoCinema.Data.NeoCinemaDBContext>(options =>
    options.UseSqlServer(builder.Configuration["ConnectionStrings:NeoCinemaDBContext"]));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ICinemaService, CinemaService>();

// Session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "admin",
    pattern: "Admin/{action=Dashboard}/{id?}",
    defaults: new { controller = "Admin" });




app.Run();
