using Weather.Dtos;
using static System.Net.WebRequestMethods;

namespace Weather
{
    public class OpenMeteoClient(HttpClient http)
    {
        public async Task<string> FetchRawJsonAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            var lat = latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var lon = longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var url =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,rain_sum,wind_speed_10m_max&hourly=temperature_2m,weather_code,precipitation_probability,rain,showers,snowfall&models=dwd_icon_seamless&current=temperature_2m,relative_humidity_2m,weather_code,cloud_cover,wind_speed_10m,wind_direction_10m,apparent_temperature,precipitation,rain,showers,snowfall&timezone=auto&forecast_days=7";
            var response = await http.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        public async Task<OpenMeteoDto> FetchForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            var json = await FetchRawJsonAsync(latitude, longitude, cancellationToken);
            var forecast = System.Text.Json.JsonSerializer.Deserialize<OpenMeteoDto>(json);
            if (forecast is null)
            {
                throw new InvalidOperationException("Failed to deserialize forecast data.");
            }
            return forecast;
        }
    }
}
