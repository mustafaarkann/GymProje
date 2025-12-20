using GymProje.Data.Context;
using GymProje.Entity.Entities;
using GymProje.WebUI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GymProje.WebUI.Controllers
{
    [Authorize]
    public class AIController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly GeminiService _geminiService;
        private readonly HuggingFaceService _huggingFaceService; // Yeni servisimiz

        public AIController(AppDbContext context, UserManager<AppUser> userManager, GeminiService geminiService, HuggingFaceService huggingFaceService)
        {
            _context = context;
            _userManager = userManager;
            _geminiService = geminiService;
            _huggingFaceService = huggingFaceService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Generate(int age, int weight, int height, string gender, string detailedGoal, bool generateVisual, IFormFile? image)
        {
            // 1. GÖREV: Gemini'ye Metin Yazdırma
            // Prompt'u sadeleştirdik, çünkü görsel işini artık biz yapıyoruz.
            string userPrompt = $@"
                Sen uzman bir fitness koçusun.
                Kullanıcı Profili: {age} yaş, {gender}, {height}cm, {weight}kg.
                Hedef: ""{detailedGoal}""
                
                Görevin: Bu kişiye özel, HTML formatında (h3, ul, li kullanarak) bilimsel bir antrenman ve beslenme programı hazırla.
                Sadece içeriği ver, ekstra sohbet etme.
                ";

            // Gemini işlemini başlat (await etmiyoruz, o arkada çalışırken biz resmi halledelim)
            var textTask = _geminiService.AnalyzeAsync(userPrompt, image);

            // 2. GÖREV: Hugging Face ile Resim Üretme (Eğer istendiyse)
            string imageHtml = "";

            if (generateVisual)
            {
                // Hugging Face İngilizce anlar. Basit bir şablon ile kullanıcı hedefinden prompt üretiyoruz.
                // Not: Burası çok daha gerçekçi sonuçlar verir.
                string imagePrompt = $"Cinematic shot of a {gender} fitness model, {detailedGoal}, highly detailed, 8k, dramatic lighting, gym atmosphere, photorealistic, 85mm lens, sharp focus";

                // Hugging Face servisine gidiyoruz
                var base64Image = await _huggingFaceService.GenerateImageBase64Async(imagePrompt);

                if (base64Image != null)
                {
                    // Resim geldiyse HTML içine gömüyoruz
                    imageHtml = $@"
                    <div class='generated-image-container'>
                        <h4><i class='fas fa-camera-retro'></i> SDXL VİZYONU</h4>
                        <img src='{base64Image}' class='ai-generated-photo' alt='SDXL Generated Vision' />
                        <p class='image-caption'>* Bu görsel Stable Diffusion XL motoruyla sizin için üretilmiştir.</p>
                    </div>";
                }
                else
                {
                    // Model yükleniyorsa veya hata verdiyse
                    imageHtml = "<div class='text-warning text-center mt-4 p-3 border border-warning rounded'>* Görsel şu an oluşturulamadı (Model yükleniyor olabilir), lütfen tekrar deneyin.</div>";
                }
            }

            // 3. SONUÇLARI BİRLEŞTİR
            string aiTextResponse = await textTask; // Gemini'nin bitmesini bekle
            string finalResponse = aiTextResponse + imageHtml; // Resmi metnin altına ekle

            // 4. VERİTABANINA KAYDET
            var user = await _userManager.GetUserAsync(User);
            var plan = new AIWorkoutPlan
            {
                AppUserId = user.Id,
                UserPrompt = $"Yaş:{age}, Kilo:{weight}, Hedef:{detailedGoal}, Görsel:{(generateVisual ? "Var" : "Yok")}",
                AIResponse = finalResponse,
                CreatedDate = DateTime.Now
            };

            _context.AIWorkoutPlans.Add(plan);
            await _context.SaveChangesAsync();

            return RedirectToAction("Result", new { id = plan.Id });
        }

        public async Task<IActionResult> Result(int id)
        {
            var plan = await _context.AIWorkoutPlans.FindAsync(id);
            if (plan == null) return NotFound();
            return View(plan);
        }
    }
}