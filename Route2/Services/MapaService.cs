using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using Route2.Models;

namespace Route2.Services
{
    public class MapaService
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "http://routeips.runasp.net/api/Mapa";

        public MapaService()
        {
            _httpClient = new HttpClient();
        }

        public async Task<List<LocalItem>> GetLocalsAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<List<LocalItem>>($"{BaseUrl}/locais");
            return response ?? new List<LocalItem>();
        }

        public async Task<List<SubLocalItem>> GetSubLocalsByLocalIdAsync(Guid localId)
        {
            var response = await _httpClient.GetFromJsonAsync<List<SubLocalItem>>($"{BaseUrl}/sublocais");
            if (response == null)
                return new List<SubLocalItem>();

            return response.Where(s => s.LocalID == localId).ToList();
        }

        public async Task<List<BeaconItem>> GetBeaconsAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<List<BeaconItem>>($"{BaseUrl}/beacons");
            return response ?? new List<BeaconItem>();
        }

        public async Task<(bool IsSuccess, string Message)> CreateBeaconAsync(BeaconItem beacon)
        {
            var response = await _httpClient.PostAsJsonAsync($"{BaseUrl}/beacons", beacon);
            var content = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
                return (true, "Beacon registrado no banco de dados com sucesso.");

            return (false, string.IsNullOrWhiteSpace(content) ? "Falha ao registrar beacon." : content);
        }

        public async Task<VoiceNavigationTarget?> SearchDestinationBySpeechAsync(string spokenText)
        {
            if (string.IsNullOrWhiteSpace(spokenText))
                return null;

            string normalizedQuery = NormalizeText(spokenText);

            var locals = await GetLocalsAsync();
            var allSubLocals = await _httpClient.GetFromJsonAsync<List<SubLocalItem>>($"{BaseUrl}/sublocais") ?? new List<SubLocalItem>();
            var allBeacons = await GetBeaconsAsync();

            var matchedSubLocal = allSubLocals.FirstOrDefault(s =>
                normalizedQuery.Contains(NormalizeText(s.Name)) ||
                NormalizeText(s.Name).Contains(normalizedQuery));

            if (matchedSubLocal != null)
            {
                var parentLocal = locals.FirstOrDefault(l => l.LocalID == matchedSubLocal.LocalID) ?? new LocalItem { Name = "Instituição" };
                var linkedBeacons = allBeacons.Where(b => b.SubLocalID == matchedSubLocal.SubLocalID).ToList();

                return new VoiceNavigationTarget
                {
                    Local = parentLocal,
                    SubLocal = matchedSubLocal,
                    Beacons = linkedBeacons
                };
            }

            var matchedLocal = locals.FirstOrDefault(l =>
                normalizedQuery.Contains(NormalizeText(l.Name)) ||
                NormalizeText(l.Name).Contains(normalizedQuery));

            if (matchedLocal != null)
            {
                var firstSubLocal = allSubLocals.FirstOrDefault(s => s.LocalID == matchedLocal.LocalID);
                if (firstSubLocal != null)
                {
                    var linkedBeacons = allBeacons.Where(b => b.SubLocalID == firstSubLocal.SubLocalID).ToList();
                    return new VoiceNavigationTarget
                    {
                        Local = matchedLocal,
                        SubLocal = firstSubLocal,
                        Beacons = linkedBeacons
                    };
                }
            }

            return null;
        }

        private static string NormalizeText(string text)
        {
            var normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder();

            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(c);
                }
            }

            return builder.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}