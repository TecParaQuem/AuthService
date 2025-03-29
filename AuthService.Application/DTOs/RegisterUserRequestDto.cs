namespace AuthService.Application.DTOs
{
    public class RegisterUserRequestDto
    {
        public string Email { get; set; }
        public string Password { get; set; }       
        public string UserName { get; set; }
    }
}
