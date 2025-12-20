using GymProje.Entity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GymProje.WebUI.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;

        // EKLEME 1: Rol işlemleri için RoleManager'ı da çağırmamız lazım
        private readonly RoleManager<IdentityRole> _roleManager;

        // Constructor güncellendi
        public AccountController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager; // Bunu buraya bağladık
        }

        // 1. LOGIN SAYFASINI GÖSTER (GET)
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // 2. LOGIN İŞLEMİNİ YAP (POST)
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            // Kullanıcıdan gelen verileri kontrol et
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Lütfen e-posta ve şifre giriniz.";
                return View();
            }

            // Giriş yapmayı dene
            var result = await _signInManager.PasswordSignInAsync(email, password, false, false);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByEmailAsync(email);

                // --- ÖZEL KOD BAŞLANGICI ---
                // Eğer giriş yapan senin mail adresinse, sistem otomatik Admin yapsın.
                if (email == "b231210089@gmail.com")
                {
                    // 1. Veritabanında "Admin" rolü yoksa oluştur
                    if (!await _roleManager.RoleExistsAsync("Admin"))
                    {
                        await _roleManager.CreateAsync(new IdentityRole("Admin"));
                    }

                    // 2. Senin kullanıcıda "Admin" rolü yoksa ekle
                    if (!await _userManager.IsInRoleAsync(user, "Admin"))
                    {
                        await _userManager.AddToRoleAsync(user, "Admin");

                        // Rolü yeni verdik, sistemin algılaması için çık-gir yapıyoruz
                        await _signInManager.SignOutAsync();
                        await _signInManager.SignInAsync(user, false);
                    }

                    // 3. Seni direkt Admin paneline fırlat
                    return RedirectToAction("Index", "Admin");
                }
                // --- ÖZEL KOD BİTİŞİ ---

                // Eğer başka bir admin giriş yaparsa o da panele gitsin
                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                // Normal üyeler Ana Sayfaya
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "E-posta veya şifre hatalı!";
            return View();
        }

        // 3. ÇIKIŞ YAP (LOGOUT)
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync(); // Çerezi siler
            return RedirectToAction("Index", "Home");
        }

        // 4. KAYIT SAYFASI (GET)
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // 5. KAYIT İŞLEMİ (POST)
        [HttpPost]
        public async Task<IActionResult> Register(string firstName, string lastName, string email, string password)
        {
            // 1. Basit Validasyonlar
            if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName) ||
                string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Lütfen tüm alanları doldurunuz.";
                return View();
            }

            // 2. Yeni Kullanıcı Nesnesi Oluştur
            var newUser = new AppUser
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                UserName = email, // Kullanıcı adı e-posta olsun
                EmailConfirmed = true, // Onaylı varsayalım
                BirthDate = DateTime.Now.AddYears(-20)
            };

            // 3. Identity Kütüphanesi ile Kaydet
            var result = await _userManager.CreateAsync(newUser, password);

            if (result.Succeeded)
            {
                // 4. BAŞARILIYSA: Otomatik "Member" rolü ata

                // Eğer Member rolü sistemde hiç yoksa önce oluştur
                if (!await _roleManager.RoleExistsAsync("Member"))
                {
                    await _roleManager.CreateAsync(new IdentityRole("Member"));
                }

                await _userManager.AddToRoleAsync(newUser, "Member");

                // 5. Giriş Yaptır ve Ana Sayfaya Gönder
                await _signInManager.SignInAsync(newUser, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            // Hata varsa
            foreach (var error in result.Errors)
            {
                ViewBag.Error += error.Description + " ";
            }

            return View();
        }
    }
}