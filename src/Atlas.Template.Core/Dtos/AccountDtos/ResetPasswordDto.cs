namespace Atlas.Template.Core.Dtos.AccountDtos
{
    public class ResetPasswordDto
    {
        public string Token { get; set; }

        public string UserId { get; set; }

        public string NewPassword { get; set; }

        public string NewPasswordConfirmation { get; set; }
    }
}
