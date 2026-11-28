using Atlas.Template.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;

namespace Atlas.Template.Infrastructure.ModelsConfig
{
    public class AppUserConfig : IEntityTypeConfiguration<AppUser>
    {
        public void Configure(EntityTypeBuilder<AppUser> builder)
        {
            // RegistrationTimestamp is set by the application (see AppUser) instead of
            // a provider-specific SQL default, so the model works on every provider.
        }
    }
}
