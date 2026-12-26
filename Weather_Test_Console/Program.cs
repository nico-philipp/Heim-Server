using Weather;
using Weather.Dtos;

namespace Weather_Test_Console
{
    internal class Program
    {
        static void Main(string[] args)
        {
            OpenMeteoClient client = new OpenMeteoClient(new HttpClient());

            double latitude = 51.50; // Example latitude (e.g., Berlin)
            double longitude = 7.09; // Example longitude (e.g., Berlin)
            OpenMeteoDto forecast = null;

            CachedWeather? cached = null;

            if (cached is not null
                && latitude == cached.Latitude
                && longitude == cached.Longitude
                && DateTimeOffset.UtcNow - cached.CachedAt < TimeSpan.FromMinutes(30))
            {
                Console.WriteLine("Using cached weather data.");
                forecast = cached.Data;
            }
            else
            {
                Console.WriteLine("Fetching new weather data.");
                forecast = client.FetchForecastAsync(latitude, longitude).Result;
                cached = new CachedWeather(forecast, latitude, longitude, DateTimeOffset.UtcNow);
            }
            
            var current = forecast.Current;
            if (current is not null)
            {
                Console.WriteLine($"Time: {current.Time:HH:mm} |Current Temperature: {current.Temperature2m} °C | Relative Humidity: {current.RelativeHumidity2m}% | WeatherCode: {current.WeatherCode} | Apparent Temperature: {current.ApparentTemperature} °C | Precipitation: {current.Precipation} mm");
            }
            else
            {
                Console.WriteLine("Current weather data is not available.");
            }

            var daily = forecast.Daily;
            if(daily is not null)
            {
                for (int i = 0; i < daily.Time.Length; i++)
                {
                    Console.WriteLine($"Date: {daily.Time[i]:dd.MM} | Max Temp: {daily.Temperature2mMax[i]} °C | Min Temp: {daily.Temperature2mMin[i]} °C | Sunrise: {daily.Sunrise[i]:HH:mm} | Sunset: {daily.Sunset[i]:HH:mm} | Rain Sum: {daily.RainSum[i]} mm | Max Wind Speed: {daily.WindSpeed10mMax[i]} km/h");
                }
            }
            else
            {
                Console.WriteLine("Daily weather data is not available.");
            }

            var hourly = forecast.Hourly;
            if(hourly is not null)
            {
                for (int i = 0; i < 24; i++)
                {
                    Console.WriteLine($"Time: {hourly.Time[i]:HH:mm} | Temperature: {hourly.Temperature2m[i]} °C | Weather Code: {hourly.WeatherCode[i]} | Precipitation Probability: {hourly.PrecipitationProbability[i]}%");
                }
            }
            else
            {
                Console.WriteLine("Hourly weather data is not available.");
            }
        }
    }
}
