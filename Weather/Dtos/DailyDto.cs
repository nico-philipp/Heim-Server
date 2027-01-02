/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 26.12.2026 01:45:31
 * Projekt: Weather.Dtos
 * Datei: DailyDto
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using System;

namespace Weather.Dtos
{
    /// <summary>
    /// /////////////////////////////////////////
    /// </summary>
    public sealed record DailyDto(
        [property: System.Text.Json.Serialization.JsonPropertyName("time")] DateTimeOffset?[]? Time,
        [property: System.Text.Json.Serialization.JsonPropertyName("weather_code")] int?[]? WeatherCode,
        [property: System.Text.Json.Serialization.JsonPropertyName("temperature_2m_max")] double?[]? Temperature2mMax,
        [property: System.Text.Json.Serialization.JsonPropertyName("temperature_2m_min")] double?[]? Temperature2mMin,
        [property: System.Text.Json.Serialization.JsonPropertyName("sunrise")] DateTimeOffset?[]? Sunrise,
        [property: System.Text.Json.Serialization.JsonPropertyName("sunset")] DateTimeOffset?[]? Sunset,
        [property: System.Text.Json.Serialization.JsonPropertyName("rain_sum")] double?[]? RainSum,
        [property: System.Text.Json.Serialization.JsonPropertyName("wind_speed_10m_max")] double?[]? WindSpeed10mMax
    );
     
}