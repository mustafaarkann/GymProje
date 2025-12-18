using GymProje.Data.Context;
using GymProje.Entity.Entities;
using GymProje.WebUI.Services; // GeminiService'i kullanmak için
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymProje.WebUI.Controllers
{
    [Authorize] // Sadece üyeler girebilir
    public class AIController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly GeminiService _geminiService; // Yeni ekledik

        // Constructor'da servisi içeri alıyoruz (Dependency Injection)
        public AIController(AppDbContext context, UserManager<AppUser> userManager, GeminiService geminiService)
        {
            _context = context;
            _userManager = userManager;
            _geminiService = geminiService;
        }

        // 1. TALEP FORMU (GET)
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // 2. GEÇMİŞ RAPORLAR (GET)
        public async Task<IActionResult> History()
        {
            var user = await _userManager.GetUserAsync(User);
            var plans = await _context.AIWorkoutPlans
                .Where(x => x.AppUserId == user.Id)
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            return View(plans);
        }

        // 3. AI PLAN OLUŞTURMA (POST) - ARTIK FOTOĞRAF DA ALIYOR
        [HttpPost]
        public async Task<IActionResult> GeneratePlan(int age, int weight, int height, string goal, string gender, IFormFile? photo)
        {
            // 1. Yapay Zeka için "Prompt" (İstek Cümlesi) Hazırlıyoruz
            string userPrompt = $@"
                Sen uzman bir spor koçu ve diyetisyensin.
                Kullanıcı Analizi İçin Bilgiler:
                - Yaş: {age}
                - Kilo: {weight} kg
                - Boy: {height} cm
                - Cinsiyet: {gender}
                - Temel Hedef: {goal}
                
                Eğer ekte bir vücut fotoğrafı varsa, vücut tipini (Ektomorf, Mezomorf, Endomorf) analiz et.
                Bu verilere dayanarak; kişiye özel, motive edici, madde madde (HTML listeleri kullanarak) bir antrenman ve beslenme tavsiyesi hazırla. 
                Cevabı HTML formatında (h3, strong, ul, li etiketleri ile) ver. Markdown (```html) kullanma, direkt HTML ver.";

            // 2. Gemini Servisini Çağırıyoruz (Gerçek Analiz Başlıyor...)
            // Fotoğraf varsa onu da gönderiyoruz.
            string aiResponse = await _geminiService.AnalyzeAsync(userPrompt, photo);

            // 3. Sonucu Veritabanına Kaydet
            var user = await _userManager.GetUserAsync(User);
            var plan = new AIWorkoutPlan
            {
                AppUserId = user.Id,
                UserPrompt = $"Yaş:{age}, Kilo:{weight}, Hedef:{goal}, Fotoğraf:{(photo != null ? "Var" : "Yok")}",
                AIResponse = aiResponse,
                CreatedDate = DateTime.Now
            };

            _context.AIWorkoutPlans.Add(plan);
            await _context.SaveChangesAsync();

            // 4. Sonuç Ekranına Git
            return RedirectToAction("Result", new { id = plan.Id });
        }

        // 4. SONUÇ EKRANI
        public async Task<IActionResult> Result(int id)
        {
            var plan = await _context.AIWorkoutPlans.FindAsync(id);
            if (plan == null) return NotFound();
            return View(plan);
        }
    }
}