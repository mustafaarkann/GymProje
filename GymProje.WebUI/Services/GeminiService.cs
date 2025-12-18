using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GymProje.WebUI.Services
{
    public class GeminiService
    {
        // 1. API KEY'İNİ BURAYA YAPIŞTIR (Boşluk olmasın!)
        private readonly string _apiKey = "AIzaSyBmgfdlBNqwXxxOv3Uf2y7GDsaKzFcI6Vg";

        private readonly HttpClient _httpClient;

        public GeminiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<string> AnalyzeAsync(string userPrompt, IFormFile? imageFile)
        {
            // GÜNCELLEME BURADA: Senin listendeki EN GÜNCEL modeli seçtik: 'gemini-2.5-flash'
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_apiKey}";

            var parts = new List<object>();

            // 1. Metin Kısmı
            parts.Add(new { text = userPrompt });

            // 2. Resim Kısmı (Varsa)
            if (imageFile != null && imageFile.Length > 0)
            {
                using (var ms = new MemoryStream())
                {
                    await imageFile.CopyToAsync(ms);
                    byte[] imageBytes = ms.ToArray();
                    string base64Image = Convert.ToBase64String(imageBytes);

                    parts.Add(new
                    {
                        inline_data = new
                        {
                            mime_type = "image/jpeg",
                            data = base64Image
                        }
                    });
                }
            }

            var payload = new
            {
                contents = new[]
                {
                    new { parts = parts }
                }
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(url, content);
                var responseString = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<GeminiResponse>(responseString);
                    return result?.Candidates?[0]?.Content?.Parts?[0]?.Text ?? "Cevap boş döndü.";
                }
                else
                {
                    // Hata olursa mesajı görelim
                    return $"API HATASI! Kod: {response.StatusCode} | Mesaj: {responseString}";
                }
            }
            catch (Exception ex)
            {
                return $"SİSTEM HATASI: {ex.Message}";
            }
        }
    }

    // --- MODELLER ---
    public class GeminiResponse
    {
        [JsonPropertyName("candidates")]
        public List<Candidate> Candidates { get; set; }
    }
    public class Candidate
    {
        [JsonPropertyName("content")]
        public Content Content { get; set; }
    }
    public class Content
    {
        [JsonPropertyName("parts")]
        public List<Part> Parts { get; set; }
    }
    public class Part
    {
        [JsonPropertyName("text")]
        public string Text { get; set; }
    }
}