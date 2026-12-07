using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PurchaseManagement.API.Middleware;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Core.Validators.Supplier;
using PurchaseManagement.Infrastructure.Data;
using PurchaseManagement.Infrastructure.Repositories;
using PurchaseManagement.Infrastructure.Services;
using PurchaseManagement.Shared.Configurations;
using Serilog;
using System.Text;

var builder = WebApplication.CreateBuilder(args);


builder.Host.UseSerilog((context, services, configuration) =>
{

    configuration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext();

});



// Add services to the container.

builder.Services.AddScoped<FluentValidationActionFilter>();

builder.Services.AddControllers(options =>
{
    options.Filters.AddService<FluentValidationActionFilter>();
});

builder.Services.AddValidatorsFromAssemblyContaining<CreateSupplierRequestValidator>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

var jwtSettings =
    builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>();

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,

                ValidateAudience = true,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtSettings!.Issuer,

                ValidAudience = jwtSettings.Audience,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            jwtSettings.Secret)),

                ClockSkew = TimeSpan.Zero
            };
    });


builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdmin",
        policy => policy.RequireRole("Admin"));

    options.AddPolicy("RequirePurchaseManager",
        policy => policy.RequireRole("Admin", "PurchaseManager"));

    options.AddPolicy("RequireBuyerOrAbove",
        policy => policy.RequireRole(
            "Admin",
            "PurchaseManager",
            "Buyer"));

    options.AddPolicy("RequireWarehouseOrAbove",
        policy => policy.RequireRole(
            "Admin",
            "PurchaseManager",
            "Warehouse"));
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Purchase Management API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập Access Token."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});



builder.Services.AddDbContext<PurchaseManagementDBContext>(options =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<IRefreshTokenRepository,RefreshTokenRepository>();

builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<IMaterialService, MaterialService>();

builder.Services.AddScoped<IMaterialRepository, MaterialRepository>();

builder.Services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();

builder.Services.AddScoped<IQuotationRepository, QuotationRepository>();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IPasswordService, PasswordService>();

builder.Services.AddScoped<ISupplierService, SupplierService>();

builder.Services.AddScoped<IQuotationService, QuotationService>();

builder.Services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();

builder.Services.AddScoped<IGoodsReceiptService, GoodsReceiptService>();

builder.Services.AddScoped<IReportService, ReportService>();

var app = builder.Build();

app.UseGlobalExceptionMiddleware();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseRequestResponseLoggingMiddleware();

app.UseAuthorization();

app.MapControllers();

app.Run();
