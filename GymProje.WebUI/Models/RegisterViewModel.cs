using System.ComponentModel.DataAnnotations;

namespace GymProje.WebUI.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Ad alanı zorunludur")]
        public string? FirstName { get; set; }  // Name -> FirstName oldu

        [Required(ErrorMessage = "Soyad alanı zorunludur")]
        public string? LastName { get; set; }   // Surname -> LastName oldu

        [Required(ErrorMessage = "E-Posta alanı zorunludur")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Şifre alanı zorunludur")]
        public string? Password { get; set; }

        [Required(ErrorMessage = "Şifre tekrar alanı zorunludur")]
        [Compare("Password", ErrorMessage = "Şifreler uyuşmuyor")]
        public string? ConfirmPassword { get; set; }
    }
}