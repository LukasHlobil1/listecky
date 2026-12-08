# Lístečky

[![CI](https://github.com/LukasHlobil1/listecky/actions/workflows/ci.yml/badge.svg)](https://github.com/LukasHlobil1/listecky/actions/workflows/ci.yml)

Nativní desktopová aplikace na lístečky pro Windows 10 a 11. Je napsaná v C# a WPF na .NET 11
a využívá systémový Fluent vzhled, takže vypadá jako součást Windows a sama přepíná světlý a tmavý režim.

## Co umí

**Lístečky**
- Plovoucí okna, která se přesouvají tahem za horní okraj. Velikost i poloha se pamatují.
- Čistý vzhled: ovládání se ukáže až při najetí myší. Lístečky mají barevný přechod, přeložený roh a plynulé animace.
- Sedm barev včetně tmavé a připnutí nad ostatní okna.
- Formátování: tučně, kurzíva, podtržení, přeškrtnutí, **zvýrazňovač** a odrážky.
- **Zaškrtávací seznamy:** ☐ úkol se kliknutím odškrtne ☑ a v patičce je vidět průběh.
- Zoom písma pro každý lísteček zvlášť a počet slov.
- Vkládaný text se vloží bez cizího formátování.

**Přehled**
- Mřížka karet s náhledem, ukazatelem průběhu úkolů a značkou lístečků otevřených na ploše.
- Pozdrav podle denní doby a statistiky (počet lístečků, připnuté, nedokončené úkoly).
- Hledání, kterému nevadí chybějící diakritika (`zluta` najde `Žlutá`), a filtr podle barev.
- **Koš:** smazané lístečky jde obnovit, po 30 dnech zmizí samy.

**Systém**
- Ikona v oznamovací oblasti s menu. Aplikace běží dál i po zavření oken.
- Globální zkratky, které fungují odkudkoli: `Ctrl+Alt+N` založí nový lísteček, `Ctrl+Alt+L` otevře přehled.
- Volitelné spouštění s Windows.
- Uspořádání otevřených lístečků do mřížky a skrytí nebo zobrazení všech najednou.
- Automatické ukládání. Po restartu se otevřené lístečky vrátí.

### Klávesové zkratky

| Zkratka | Akce |
|---|---|
| `Ctrl+Alt+N` | Nový lísteček (odkudkoli) |
| `Ctrl+Alt+L` | Přehled lístečků (odkudkoli) |
| `Ctrl+N` | Nový lísteček |
| `Ctrl+W` | Zavřít lísteček |
| `Ctrl+D` | Přesunout do koše |
| `Ctrl+B` / `Ctrl+I` / `Ctrl+U` | Tučně / kurzíva / podtržení |
| `Ctrl+T` | Přeškrtnutí |
| `Ctrl+H` | Zvýraznit |
| `Ctrl+L` | Zaškrtávací seznam |
| `Ctrl+Shift+L` | Odrážky |
| `Ctrl+kolečko`, `Ctrl+plus/minus`, `Ctrl+0` | Zoom písma |
| `Ctrl+F` | Hledat (v přehledu) |
| `Delete` | Do koše / smazat natrvalo (v přehledu) |

## Instalace

Hotový build stáhni ze stránky [Releases](https://github.com/LukasHlobil1/listecky/releases).
Je to jeden `Listecky.exe`, který nepotřebuje instalaci ani nainstalovaný .NET.

## Vývoj

Potřebuješ Windows a [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). Visual Studio 2026 je volitelné.

```powershell
dotnet build                                   # sestavení
dotnet test                                    # testy
dotnet run --project src/Listecky.App          # spuštění
```

### Struktura

```
src/Listecky.Core     model, ukládání (JSON), hledání, koš, úkoly, čeština (bez závislosti na UI, testovatelné)
src/Listecky.App      WPF aplikace: okna lístečků, přehled, oznamovací oblast, globální zkratky
tests/                xUnit testy jádra
```

Data se ukládají do `%LOCALAPPDATA%\Listecky\notes.json`. Zápis probíhá přes dočasný soubor,
takže pád aplikace během ukládání data nepoškodí. Když je soubor přesto poškozený, aplikace ho
odloží jako `notes.corrupt-*.json` a dá ti vědět.

### Údržba

- **CI.** Každý push a pull request se sestaví a otestuje na Windows (GitHub Actions). V CI je každé varování kompilátoru chyba.
- **Dependabot** hlídá NuGet balíčky (týdně) a GitHub Actions (měsíčně).
- **Verze balíčků** jsou na jednom místě v `Directory.Packages.props`.
- **Vydání.** Doplň `CHANGELOG.md`, zvyš `<Version>` v `Directory.Build.props` a pushni tag:
  ```powershell
  git tag v1.1.0
  git push origin v1.1.0
  ```
  Workflow `release.yml` pak sestaví `.exe` a založí GitHub Release.

## Licence

[MIT](LICENSE)
