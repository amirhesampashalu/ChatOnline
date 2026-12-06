using Application.Interfaces.Context;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Persisnace.Context
{
    public class IdentityDataBaseContext : IdentityDbContext<User, IdentityRole<long>, long>,IIdentityDataBaseContext
    {
        public IdentityDataBaseContext(DbContextOptions<IdentityDataBaseContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<User>().ToTable("Users", "identity");
            builder.Entity<IdentityRole<long>>().ToTable("Roles", "identity");
            builder.Entity<IdentityRoleClaim<long>>().ToTable("RoleClaims", "identity");
            builder.Entity<IdentityUserClaim<long>>().ToTable("UserClaims", "identity");
            builder.Entity<IdentityUserLogin<long>>().ToTable("UserLogins", "identity");
            builder.Entity<IdentityUserRole<long>>().ToTable("UserRoles", "identity");
            builder.Entity<IdentityUserToken<long>>().ToTable("UserTokens", "identity");
        }
    }
}