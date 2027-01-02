/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 26.12.2026 01:45:49
 * Projekt: Weather.Dtos
 * Datei: HourlyDto
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using System;

namespace Weather.Dtos
{
    /// <summary>
    /// /////////////////////////////////////////
    /// </summary>
    public sealed record HourlyDto(
        [property: System.Text.Json.Serialization.JsonPropertyName("time")] DateTimeOffset?[]? Time,
        [property: System.Text.Json.Serialization.JsonPropertyName("temperature_2m")] double?[]? Temperature2m,
        [property: System.Text.Json.Serialization.JsonPropertyName("weather_code")] int?[]? WeatherCode,
        [property: System.Text.Json.Serialization.JsonPropertyName("precipitation_probability")] int?[]? PrecipitationProbability,
        [property: System.Text.Json.Serialization.JsonPropertyName("rain")] float?[]? Rain,
        [property: System.Text.Json.Serialization.JsonPropertyName("snowfall")] float?[]? Snowfall,
        [property: System.Text.Json.Serialization.JsonPropertyName("showers")] float?[]? Showers
    );
}