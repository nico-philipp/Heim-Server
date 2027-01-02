using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Weather.Dtos;
using Weather.Services;
using Microsoft.Extensions.Caching.Memory;

namespace Weather_Test_Console
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var services = new ServiceCollection();
            services.AddMemoryCache();
            services.AddHttpClient();
            services.AddSingleton<FetchForecastService>();
            using var provider = services.BuildServiceProvider();

            var client = provider.GetRequiredService<FetchForecastService>();

            double latitude = 51.2559; // Example latitude (e.g., Berlin)
            double longitude = 7.0961; // Example longitude (e.g., Berlin)
            CachedWeatherDto forecast = null;

          
            forecast = client.FetchAndCacheForecastAsync(latitude, longitude).Result;
               
            
            var current = forecast.Data.Current;
            if (current is not null)
            {
                Console.WriteLine($"Time: {current.Time:HH:mm} |Current Temperature: {current.Temperature2m} °C | Relative Humidity: {current.RelativeHumidity2m}% | WeatherCode: {current.WeatherCode} | Apparent Temperature: {current.ApparentTemperature} °C | Precipitation: {current.Precipation} mm");
            }
            else
            {
                Console.WriteLine("Current weather data is not available.");
            }

            var daily = forecast.Data.Daily;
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

            var hourly = forecast.Data.Hourly;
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
