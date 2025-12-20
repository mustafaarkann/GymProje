using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace GymProje.WebUI.Services
{
    public class HuggingFaceService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        // Dünyanın en iyi açık kaynaklı görüntü modellerinden biri: Stable Diffusion XL 1.0
        private const string ModelUrl = "https://api-inference.huggingface.co/models/stabilityai/stable-diffusion-xl-base-1.0";

        public HuggingFaceService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            // Anahtarı appsettings.json'dan çekiyoruz
            _apiKey = configuration["HuggingFace:ApiKey"];

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        }

        public async Task<string?> GenerateImageBase64Async(string prompt)
        {
            try
            {
                var payload = new { inputs = prompt };
                var jsonPayload = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(ModelUrl, content);

                // Model bazen "Is Loading" hatası verebilir, bu durumda null döneriz
                if (!response.IsSuccessStatusCode)
                {
                    // Hata detayını konsola yazalım (debug için)
                    var error = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Hugging Face Hatası: {error}");
                    return null;
                }

                // Gelen veri resim dosyasıdır (byte array)
                byte[] imageBytes = await response.Content.ReadAsByteArrayAsync();

                // Bunu HTML'de göstermek için Base64 formatına çeviriyoruz
                string base64String = Convert.ToBase64String(imageBytes);
                return $"data:image/jpeg;base64,{base64String}";
            }
            catch
            {
                return null;
            }
        }
    }
}