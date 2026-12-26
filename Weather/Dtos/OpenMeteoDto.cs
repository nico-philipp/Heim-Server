/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 26.12.2026 01:22:31
 * Projekt: Weather.Dtos
 * Datei: OpenMeteoDto
 *
 */

using System;
using System.Text.Json.Serialization;

namespace Weather.Dtos
{
    /// <summary>
    /// /////////////////////////////////////////
    /// </summary>
    public sealed record OpenMeteoDto(
        [property: JsonPropertyName("current")] CurrentDto? Current,
        [property: JsonPropertyName("daily")] DailyDto? Daily,
        [property: JsonPropertyName("hourly")] HourlyDto? Hourly
        );

}