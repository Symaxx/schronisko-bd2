-- init.sql - baza, tabele, indeksy i widoki (idempotentny)
IF DB_ID(N'schronisko') IS NULL CREATE DATABASE schronisko;
GO
USE schronisko;
GO

IF OBJECT_ID(N'dbo.Osoba', N'U') IS NULL
CREATE TABLE dbo.Osoba (
    id_osoby           INT IDENTITY(1,1) CONSTRAINT PK_Osoba PRIMARY KEY,
    imie               NVARCHAR(100) NOT NULL
        CONSTRAINT CK_Osoba_imie CHECK (LEN(LTRIM(RTRIM(imie))) > 0),
    nazwisko           NVARCHAR(100) NOT NULL
        CONSTRAINT CK_Osoba_nazwisko CHECK (LEN(LTRIM(RTRIM(nazwisko))) > 0),
    rola               NVARCHAR(20) NOT NULL
        CONSTRAINT CK_Osoba_rola CHECK (rola IN (N'Kierownik', N'Pracownik', N'Wolontariusz')),
    kontakt            NVARCHAR(200) NULL,
    kod_karty_hash     NVARCHAR(256) NOT NULL,
    czy_aktywna        BIT NOT NULL CONSTRAINT DF_Osoba_czy_aktywna DEFAULT 1,
    czy_zanonimizowany BIT NOT NULL CONSTRAINT DF_Osoba_czy_zanonimizowany DEFAULT 0
);
GO

IF OBJECT_ID(N'dbo.Zwierze', N'U') IS NULL
CREATE TABLE dbo.Zwierze (
    id_zwierzecia  INT IDENTITY(1,1) CONSTRAINT PK_Zwierze PRIMARY KEY,
    imie           NVARCHAR(50) NOT NULL
        CONSTRAINT CK_Zwierze_imie CHECK (LEN(LTRIM(RTRIM(imie))) > 0),
    gatunek        NVARCHAR(30) NOT NULL
        CONSTRAINT CK_Zwierze_gatunek CHECK (gatunek IN (N'Pies', N'Kot', N'Inne')),
    rasa           NVARCHAR(50) NULL,
    data_przyjecia DATE NOT NULL
        CONSTRAINT DF_Zwierze_data DEFAULT (CAST(GETDATE() AS DATE)),
    data_oddania   DATE NULL,
    status         NVARCHAR(30) NOT NULL
        CONSTRAINT DF_Zwierze_status DEFAULT (N'W schronisku'),
    stan_zdrowia   NVARCHAR(100) NULL,
    notatki_opieki NVARCHAR(MAX) NULL
);
GO

IF OBJECT_ID(N'dbo.WizytaMedyczna', N'U') IS NULL
CREATE TABLE dbo.WizytaMedyczna (
    id_wizyty              INT IDENTITY(1,1) CONSTRAINT PK_WizytaMedyczna PRIMARY KEY,
    id_zwierzecia          INT NOT NULL
        CONSTRAINT FK_WizytaMedyczna_Zwierze FOREIGN KEY REFERENCES dbo.Zwierze(id_zwierzecia),
    utworzyl_pracownik_id  INT NULL
        CONSTRAINT FK_WizytaMedyczna_Osoba FOREIGN KEY REFERENCES dbo.Osoba(id_osoby),
    data_planowana         DATETIME2(0) NOT NULL,
    data_odbycia           DATETIME2(0) NULL,
    diagnoza               NVARCHAR(500) NULL,
    zalecenia              NVARCHAR(MAX) NULL
);
GO

IF OBJECT_ID(N'dbo.Zasob', N'U') IS NULL
CREATE TABLE dbo.Zasob (
    id_zasobu  INT IDENTITY(1,1) CONSTRAINT PK_Zasob PRIMARY KEY,
    nazwa      NVARCHAR(150) NOT NULL
        CONSTRAINT CK_Zasob_nazwa CHECK (LEN(LTRIM(RTRIM(nazwa))) > 0),
    kategoria  NVARCHAR(50) NOT NULL
        CONSTRAINT CK_Zasob_kategoria CHECK (kategoria IN (N'Karma', N'Zabawki', N'Higiena', N'Inne')),
    ilosc      DECIMAL(10,2) NOT NULL CONSTRAINT DF_Zasob_ilosc DEFAULT 0,
    jednostka  NVARCHAR(20) NOT NULL CONSTRAINT DF_Zasob_jednostka DEFAULT N'szt.'
);
GO

IF OBJECT_ID(N'dbo.Zadanie', N'U') IS NULL
CREATE TABLE dbo.Zadanie (
    id_zadania               INT IDENTITY(1,1) CONSTRAINT PK_Zadanie PRIMARY KEY,
    id_zwierzecia           INT NOT NULL
        CONSTRAINT FK_Zadanie_Zwierze FOREIGN KEY REFERENCES dbo.Zwierze(id_zwierzecia),
    przypisany_wolontariusz_id INT NULL
        CONSTRAINT FK_Zadanie_Przypisany FOREIGN KEY REFERENCES dbo.Osoba(id_osoby),
    typ_zadania             NVARCHAR(20) NOT NULL
        CONSTRAINT CK_Zadanie_typ CHECK (typ_zadania IN (N'Karmienie', N'Sprzatanie')),
    termin_planowany        DATETIME2(0) NOT NULL,
    data_wykonania          DATETIME2(0) NULL,
    wykonal_id              INT NULL
        CONSTRAINT FK_Zadanie_Wykonal FOREIGN KEY REFERENCES dbo.Osoba(id_osoby),
    notatka                 NVARCHAR(500) NULL
);
GO

IF OBJECT_ID(N'dbo.DziennikZdarzen', N'U') IS NULL
CREATE TABLE dbo.DziennikZdarzen (
    id_zdarzenia INT IDENTITY(1,1) CONSTRAINT PK_DziennikZdarzen PRIMARY KEY,
    id_osoby     INT NULL
        CONSTRAINT FK_DziennikZdarzen_Osoba FOREIGN KEY REFERENCES dbo.Osoba(id_osoby),
    tabela       NVARCHAR(100) NOT NULL,
    rekord_id    NVARCHAR(100) NOT NULL,
    typ_zmiany   NVARCHAR(20) NOT NULL,
    kiedy        DATETIME2(0) NOT NULL CONSTRAINT DF_DziennikZdarzen_kiedy DEFAULT SYSUTCDATETIME()
);
GO

IF INDEXPROPERTY(OBJECT_ID(N'dbo.Zwierze'), N'IX_Zwierze_gatunek', 'IndexID') IS NULL
    CREATE INDEX IX_Zwierze_gatunek ON dbo.Zwierze (gatunek) INCLUDE (imie, rasa);
GO
IF INDEXPROPERTY(OBJECT_ID(N'dbo.Zadanie'), N'IX_Zadanie_wolontariusz_termin', 'IndexID') IS NULL
    CREATE INDEX IX_Zadanie_wolontariusz_termin ON dbo.Zadanie (przypisany_wolontariusz_id, termin_planowany);
GO
IF INDEXPROPERTY(OBJECT_ID(N'dbo.WizytaMedyczna'), N'IX_WizytaMedyczna_zwierze', 'IndexID') IS NULL
    CREATE INDEX IX_WizytaMedyczna_zwierze ON dbo.WizytaMedyczna (id_zwierzecia);
GO

CREATE OR ALTER VIEW dbo.v_Psy AS
SELECT id_zwierzecia, imie, rasa, data_przyjecia, stan_zdrowia
FROM dbo.Zwierze WHERE gatunek = N'Pies';
GO

CREATE OR ALTER VIEW dbo.v_Statystyki AS
SELECT gatunek, COUNT(*) AS liczba_zwierzat,
       MIN(data_przyjecia) AS pierwsze_przyjecie, MAX(data_przyjecia) AS ostatnie_przyjecie
FROM dbo.Zwierze GROUP BY gatunek;
GO