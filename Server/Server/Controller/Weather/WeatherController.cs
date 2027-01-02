using Microsoft.AspNetCore.Mvc;
using Weather.Interfaces;

namespace Server.Controller.Weather
{
    
    [ApiController]
    [Route("api/Weather/[controller]")] 



    public class WeatherController : ControllerBase
    {
       private readonly IFetchForecastService _fetchForecastService;
        public WeatherController(IFetchForecastService fetchForecastService)
        {
            _fetchForecastService = fetchForecastService;
        }


        [HttpGet("forecast")]
        public async Task<IActionResult> GetWeatherForecast(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            try
            {
                var forecast = await _fetchForecastService.FetchAndCacheForecastAsync(latitude, longitude, cancellationToken);
                return Ok(forecast);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {

                return StatusCode(499, "Client closed request");
            }
            catch (HttpRequestException ex)
            {
                // Log the exception (you can use a logging framework here)
                return StatusCode(503, $"Service unavailable: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Log the exception (you can use a logging framework here)
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


    }
}
