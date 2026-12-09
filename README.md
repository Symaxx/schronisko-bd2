# Schronisko – system obsługi schroniska dla zwierząt

Projekt z przedmiotu **Bazy danych 2**.
Autorzy: Milan Pandey (284550), Mateusz Mamzer (284617).

Aplikacja okienkowa (C# / .NET 10, WinForms) do obsługi schroniska: zwierzęta, wizyty medyczne,
zadania (karmienie, sprzątanie), zasoby oraz osoby (pracownicy i wolontariusze). Użytkownicy logują się
numerem karty, a dostępne funkcje zależą od roli (Kierownik, Pracownik, Wolontariusz).

## Architektura

System jest dwuwarstwowy (klient–serwer): aplikacja na terminalu łączy się bezpośrednio z bazą
przez ADO.NET, bez serwera pośredniczącego.

```
Schronisko.App   (WinForms)  – widoki, dialogi, composition root (DI)
      │
Schronisko.Core  (bez zależności) – model domeny, reguły biznesowe (serwisy),
      ▲                             uprawnienia, sesja, interfejsy repozytoriów
      │ implementuje
Schronisko.Data  (Microsoft.Data.SqlClient) – repozytoria, transakcje, mapowanie błędów SQL
      │
      ▼  ADO.NET, połączenie szyfrowane
SQL Server 2022 Express (Docker), baza `schronisko`
```

- **Core** nie zna ani bazy, ani interfejsu. Zależności wskazują do Core, więc logikę można testować bez bazy.
- Każda operacja w serwisie zaczyna się od sprawdzenia uprawnień (`sesja.Wymagaj(...)`). Interfejs tylko
  ukrywa lub wyłącza kontrolki. Macierz ról jest w `Schronisko.Core/Bezpieczenstwo/Uprawnienia.cs`.
- **Baza:** aplikacja używa jednego konta `app_schronisko` z minimalnymi uprawnieniami. Nie ma ono dostępu
  do tabeli `Osoba`. Dane osób odczytuje przez widok `v_Osoby`, a zmienia wyłącznie procedurami
  składowanymi, które same sprawdzają, że wykonuje je aktywny kierownik.
- **Logowanie:** numer karty jest hashowany (SHA-256) w aplikacji i tylko hasz trafia do bazy.
  Po 5 błędnych próbach terminal blokuje się na 30 s.
- Każda zmiana danych zapisuje wpis w tabeli `DziennikZdarzen` w tej samej transakcji.
- **Testy:** `tests/Schronisko.Core.Tests` (xUnit, atrapy repozytoriów, bez bazy) oraz skrypty SQL
  `sql/test.sql` i `sql/test_use_case.sql`.

Struktura repozytorium:

```
docker-compose.yml     serwer bazy danych
.env.example           wzór haseł do bazy
sql/                   skrypty bazy (init, security, data, app, testy, reset) i run.sh
src/Schronisko.Core    domena i logika
src/Schronisko.Data    dostęp do danych
src/Schronisko.App     aplikacja WinForms
tests/                 testy jednostkowe
```

## Jak uruchomić

### Wymagania

- Docker Desktop
- .NET 10 SDK (aplikacja działa tylko na Windows)

### 1. Hasła

Skopiuj `.env.example` jako `.env` i ustaw w nim własne hasła `MSSQL_SA_PASSWORD` oraz `APP_DB_PASSWORD`
(min. 8 znaków, wielkie i małe litery oraz cyfry, bez apostrofu).

```powershell
Copy-Item .env.example .env
```

### 2. Baza danych

```powershell
docker compose up -d
# poczekaj, aż kontener będzie w stanie "healthy" (sprawdź: docker compose ps)
docker compose exec sqlserver bash /sql/run.sh setup
```

Skrypt tworzy bazę, konto aplikacji i dane przykładowe. Można go uruchamiać wielokrotnie.
Inne polecenia: `test`, `test_use_case` (testy SQL), `reset` (usuwa bazę i konto), `all` (reset + setup + testy).

### 3. Konfiguracja aplikacji

```powershell
Copy-Item src\Schronisko.App\appsettings.local.json.example src\Schronisko.App\appsettings.local.json
```

W pliku `appsettings.local.json` wpisz w connection stringu hasło ustawione jako `APP_DB_PASSWORD`.
Ten plik zawiera hasło, więc nie wolno go commitować.
Do `.gitignore` dodaj: `.env`, `appsettings.local.json`, `bin/`, `obj/`.

### 4. Testy i uruchomienie

```powershell
dotnet test
dotnet run --project src/Schronisko.App
```

### Konta demo (numery kart)

| Numer karty | Rola |
|---|---|
| `KARTA001` | Kierownik |
| `KARTA002`, `KARTA003` | Pracownik |
| `KARTA101`, `KARTA102` | Wolontariusz |

### Dostęp z innych komputerów

Domyślnie serwer nasłuchuje tylko na `127.0.0.1:1433`. Aby terminale w sieci lokalnej mogły się łączyć,
zmień w `docker-compose.yml` mapowanie portu na `"${SQL_BIND_ADDRESS}:1433:1433"` (adres ustaw w `.env`),
otwórz port 1433 w zaporze i w connection stringu wpisz adres IP komputera z bazą.