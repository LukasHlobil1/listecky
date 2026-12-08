# Změny

Formát vychází z [Keep a Changelog](https://keepachangelog.com/cs/1.1.0/), verze podle [SemVer](https://semver.org/lang/cs/).

## [Nevydáno]

### Změněno
- Přechod na .NET 11 (SDK 11.0.100+).

### Opraveno
- Build padal na chybě NETSDK1135 (`SupportedOSPlatformVersion` bez verze Windows v cílovém frameworku).

## [1.0.0] – 2026-12-08

### Přidáno
- Plovoucí lístečky: přesun tahem za hlavičku, změna velikosti, zapamatovaná poloha.
- Formátování textu: tučně, kurzíva, podtržení, přeškrtnutí, odrážky.
- Sedm barev včetně tmavé, připnutí lístečku nad ostatní okna.
- Přehled všech lístečků s hledáním bez ohledu na diakritiku.
- Automatické ukládání do `%LOCALAPPDATA%\Listecky\notes.json`, obnova otevřených lístečků po restartu.
- Nativní vzhled Windows 11 (Fluent, světlý/tmavý režim podle systému).
