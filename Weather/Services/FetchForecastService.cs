using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Globalization;
using Weather.Dtos;
using Weather.Interfaces;


namespace Weather.Services
{
    public class FetchForecastService : IFetchForecastService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<FetchForecastService> _logger;

        public FetchForecastService(IHttpClientFactory httpFactory, IMemoryCache icache, ILogger<FetchForecastService> logger)
        {
            _httpFactory = httpFactory;
            _cache = icache;
            _logger = logger;
        }

        private async Task<string> FetchRawJsonAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            var lat = latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var lon = longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var url =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,rain_sum,wind_speed_10m_max&hourly=temperature_2m,weather_code,precipitation_probability,rain,showers,snowfall&models=dwd_icon_seamless&current=temperature_2m,relative_humidity_2m,weather_code,cloud_cover,wind_speed_10m,wind_direction_10m,apparent_temperature,precipitation,rain,showers,snowfall&timezone=auto&forecast_days=7";
            var response = await _httpFactory.CreateClient().GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        private async Task<OpenMeteoDto> FetchForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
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
            var lat = latitude.ToString("F2", CultureInfo.InvariantCulture);
            var lon = longitude.ToString("F2", CultureInfo.InvariantCulture);
            var cacheKey = $"forecast:{lat}:{lon}";

            if (_cache.TryGetValue(cacheKey, out CachedWeatherDto? cached) && cached is not null)
            {
                _logger.LogInformation("Weather cache HIT for {CacheKey}", cacheKey);
                return cached;
            }

            _logger.LogInformation("Weather cache MISS for {CacheKey}, fetching from Open-Meteo", cacheKey);


            var forecast = await FetchForecastAsync(latitude, longitude, cancellationToken);
            cached = new CachedWeatherDto(forecast, latitude, longitude, DateTimeOffset.UtcNow);

            _cache.Set(cacheKey, cached, TimeSpan.FromMinutes(15));
            return cached;
        }
    }
}
