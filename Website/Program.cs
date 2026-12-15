using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Serilog;
using Shared.Configurations.JWT;
using Shared.Data.Context;
using Shared.Data.Entities.Identity;
using Shared.Data.Seeders;
using Shared.DTOs.Auth;
using Shared.DTOs.Identity;
using Shared.Extensions;
using Shared.Helpers;
using Shared.Interfaces.AuthServices;
using Shared.Interfaces.Banner;
using Shared.Interfaces.Caches;
using Shared.Interfaces.Cart;
using Shared.Interfaces.Chat;
using Shared.Interfaces.Checkout;
using Shared.Interfaces.Core;
using Shared.Interfaces.IdentityServices;
using Shared.Interfaces.Log;
using Shared.Interfaces.Marketing;
using Shared.Interfaces.Media;
using Shared.Interfaces.Notification;
using Shared.Interfaces.Order;
using Shared.Interfaces.Payment;
using Shared.Interfaces.Shipping;
using Shared.Interfaces.User;
using Shared.Interfaces.Wishlist;
using Shared.Middlewares;
using Shared.Resources;
using Shared.Services;
using Shared.Services.Authentication;
using Shared.Services.Banner;
using Shared.Services.Caches;
using Shared.Services.Cart;
using Shared.Services.Chat;
using Shared.Services.Checkout;
using Shared.Services.Customer;
using Shared.Services.Email;
using Shared.Services.Log;
using Shared.Services.Marketing;
using Shared.Services.Media;
using Shared.Services.Notification;
using Shared.Services.Order;
using Shared.Services.Payment;
using Shared.Services.Product;
using Shared.Services.Shipping;
using Shared.Services.User;
using Shared.Services.Wishlist;
using Shared.AppSetting;
using Shared.UserValidation.Interface;
using Shared.UserValidation.Sevices;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Host.UseSerilog();
var services = builder.Services;
var configuration = builder.Configuration;

//Windows: thường sử dụng thư mục profile người dùng.
//Linux: thường sử dụng thư mục trong $HOME/.aspnet/DataProtection-Keys.
//Docker/container: phụ thuộc môi trường và cấu hình container.
var dataProtectionPath = builder.Environment.IsProduction()
    ? "/app/keys"
    : Path.Combine(builder.Environment.ContentRootPath, "DataProtection-Keys");

Directory.CreateDirectory(dataProtectionPath);

services.AddDataProtection()
    .SetApplicationName("Caterin")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath));

// Add services to the container.
//var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
services.AddHttpContextAccessor();

services.AddSingleton<LogQueue>();
services.AddSingleton<ILogPipeline, LogPipeline>();

services.AddScoped<IActivityLogger, ActivityLogger>();
services.AddScoped<ISecurityLogger, SecurityLogger>();
services.AddScoped<ILogSafetyService, LogSafetyService>();

services.Configure<LogWorkerOptions>(builder.Configuration.GetSection("LogWorker"));
Console.WriteLine(">>> REGISTER LogBackgroundWorker");
services.AddHostedService<LogBackgroundWorker>();

services.AddScoped<AuditInterceptor>();

services.AddDbContext<AppDbContext>((sp, options) => {
    options.UseNpgsql(connectionString);
    options.AddInterceptors(sp.GetRequiredService<AuditInterceptor>());
    //options.EnableSensitiveDataLogging();
    //options.LogTo(
    //   Console.WriteLine,
    //   new[]
    //   {
    //        DbLoggerCategory.Database.Command.Name
    //   },
    //   LogLevel.Information);
});
services.AddDatabaseDeveloperPageExceptionFilter();

services.AddIdentity<AppUser, AppRole>(options =>
{
    // Password policy
    options.Password.RequiredLength = 12; //length
    options.Password.RequiredUniqueChars = 4; //4 char different
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;

    // User
    options.User.RequireUniqueEmail = true;

    // Lockout
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;

    // Token
    options.Tokens.EmailConfirmationTokenProvider = "EmailConfirmation";
}).AddEntityFrameworkStores<AppDbContext>()
    .AddTokenProvider<EmailConfirmationTokenProvider<AppUser>>("EmailConfirmation")
    .AddDefaultTokenProviders();
services.Configure<CookieAuthenticationOptions>(
    IdentityConstants.ExternalScheme,
    options =>
    {
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.SlidingExpiration = false;

        options.Cookie.Name = "Caterin.External";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });
services.AddAuthentication()
    .AddGoogle(options =>
    {
        options.ClientId = configuration["Authentication:Google:ClientId"]!;
        options.ClientSecret = configuration["Authentication:Google:ClientSecret"]!;
        //options.SaveTokens = true;
        options.ClaimActions.MapJsonKey("picture", "picture");
        options.ClaimActions.MapJsonKey("email_verified", "verified_email");
        options.ClaimActions.MapJsonKey("google_hd", "hd");
    })
    .AddFacebook(options =>
    {
        options.AppId = configuration["Authentication:Facebook:AppId"]!;
        options.AppSecret = configuration["Authentication:Facebook:AppSecret"]!;

        //options.SaveTokens = true;
    });
//setup timelife confirm email: 24h
services.Configure<EmailConfirmationTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(24);
});

//setup timelife confirm còn lại như change pass, reset pass: 15'
services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromMinutes(15);
});

services.AddOptions<JwtSetting>().Bind(builder.Configuration.GetSection("JwtSetting"))
    .Validate(s => !string.IsNullOrWhiteSpace(s.SecretKey), "Jwt SecretKey missing").ValidateOnStart();
services.AddScoped<IJwtService, JwtService>();
services.AddScoped<IAuthService, AuthService>();
services.AddScoped<IRefreshTokenService, RefreshTokenService>();
services.AddScoped<IModuleService, ModuleService>();
services.AddScoped<IRoleService, RoleService>();
services.AddScoped<IPermissionService, PermissionService>();
services.AddScoped<ILevelAuthorizationService, LevelAuthorizationService>();

services.AddScoped<ICurrentUserService, CurrentUserService>();
services.AddScoped<IUserService, UserService>();
services.AddScoped<IMenuService, MenuService>();

services.AddScoped<IEmailSender, EmailSender>();
services.AddScoped<IEmailTemplateService, EmailTemplateService>();
services.AddScoped<IEmailActionService, EmailActionService>();
services.AddScoped<IUserEmailService, UserEmailService>();

services.AddScoped<IRoutePermissionService, RoutePermissionService>();
services.AddScoped<IRoutePermissionCache, RoutePermissionCache>();

services.AddScoped<IRefreshTokenValidator, RefreshTokenValidator>();
services.AddScoped<IPermissionVersionValidator, PermissionVersionValidator>();
services.AddScoped<Shared.UserValidation.Interface.ISecurityStampValidator, Shared.UserValidation.Sevices.SecurityStampValidator>();
services.AddScoped<IUserValidationService, UserValidationService>();
services.AddScoped<IUserStatusValidator, UserStatusValidator>();

services.Configure<MediaStorageOptions>(builder.Configuration.GetSection("MediaStorage"));
services.AddScoped<IMediaService, MediaService>();

services.AddScoped<IProductService, ProductService>();
services.AddScoped<IOrderService, OrderService>();
services.AddScoped<ICustomerService, CustomerService>();

services.AddSignalR();
services.AddScoped<IChatAuthorizationService, ChatAuthorizationService>();
services.AddScoped<IChatConversationService, ChatConversationService>();
services.AddScoped<IChatMessageService, ChatMessageService>();
services.AddScoped<IChatLabelService, ChatLabelService>();
services.AddScoped<IChatAttachmentService, ChatAttachmentService>();

services.AddScoped<IChatRealtimeNotifier, ChatRealtimeNotifier>();
services.AddSingleton<IChatPresenceService, ChatPresenceService>();

services.AddScoped<IBannerService, BannerService>();
services.AddScoped<ICouponService, CouponService>();
services.AddScoped<IPromotionService, PromotionService>();
services.AddScoped<IFlashSaleService, FlashSaleService>();

services.AddScoped<ICartService, CartService>();
services.AddScoped<IWishlistService, WishlistService>();

services.AddScoped<ICheckoutPricingService, CheckoutPricingService>();
services.AddScoped<IReturnRequestService, ReturnRequestService>();
services.AddScoped<IPaymentService, PaymentService>();
services.AddScoped<IVnPayService, VnPayService>();

services.AddScoped<IShippingAddressService, ShippingAddressService>();

var useRedis = builder.Configuration.GetValue<bool>("Cache:UseRedis");
if (useRedis)
    services.AddSingleton<IAppCache, RedisCache>();
else
    services.AddSingleton<IAppCache, AppMemoryCache>();
services.Configure<CacheSettings>(builder.Configuration.GetSection("CacheSettings"));

services.AddJwtConfiguration(builder.Configuration);
services.AddPermissionAuthorization();
services.AddControllersWithViews().AddViewLocalization()
    .AddDataAnnotationsLocalization(options =>
    {
        options.DataAnnotationLocalizerProvider = (type, factory) =>
            factory.Create(typeof(SharedResource));
    }); ;
services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Login, Register, External Login
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Forgot Password, Reset Password, Change Password
    options.AddPolicy("password", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Connect / Disconnect external accounts
    options.AddPolicy("account-linking", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

//SETTING APP
services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));

var app = builder.Build();

var options = new ForwardedHeadersOptions
{
    ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto
};

//options.KnownNetworks.Clear();

//// Chỉ thêm IP Nginx thực tế nếu biết địa chỉ proxy.
// Ví dụ Nginx và ASP.NET Core cùng máy:
options.KnownProxies.Clear(); //options.KnownProxies.Add(IPAddress.Parse("127.0.0.1")); thay bằng proxi nginx

app.UseForwardedHeaders(options);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
    app.UseDeveloperExceptionPage();
}
else
{
    //app.UseExceptionHandler("/Home/Error");

    //app.UseExceptionHandler("/StatusCode/500");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}


app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseExceptionHandler("/StatusCode/500");
app.UseStatusCodePagesWithReExecute("/StatusCode/{0}");

app.UseHttpsRedirection();  
app.UseStaticFiles();
app.UseRouting();

app.UseSecurityHeaders();

app.UseMiddleware<RefreshTokenMiddleware>();

app.UseAuthentication();
// Rate Limiting
app.UseRateLimiter();

app.UseMiddleware<AdminAccessMiddleware>();

app.UsePermissionMiddleware(); // use app.UseMiddleware<PermissionMiddleware>(); nếu không cần extension

app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var servicesProvider = scope.ServiceProvider;
    var context = servicesProvider.GetRequiredService<AppDbContext>();
    await context.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(servicesProvider);
}
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/admin", StringComparison.OrdinalIgnoreCase) && context.Request.Path.Value?.TrimEnd('/') == "/admin")
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            context.Response.Redirect("/admin/dashboard");
        }
        else
        {
            context.Response.Redirect("/admin/auth/login");
        }

        return;
    }

    await next();
});

var uploadPath = "/app/uploads";

Directory.CreateDirectory(uploadPath);

app.UseStaticFiles();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadPath),
    RequestPath = "/uploads"
});

app.MapHub<ChatHub>("/hubs/chat");

app.MapControllerRoute(
    name: "admin_area",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}"
);
app.MapControllerRoute(
name: "default",
pattern: "{controller=Home}/{action=Index}/{id?}");

app.Lifetime.ApplicationStarted.Register(() =>
{
    _ = Task.Run(async () =>
    {
        using var scope = app.Services.CreateScope();
        //var module = scope.ServiceProvider.GetRequiredService<IModuleService>();
        //await module.SyncModulesAsync();
        //var permission = scope.ServiceProvider.GetRequiredService<IPermissionService>();
        //await permission.SyncPermissionsAsync();

        var service = scope.ServiceProvider.GetRequiredService<IRoutePermissionService>();

        await service.SyncAsync();
    });
});
//app.Run();

try
{
    Log.Information("Application starting");
    //var secret = CommonHelper.Generate();
    //Log.Information(secret);

    //var hasher = new PasswordHasher<AppUser>();

    //var user = new AppUser
    //{
    //    Id = "test"
    //};

    //var hash = hasher.HashPassword(user, "PASS_NEW_TEST");

    //Console.WriteLine(hash);
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}