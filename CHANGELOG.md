# Změny

Formát vychází z [Keep a Changelog](https://keepachangelog.com/cs/1.1.0/), verze podle [SemVer](https://semver.org/lang/cs/).

## [Nevydáno]

## [2.0.0] – 2026-12-08

### Přidáno
- **Zaškrtávací seznamy:** `Ctrl+L` udělá z řádků úkoly ☐, kliknutím je odškrtneš ☑, Enter založí další úkol.
- **Zvýrazňovač** (`Ctrl+H`) a **zoom písma** (`Ctrl+kolečko`, `Ctrl+plus/minus`, `Ctrl+0`).
- **Koš:** smazané lístečky jdou do koše, odkud je jde obnovit; po 30 dnech zmizí natrvalo.
- **Ikona v oznamovací oblasti** s menu. Aplikace běží dál i po zavření všech oken.
- **Globální zkratky:** `Win+Alt+N` nový lísteček, `Win+Alt+L` přehled – fungují odkudkoli.
- **Spouštění s Windows** (přepínač v menu, bez práv správce).
- **Uspořádat** otevřené lístečky do mřížky a **skrýt/zobrazit** je všechny najednou.
- Počet slov a průběh úkolů v patičce lístečku.

### Změněno
- Nový vzhled lístečků: ovládání se ukáže jen při najetí myší, barevný přechod, přeložený roh, animace.
- Nový přehled: mřížka karet s animací, pozdrav a statistiky, filtry podle barev, ukazatel průběhu úkolů.
- Vkládaný text z webu a jiných aplikací se vkládá bez cizího formátování.
- Lístečky se nezobrazují na hlavním panelu (jsou dostupné z oznamovací oblasti a přehledu).
- Přechod na .NET 11 (SDK 11.0.100+).

### Opraveno
- Hledání bez diakritiky teď funguje i pro č, ř, š, ž (`zlute` najde „Žluté“).
- Build padal na chybě NETSDK1135 (`SupportedOSPlatformVersion` bez verze Windows v cílovém frameworku).

## [1.0.0] – 2026-12-08

### Přidáno
- Plovoucí lístečky: přesun tahem za hlavičku, změna velikosti, zapamatovaná poloha.
- Formátování textu: tučně, kurzíva, podtržení, přeškrtnutí, odrážky.
- Sedm barev včetně tmavé, připnutí lístečku nad ostatní okna.
- Přehled všech lístečků s hledáním bez ohledu na diakritiku.
- Automatické ukládání do `%LOCALAPPDATA%\Listecky\notes.json`, obnova otevřených lístečků po restartu.
- Nativní vzhled Windows 11 (Fluent, světlý/tmavý režim podle systému).
