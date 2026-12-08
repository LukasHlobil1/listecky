# Lístečky

[![CI](https://github.com/LukasHlobil1/listecky/actions/workflows/ci.yml/badge.svg)](https://github.com/LukasHlobil1/listecky/actions/workflows/ci.yml)

Nativní desktopová aplikace na lístečky pro Windows 10 a 11. Je napsaná v C# a WPF na .NET 10
a využívá systémový Fluent vzhled, takže vypadá jako součást Windows a sama přepíná světlý a tmavý režim.

## Co umí

- **Plovoucí lístečky.** Za hlavičku je přetáhneš kamkoli, okraj mění velikost a poloha se pamatuje.
- **Formátování.** Tučně, kurzíva, podtržení, přeškrtnutí a odrážky.
- **Sedm barev** včetně tmavé (menu `⋯` na lístečku).
- **Připnutí** lístečku nad všechna ostatní okna.
- **Přehled všech lístečků** s hledáním, kterému nevadí chybějící háčky a čárky (`zluta` najde `Žlutá`).
- **Automatické ukládání.** Nic se neukládá ručně, a když Windows restartuješ, otevřené lístečky se vrátí.
- **Jedna instance.** Když aplikaci spustíš znovu, jen otevře přehled.

### Klávesové zkratky

| Zkratka | Akce |
|---|---|
| `Ctrl+N` | Nový lísteček |
| `Ctrl+W` | Zavřít lísteček |
| `Ctrl+D` | Smazat lísteček |
| `Ctrl+B` / `Ctrl+I` / `Ctrl+U` | Tučně / kurzíva / podtržení |
| `Ctrl+T` | Přeškrtnutí |
| `Ctrl+Shift+L` | Odrážky |
| `Ctrl+F` | Hledat (v přehledu) |

## Instalace

Hotový build stáhni ze stránky [Releases](https://github.com/LukasHlobil1/listecky/releases).
Je to jeden `Listecky.exe`, který nepotřebuje instalaci ani nainstalovaný .NET.

## Vývoj

Potřebuješ Windows a [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Visual Studio 2022 nebo novější je volitelné.

```powershell
dotnet build                                   # sestavení
dotnet test                                    # testy
dotnet run --project src/Listecky.App          # spuštění
```

### Struktura

```
src/Listecky.Core     model, ukládání (JSON), hledání, formátování času (bez závislosti na UI, testovatelné)
src/Listecky.App      WPF aplikace: okna lístečků, přehled, správa oken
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
