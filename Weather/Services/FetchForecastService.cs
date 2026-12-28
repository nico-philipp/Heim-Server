using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using Weather.Dtos;


namespace Weather.Services
{
    public class FetchForecastService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IMemoryCache _Icache;
        private List<CachedWeatherDto> _cache = new List<CachedWeatherDto>();

        public FetchForecastService(IHttpClientFactory httpFactory, IMemoryCache icache)
        {
            _httpFactory = httpFactory;
            _Icache = icache;
        }

        internal async Task<string> FetchRawJsonAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            var lat = latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var lon = longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var url =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,rain_sum,wind_speed_10m_max&hourly=temperature_2m,weather_code,precipitation_probability,rain,showers,snowfall&models=dwd_icon_seamless&current=temperature_2m,relative_humidity_2m,weather_code,cloud_cover,wind_speed_10m,wind_direction_10m,apparent_temperature,precipitation,rain,showers,snowfall&timezone=auto&forecast_days=7";
            var response = await _httpFactory.CreateClient().GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        internal async Task<OpenMeteoDto> FetchForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            var json = await FetchRawJsonAsync(latitude, longitude, cancellationToken);
            var forecast = System.Text.Json.JsonSerializer.Deserialize<OpenMeteoDto>(json);
            if (forecast is null)
            {
                throw new InvalidOperationException("Failed to deserialize forecast data.");
            }
            return forecast;
        }

 
        public async Task<CachedWeatherDto> FetchAndCacheForecastAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default)
        {
            var lat = latitude.ToString(CultureInfo.InvariantCulture);
            var lon = longitude.ToString(CultureInfo.InvariantCulture);
            var cacheKey = $"forecast:{lat}:{lon}";

            if (_Icache.TryGetValue(cacheKey, out CachedWeatherDto? cached) && cached is not null)
            {
                return cached;
            }

            var forecast = await FetchForecastAsync(latitude, longitude, cancellationToken);
            cached = new CachedWeatherDto(forecast, latitude, longitude, DateTimeOffset.UtcNow);

            _Icache.Set(cacheKey, cached, TimeSpan.FromMinutes(15));
            return cached;
        }
    }
}
