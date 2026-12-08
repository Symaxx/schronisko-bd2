USE schronisko;
GO
SET NOCOUNT ON;

-- Sprzatanie po ewentualnych poprzednich uruchomieniach testow UC
DELETE FROM dbo.Zadanie WHERE notatka LIKE N'TEST_UC%';
DELETE FROM dbo.WizytaMedyczna WHERE zalecenia LIKE N'TEST_UC%';
DELETE FROM dbo.Zwierze WHERE imie LIKE N'TEST[_]UC%';
DELETE FROM dbo.Osoba WHERE imie LIKE N'TEST[_]UC%';

PRINT N'=== UC-01: Przyjecie zwierzecia (Pracownik) ===';
DECLARE @ZwierzeId INT;
INSERT INTO dbo.Zwierze (imie, gatunek, rasa, data_przyjecia, status, stan_zdrowia, notatki_opieki)
VALUES (N'TEST_UC_Baryla', N'Pies', N'Beagle', CAST(GETDATE() AS DATE), N'W schronisku', N'Dobry', N'TEST_UC przyjecie');
SET @ZwierzeId = SCOPE_IDENTITY();

IF @ZwierzeId IS NULL OR NOT EXISTS (
    SELECT 1 FROM dbo.Zwierze WHERE id_zwierzecia = @ZwierzeId AND status = N'W schronisku'
)
    THROW 51001, N'BLAD UC-01: Nie zarejestrowano przyjecia zwierzecia', 1;

PRINT N'=== UC-02: Zaplanowanie wizyty medycznej + sprawdzenie FK ===';
INSERT INTO dbo.WizytaMedyczna (id_zwierzecia, utworzyl_pracownik_id, data_planowana, zalecenia)
VALUES (@ZwierzeId, NULL, DATEADD(DAY, 2, SYSUTCDATETIME()), N'TEST_UC szczepienie');

IF NOT EXISTS (SELECT 1 FROM dbo.WizytaMedyczna WHERE id_zwierzecia = @ZwierzeId AND zalecenia = N'TEST_UC szczepienie')
    THROW 51002, N'BLAD UC-02: Nie dodano wizyty medycznej', 1;

-- Negatywny: wizyta dla nieistniejacego zwierzecia musi poleciec na FK
DECLARE @Odrzucono BIT = 0;
BEGIN TRY
    INSERT INTO dbo.WizytaMedyczna (id_zwierzecia, data_planowana, zalecenia)
    VALUES (999999, DATEADD(DAY, 1, SYSUTCDATETIME()), N'TEST_UC bledny FK');
END TRY
BEGIN CATCH
    SET @Odrzucono = 1;
END CATCH;
IF @Odrzucono = 0 THROW 51003, N'BLAD UC-02: Zadzialal INSERT dla nieistniejacego id_zwierzecia', 1;

PRINT N'=== UC-03: Wykonanie zadania przez wolontariusza ===';
DECLARE @ZadanieId INT;
INSERT INTO dbo.Zadanie (id_zwierzecia, typ_zadania, termin_planowany, notatka)
VALUES (@ZwierzeId, N'Karmienie', SYSUTCDATETIME(), N'TEST_UC karmienie');
SET @ZadanieId = SCOPE_IDENTITY();

UPDATE dbo.Zadanie
SET data_wykonania = SYSUTCDATETIME(),
    notatka = N'TEST_UC wykonane'
WHERE id_zadania = @ZadanieId;

IF NOT EXISTS (
    SELECT 1 FROM dbo.Zadanie WHERE id_zadania = @ZadanieId AND data_wykonania IS NOT NULL
)
    THROW 51004, N'BLAD UC-03: Nie odnotowano wykonania zadania', 1;

PRINT N'=== UC-04: Anonimizacja osoby (RODO) bez kasowania powiazan ===';
DECLARE @OsobaId INT;
INSERT INTO dbo.Osoba (imie, nazwisko, rola, kontakt, kod_karty_hash)
VALUES (N'TEST_UC_Jan', N'Testowy', N'Wolontariusz', N'jan.test@example.com', N'HASH_TEST_01');
SET @OsobaId = SCOPE_IDENTITY();

UPDATE dbo.Zadanie
SET przypisany_wolontariusz_id = @OsobaId
WHERE id_zadania = @ZadanieId;

-- Anonimizacja: nadpisujemy dane osobowe, ustawiamy flagi, ale rekord osoby i powiazane zadanie zostaja
UPDATE dbo.Osoba
SET imie = N'Anonim',
    nazwisko = N'Anonim',
    kontakt = NULL,
    czy_aktywna = 0,
    czy_zanonimizowany = 1
WHERE id_osoby = @OsobaId;

IF NOT EXISTS (
    SELECT 1 FROM dbo.Osoba
    WHERE id_osoby = @OsobaId AND czy_zanonimizowany = 1 AND czy_aktywna = 0 AND kontakt IS NULL
)
    THROW 51005, N'BLAD UC-04: Anonimizacja RODO nie zadzialala', 1;

-- Sprzatanie po tescie
DELETE FROM dbo.Zadanie WHERE notatka LIKE N'TEST_UC%';
DELETE FROM dbo.WizytaMedyczna WHERE zalecenia LIKE N'TEST_UC%';
DELETE FROM dbo.Zwierze WHERE imie LIKE N'TEST[_]UC%';
DELETE FROM dbo.Osoba WHERE imie LIKE N'TEST[_]UC%';

PRINT N'=== TESTY USE-CASE ZAKONCZONE POMYSLNIE ===';
GO