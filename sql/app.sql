-- app.sql - obiekty i uprawnienia potrzebne aplikacji okienkowej (idempotentny)
-- Uruchamiany PO init.sql, security.sql i data.sql.
USE schronisko;
GO

-- Widok osób BEZ kolumny kod_karty_hash (aplikacja nigdy nie widzi haszy kart - N09/N10).
CREATE OR ALTER VIEW dbo.v_Osoby AS
SELECT id_osoby, imie, nazwisko, rola, kontakt, czy_aktywna, czy_zanonimizowany
FROM dbo.Osoba;
GO

-- Logowanie kartą: porównanie haszu po stronie serwera, zwraca tylko dane niewrażliwe.
CREATE OR ALTER PROCEDURE dbo.usp_Zaloguj @kod_hash NVARCHAR(256)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT id_osoby, imie, nazwisko, rola
    FROM dbo.Osoba
    WHERE kod_karty_hash = @kod_hash AND czy_aktywna = 1 AND czy_zanonimizowany = 0;
END
GO

-- PU03: przyjęcie pracownika/wolontariusza. Tylko aktywny kierownik; numer karty musi być unikalny
-- wśród aktywnych kont. Kody błędów: 52001 brak uprawnień, 52004 duplikat karty, 52005 niedozwolona rola.
CREATE OR ALTER PROCEDURE dbo.usp_DodajOsobe
    @imie NVARCHAR(100), @nazwisko NVARCHAR(100), @rola NVARCHAR(20), @kontakt NVARCHAR(200),
    @kod_hash NVARCHAR(256), @id_aktora INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Osoba WHERE id_osoby = @id_aktora AND rola = N'Kierownik' AND czy_aktywna = 1)
        THROW 52001, N'Operacja dostepna tylko dla aktywnego kierownika.', 1;
    IF @rola NOT IN (N'Pracownik', N'Wolontariusz')
        THROW 52005, N'Mozna przyjac tylko pracownika lub wolontariusza.', 1;

    BEGIN TRANSACTION;
        IF EXISTS (SELECT 1 FROM dbo.Osoba WITH (UPDLOCK, HOLDLOCK) WHERE kod_karty_hash = @kod_hash AND czy_aktywna = 1)
            THROW 52004, N'Ten numer karty jest juz przypisany do aktywnego konta.', 1;

        INSERT INTO dbo.Osoba (imie, nazwisko, rola, kontakt, kod_karty_hash)
        VALUES (@imie, @nazwisko, @rola, @kontakt, @kod_hash);

        DECLARE @id INT = CAST(SCOPE_IDENTITY() AS INT);
        INSERT INTO dbo.DziennikZdarzen (id_osoby, tabela, rekord_id, typ_zmiany)
        VALUES (@id_aktora, N'Osoba', CAST(@id AS NVARCHAR(100)), N'INSERT');
    COMMIT TRANSACTION;

    SELECT @id AS id_osoby;
END
GO

-- Edycja danych osoby (nie dotyczy kierownika ani kont zanonimizowanych).
CREATE OR ALTER PROCEDURE dbo.usp_ZmienOsobe
    @id_osoby INT, @imie NVARCHAR(100), @nazwisko NVARCHAR(100), @rola NVARCHAR(20),
    @kontakt NVARCHAR(200), @id_aktora INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Osoba WHERE id_osoby = @id_aktora AND rola = N'Kierownik' AND czy_aktywna = 1)
        THROW 52001, N'Operacja dostepna tylko dla aktywnego kierownika.', 1;
    IF @rola NOT IN (N'Pracownik', N'Wolontariusz')
        THROW 52005, N'Rola musi byc rowna Pracownik albo Wolontariusz.', 1;

    UPDATE dbo.Osoba
    SET imie = @imie, nazwisko = @nazwisko, rola = @rola, kontakt = @kontakt
    WHERE id_osoby = @id_osoby AND rola <> N'Kierownik' AND czy_zanonimizowany = 0;

    IF @@ROWCOUNT = 0
        THROW 52002, N'Osoba nie istnieje, jest kierownikiem lub zostala zanonimizowana.', 1;

    INSERT INTO dbo.DziennikZdarzen (id_osoby, tabela, rekord_id, typ_zmiany)
    VALUES (@id_aktora, N'Osoba', CAST(@id_osoby AS NVARCHAR(100)), N'UPDATE');
END
GO

-- Zwolnienie (@aktywna = 0) lub ponowne zatrudnienie (@aktywna = 1). Dane osobowe zostają.
CREATE OR ALTER PROCEDURE dbo.usp_UstawAktywnoscOsoby @id_osoby INT, @aktywna BIT, @id_aktora INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Osoba WHERE id_osoby = @id_aktora AND rola = N'Kierownik' AND czy_aktywna = 1)
        THROW 52001, N'Operacja dostepna tylko dla aktywnego kierownika.', 1;

    -- Ponowne zatrudnienie nie może stworzyć dwóch aktywnych kont z tą samą kartą.
    IF @aktywna = 1 AND EXISTS (
        SELECT 1 FROM dbo.Osoba o1
        JOIN dbo.Osoba o2 ON o2.kod_karty_hash = o1.kod_karty_hash AND o2.id_osoby <> o1.id_osoby AND o2.czy_aktywna = 1
        WHERE o1.id_osoby = @id_osoby)
        THROW 52004, N'Ten numer karty jest juz przypisany do innego aktywnego konta.', 1;

    UPDATE dbo.Osoba
    SET czy_aktywna = @aktywna
    WHERE id_osoby = @id_osoby AND rola <> N'Kierownik' AND czy_zanonimizowany = 0;

    IF @@ROWCOUNT = 0
        THROW 52002, N'Osoba nie istnieje, jest kierownikiem lub zostala zanonimizowana.', 1;

    INSERT INTO dbo.DziennikZdarzen (id_osoby, tabela, rekord_id, typ_zmiany)
    VALUES (@id_aktora, N'Osoba', CAST(@id_osoby AS NVARCHAR(100)),
            CASE WHEN @aktywna = 1 THEN N'AKTYWACJA' ELSE N'DEAKTYWACJA' END);
END
GO

-- N12 (RODO): anonimizacja bez kasowania powiązań; tylko aktywny kierownik.
CREATE OR ALTER PROCEDURE dbo.usp_AnonimizujOsobe @id_osoby INT, @id_aktora INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Osoba WHERE id_osoby = @id_aktora AND rola = N'Kierownik' AND czy_aktywna = 1)
        THROW 52001, N'Operacja dostepna tylko dla aktywnego kierownika.', 1;
    IF @id_osoby = @id_aktora
        THROW 52003, N'Nie mozna zanonimizowac wlasnego konta.', 1;

    UPDATE dbo.Osoba
    SET imie = N'Anonim', nazwisko = N'Anonim', kontakt = NULL,
        czy_aktywna = 0, czy_zanonimizowany = 1,
        kod_karty_hash = CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(36), NEWID())), 2)
    WHERE id_osoby = @id_osoby AND czy_zanonimizowany = 0;

    IF @@ROWCOUNT = 0
        THROW 52002, N'Osoba nie istnieje lub jest juz zanonimizowana.', 1;

    INSERT INTO dbo.DziennikZdarzen (id_osoby, tabela, rekord_id, typ_zmiany)
    VALUES (@id_aktora, N'Osoba', CAST(@id_osoby AS NVARCHAR(100)), N'ANONIMIZACJA');
END
GO

-- Uprawnienia konta aplikacji (zasada minimalnych uprawnień): brak dostępu do tabeli Osoba (haszy kart),
-- zmiany osób wyłącznie przez procedury.
GRANT SELECT, INSERT, UPDATE ON dbo.WizytaMedyczna  TO rola_aplikacji;
GRANT SELECT, INSERT, UPDATE ON dbo.Zadanie         TO rola_aplikacji;
GRANT SELECT, INSERT, UPDATE ON dbo.Zasob           TO rola_aplikacji;
GRANT INSERT                 ON dbo.DziennikZdarzen TO rola_aplikacji;
GRANT SELECT                 ON dbo.v_Osoby         TO rola_aplikacji;
GRANT EXECUTE ON dbo.usp_Zaloguj             TO rola_aplikacji;
GRANT EXECUTE ON dbo.usp_DodajOsobe          TO rola_aplikacji;
GRANT EXECUTE ON dbo.usp_ZmienOsobe          TO rola_aplikacji;
GRANT EXECUTE ON dbo.usp_UstawAktywnoscOsoby TO rola_aplikacji;
GRANT EXECUTE ON dbo.usp_AnonimizujOsobe     TO rola_aplikacji;
GO

-- DANE DEMO: zamiana placeholderów HASH_KARTA_xxx z data.sql na prawdziwe hasze kodów KARTAxxx
-- (kody do logowania: KARTA001 kierownik, KARTA002/KARTA003 pracownicy, KARTA101/KARTA102 wolontariusze).
UPDATE dbo.Osoba
SET kod_karty_hash = CONVERT(VARCHAR(64),
        HASHBYTES('SHA2_256', CONVERT(VARCHAR(100), REPLACE(kod_karty_hash, N'HASH_KARTA_', N'KARTA'))), 2)
WHERE kod_karty_hash LIKE N'HASH[_]KARTA[_]%';
GO
