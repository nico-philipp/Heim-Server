/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 26.12.2026 01:41:30
 * Projekt: Weather.Dtos
 * Datei: CurrentDto
 *
 */

using System;
using System.Reflection.Metadata;
using System.Text.Json.Serialization;

namespace Weather.Dtos
{
    public sealed record CurrentDto(
        [property: JsonPropertyName("time")] DateTimeOffset? Time,
        [property: JsonPropertyName("temperature_2m")] double? Temperature2m,
        [property: JsonPropertyName("relative_humidity_2m")] int? RelativeHumidity2m,
        [property: JsonPropertyName("rain")] float? Rain,
        [property: JsonPropertyName("snowfall")] float? Snowfall,
        [property: JsonPropertyName("showers")] float? Showers,
        [property: JsonPropertyName("apparent_temperature")] float? ApparentTemperature,
        [property: JsonPropertyName("precipitation")] float? Precipation,
        [property: JsonPropertyName("weather_code")] int? WeatherCode,
        [property: JsonPropertyName("cloud_cover")] int? CloudCover,
        [property: JsonPropertyName("wind_speed_10m")] float? WindSpeed10m,
        [property: JsonPropertyName("wind_direction_10m")] int? WindDirection10m
    );
}