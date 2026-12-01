using System.ComponentModel.DataAnnotations;

namespace MyLittleRPG_Etape5.Models.DTO
{
    public class RegisterDTO
    {
        [Required, EmailAddress, MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(8), MaxLength(100)]
        public string MotDePasse { get; set; } = string.Empty;

        [Required, MaxLength(45)]
        public string Pseudo { get; set; } = string.Empty;
    }

    public class LoginDTO
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string MotDePasse { get; set; } = string.Empty;
    }
}