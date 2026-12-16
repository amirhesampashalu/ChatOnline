using Domain.Entities;
using Infrastracture.IdentityConfigs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persisnace.Context;


namespace Infrastructure.IdentityConfigs
{
    public static class IdentityConfig
    
    {
        public static IServiceCollection AddIdentityService(
            this IServiceCollection services, IConfiguration configuration)
        {
            var connection = configuration.GetConnectionString("SqlServer")
                ?? throw new InvalidOperationException("Connection string 'SqlServer' not found.");

            services.AddDbContext<IdentityDataBaseContext>(option =>
                option.UseSqlServer(connection));

            services.AddIdentity<User, IdentityRole<long>>(options =>
            {
                // ورود با OTP است؛ ایمیل نداریم
                options.User.RequireUniqueEmail = false;

                // شماره موبایل به‌عنوان UserName (فقط ارقام)
                options.User.AllowedUserNameCharacters = "0123456789";

                //// اگر بعداً رمز هم خواستی، این‌ها را تنظیم کن
                //options.Password.RequireDigit = false;
                //options.Password.RequiredLength = 8;
                //options.Password.RequireLowercase = false;
                //options.Password.RequireUppercase = false;
                //options.Password.RequireNonAlphanumeric = false;
                //options.Password.RequiredUniqueChars = 1;

                //options.Lockout.MaxFailedAccessAttempts = 5;
                //options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(30);
            })
                .AddEntityFrameworkStores<IdentityDataBaseContext>()
                .AddDefaultTokenProviders()
                .AddErrorDescriber<CustomrIdentityError>();

            return services;
        }
    }
}