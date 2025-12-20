using System.ComponentModel.DataAnnotations;

namespace GymProje.WebUI.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "E-Posta alanı zorunludur")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        public string? Email { get; set; } // Boş olabilir (?) işareti ile uyarıyı engelledik

        [Required(ErrorMessage = "Şifre alanı zorunludur")]
        public string? Password { get; set; } // Boş olabilir (?) işareti ile uyarıyı engelledik

        public bool RememberMe { get; set; }
    }
}