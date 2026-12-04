using Microsoft.AspNetCore.Http;

namespace Atlas.Template.Core.Dtos.AccountDtos
{
    public class RegisterDto
    {
        public string Email { get; set; }

        public string Password { get; set; }

        public string PasswordConfirmation { get; set; }

        public string FirstName { get; set; }

        public string LastName { get; set; }

        public string PhoneNumber { get; set; }

        public IFormFile? UserImage { get; set; }
    }
}
