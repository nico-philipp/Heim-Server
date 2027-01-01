/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 30.12.2026 03:20:42
 * Projekt: Weather.Interfaces
 * Datei: IFetchForecastService
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using System;
using Weather.Dtos;

namespace Weather.Interfaces
{
    /// <summary>
    /// /////////////////////////////////////////
    /// </summary>
    public interface IFetchForecastService
    {
        Task<CachedWeatherDto> FetchAndCacheForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
    }
}