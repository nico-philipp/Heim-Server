/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 26.12.2026 02:52:40
 * Projekt: Weather.Dtos
 * Datei: CachedWeather
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using System;

namespace Weather.Dtos
{
    /// <summary>
    /// /////////////////////////////////////////
    /// </summary>
    public sealed record CachedWeatherDto(
        OpenMeteoDto Data,
        double Latitude,
        double Longitude,
        DateTimeOffset CachedAt
    );
}