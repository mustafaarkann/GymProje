using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GymProje.WebUI.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        // Constructor'ı güncelledik: Anahtarı kodun içinden değil, ayar dosyasından okuyor.
        public GeminiService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;

            // Anahtarı appsettings.json dosyasındaki "Gemini:ApiKey" kısmından alıyor
            _apiKey = configuration["Gemini:ApiKey"];

            if (string.IsNullOrEmpty(_apiKey))
            {
                throw new Exception("API Key bulunamadı! Lütfen appsettings.json dosyasını kontrol edin.");
            }
        }

        public async Task<string> AnalyzeAsync(string userPrompt, IFormFile? imageFile)
        {
            // İSTEĞİN ÜZERİNE: Model sürümü 'gemini-2.5-flash' olarak ayarlandı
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
                            mime_type = imageFile.ContentType,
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
                    // Büyük/Küçük harf duyarlılığını kaldırdık
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var result = JsonSerializer.Deserialize<GeminiResponse>(responseString, options);

                    return result?.Candidates?[0]?.Content?.Parts?[0]?.Text ?? "Yapay zeka boş bir cevap döndürdü.";
                }
                else
                {
                    return $"API HATASI! Kod: {response.StatusCode} | Detay: {responseString}";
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
        public List<Candidate>? Candidates { get; set; }
    }
    public class Candidate
    {
        [JsonPropertyName("content")]
        public Content? Content { get; set; }
    }
    public class Content
    {
        [JsonPropertyName("parts")]
        public List<Part>? Parts { get; set; }
    }
    public class Part
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}