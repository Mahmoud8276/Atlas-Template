using Atlas.Template.Core.Dtos;
using Atlas.Template.Core.Dtos.AppUserDtos;
using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Services.IServices;
using Atlas.Template.Services.Mappings;
using Atlas.Template.Services.Responses;
using Atlas.Template.Services.SpecificationParams;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Atlas.Template.Services.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IFileStorage _userImages;

        public UserService(UserManager<AppUser> userManager, IStorageResolver storageResolver)
        {
            _userManager = userManager;
            _userImages = storageResolver.Get(StorageVendor.Local, StorageVisibility.Public);
        }

        public async Task<Response> GetAllAsync(UserSpecParams specParams)
        {
            var usersCount = await _userManager.Users.Where(user =>
            string.IsNullOrEmpty(specParams.UserName) ||
            (user.FirstName + ' ' + user.LastName).ToLower().Contains(specParams.UserName.ToLower())
            ).CountAsync();

            var users = await _userManager.Users.AsQueryable().Where(user =>
            string.IsNullOrEmpty(specParams.UserName) ||
            (user.FirstName + ' ' + user.LastName).ToLower().Contains(specParams.UserName.ToLower())
            ).Skip((specParams.PageIndex - 1) * specParams.PageSize)
            .Take(specParams.PageSize)
            .ToListAsync();

            var usersData = new List<UserDetailsDto>(users.Count);
            foreach (var user in users)
                usersData.Add(await user.ToDetailsDtoAsync(_userImages, _userManager));

            var pagination = new Pagination(
                specParams.PageIndex,
                specParams.PageSize,
                usersCount,
                usersData
                );

            return Response.Success(data: pagination);
        }

        public async Task<Response> GetByIdAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
                return Response.NotFound(message: "User not found");

            var userData = await user.ToDetailsDtoAsync(_userImages, _userManager);
            return Response.Success(data: userData);
        }
    }
}
