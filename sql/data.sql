-- data.sql - dane przykladowe (tylko gdy tabele sa puste)
USE schronisko;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Osoba)
    INSERT INTO dbo.Osoba (imie, nazwisko, rola, kontakt, kod_karty_hash) VALUES
        (N'Anna',   N'Kowalska',   N'Kierownik',    N'anna.kowalska@schronisko.local',   N'HASH_KARTA_000'),
        (N'Marek',  N'Nowak',      N'Pracownik',    N'marek.nowak@schronisko.local',     N'HASH_KARTA_010'),
        (N'Zofia',  N'Zielinska',  N'Pracownik',    N'zofia.zielinska@schronisko.local', N'HASH_KARTA_011'),
        (N'Jan',    N'Wisniewski', N'Wolontariusz', N'jan.wisniewski@schronisko.local',  N'HASH_KARTA_100'),
        (N'Kasia',  N'Wojcik',     N'Wolontariusz', N'kasia.wojcik@schronisko.local',    N'HASH_KARTA_101');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Zwierze)
    INSERT INTO dbo.Zwierze (imie, gatunek, rasa, data_przyjecia, stan_zdrowia, notatki_opieki) VALUES
        (N'Burek',   N'Pies', N'Mieszaniec', '2026-09-01', N'Dobry',              N'Lubia spacery, spokojny w kojcu.'),
        (N'Luna',    N'Pies', N'Labrador',   '2026-10-02', N'Po zabiegu',         N'Kontrola szwow, dieta lekkostrawna.'),
        (N'Rex',     N'Pies', N'Owczarek',   '2026-08-20', N'Dobry',              N'Wymaga stalych godzin karmienia.'),
        (N'Mruczek', N'Kot',  N'Europejski', '2026-09-15', N'Wymaga szczepienia', N'Spokojny kot domowy.'),
        (N'Filemon', N'Kot',  NULL,          '2026-10-10', N'Dobry',              N'Ostrozny przy nowych osobach.'),
        (N'Kicia',   N'Kot',  N'Syjamski',   '2026-07-05', N'Odrobaczona',        N'Lubia zabawki z piorkami.'),
        (N'Kuba',    N'Inne', N'Krolik',     '2026-10-20', N'Dobry',              N'Swieze siano i warzywa codziennie.');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Zasob)
    INSERT INTO dbo.Zasob (nazwa, kategoria, ilosc, jednostka) VALUES
        (N'Karma sucha dla psow junior', N'Karma',   120.50, N'kg'),
        (N'Karma mokra dla kotow',       N'Karma',    85.00, N'puszki'),
        (N'Siano i warzywa dla krolikow',N'Karma',    24.00, N'kg'),
        (N'Pilki i szarpaki',            N'Zabawki',  30.00, N'szt.'),
        (N'Podklady i srodki czystosci', N'Higiena',  45.00, N'szt.');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.WizytaMedyczna)
    INSERT INTO dbo.WizytaMedyczna (id_zwierzecia, utworzyl_pracownik_id, data_planowana, data_odbycia, diagnoza, zalecenia) VALUES
        (2, 2, '2026-11-26 10:00:00', NULL,                  NULL,                  N'Sprawdzenie rany po zabiegu'),
        (4, 2, '2026-11-27 11:30:00', NULL,                  NULL,                  N'Szczepienie podstawowe'),
        (1, 3, '2026-11-10 09:00:00', '2026-11-10 09:20:00', N'Stan ogolny dobry',   N'Kontynuowac standardowa opieke');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Zadanie)
    INSERT INTO dbo.Zadanie (id_zwierzecia, przypisany_wolontariusz_id, typ_zadania, termin_planowany, data_wykonania, wykonal_id, notatka) VALUES
        (1, 4, N'Karmienie',  '2026-11-26 08:00:00', '2026-11-26 08:05:00', 4, N'Zjadl cala porcje'),
        (1, 5, N'Sprzatanie', '2026-11-26 09:00:00', NULL,                  NULL, N'Kojec nr 3'),
        (4, 4, N'Karmienie',  '2026-11-26 08:30:00', NULL,                  NULL, N'Porcja poranna');
GO

IF NOT EXISTS (SELECT 1 FROM dbo.DziennikZdarzen)
    INSERT INTO dbo.DziennikZdarzen (id_osoby, tabela, rekord_id, typ_zmiany) VALUES
        (2, N'Zwierze', N'1', N'INSERT'),
        (2, N'WizytaMedyczna', N'1', N'INSERT');
GO