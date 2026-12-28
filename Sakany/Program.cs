using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Services;
using Sakany.Repositories;

namespace Sakany
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ── MVC ───────────────────────────────────────
            builder.Services.AddControllersWithViews();

            // ── DATABASE ──────────────────────────────────
            string activeConnectionName = builder.Configuration["ActiveConnection"]
                ?? throw new InvalidOperationException("'ActiveConnection' is missing from appsettings.json");

            string connectionString = builder.Configuration.GetConnectionString(activeConnectionName)
                ?? throw new InvalidOperationException($"Connection string '{activeConnectionName}' not found in appsettings.json");

            builder.Services.AddDbContext<SakanyDbContext>(options =>
                options.UseSqlServer(connectionString));

            // ── SESSION ───────────────────────────────────
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(8);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.Name = ".Sakany.Session";
            });
            builder.Services.AddHttpContextAccessor();

            // ── PDF ───────────────────────────────────────
            builder.Services.AddSingleton(typeof(IConverter),
                new SynchronizedConverter(new PdfTools()));

            // ── CUSTOM SERVICES ───────────────────────────
           	builder.Services.AddScoped<IPdfService, PdfService>();
	     	builder.Services.AddScoped<IEmailService, EmailService>();
 		builder.Services.AddScoped<IRentalRequestService, RentalRequestService>();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.AddScoped<IWishlistService, WishlistService>();
		builder.Services.AddScoped<IAmenityService, AmenityService>();
		builder.Services.AddScoped<IContractService, ContractService>();
		builder.Services.AddScoped<IMessageService, MessageService>();	
		builder.Services.AddScoped<IReviewService, ReviewService>();
		builder.Services.AddScoped<IReportService, ReportService>();
		builder.Services.AddScoped<IUserService, UserService>();
		builder.Services.AddScoped<IAccountService, AccountService>();
		builder.Services.AddScoped<IPropertyService, PropertyService>();
		builder.Services.AddScoped<IStatisticsService, StatisticsService>();	
		builder.Services.AddScoped<IWishlistRepository, WishlistRepository>();

            // ─────────────────────────────────────────────
            var app = builder.Build();
            // ─────────────────────────────────────────────

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseSession();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}