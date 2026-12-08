using Atlas.Template.Core.Constants;
using Atlas.Template.Core.Dtos.AppUserDtos;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Mapster;
using Microsoft.AspNetCore.Identity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Services.Mappings
{
    /// <summary>
    /// Maps a user to its API representation and resolves the stored image name
    /// to a URL for the storage destination the caller selected.
    /// </summary>
    public static class UserDetailsMapping
    {
        public static async Task<UserDetailsDto> ToDetailsDtoAsync(
            this AppUser user,
            IFileStorage storage,
            UserManager<AppUser> userManager,
            CancellationToken cancellationToken = default)
        {
            var dto = user.Adapt<UserDetailsDto>();
            dto.Roles = (await userManager.GetRolesAsync(user)).ToList();
            dto.ImageUrl = string.IsNullOrWhiteSpace(user.Image)
                ? null
                : await storage.GetUrlAsync(user.Image, StorageFolders.UserImages, cancellationToken);

            return dto;
        }
    }
}
