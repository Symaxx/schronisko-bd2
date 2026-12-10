using System.Data;
using Microsoft.Data.SqlClient;
using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Domena;

namespace Schronisko.Data;

public sealed class WizytaRepozytorium(IPolaczenieFactory fabryka) : RepozytoriumBazowe(fabryka), IWizytaRepozytorium
{
    public Task<IReadOnlyList<Wizyta>> PobierzAsync(int? idZwierzecia, CancellationToken ct = default) =>
        OdczytajAsync<IReadOnlyList<Wizyta>>(async c =>
        {
            await using var cmd = new SqlCommand(@"
                SELECT w.id_wizyty, w.id_zwierzecia, z.imie AS imie_zwierzecia,
                       w.data_planowana, w.data_odbycia, w.diagnoza, w.zalecenia
                FROM dbo.WizytaMedyczna w
                JOIN dbo.Zwierze z ON z.id_zwierzecia = w.id_zwierzecia
                WHERE (@id IS NULL OR w.id_zwierzecia = @id)
                ORDER BY CASE WHEN w.data_odbycia IS NULL THEN 0 ELSE 1 END, w.data_planowana", c);
            cmd.Dodaj("@id", SqlDbType.Int, idZwierzecia);

            var lista = new List<Wizyta>();
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
                lista.Add(new Wizyta(r.Liczba("id_wizyty"), r.Liczba("id_zwierzecia"), r.Tekst("imie_zwierzecia")!,
                    r.Data("data_planowana"), r.DataOpc("data_odbycia"), r.Tekst("diagnoza"), r.Tekst("zalecenia")));
            return lista;
        }, ct);

    public Task<int> PlanujAsync(NowaWizyta w, int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                INSERT INTO dbo.WizytaMedyczna (id_zwierzecia, utworzyl_pracownik_id, data_planowana, zalecenia)
                OUTPUT INSERTED.id_wizyty
                VALUES (@zwierze, @autor, @data, @zalecenia)", c, tx);
            cmd.Dodaj("@zwierze", SqlDbType.Int, w.IdZwierzecia);
            cmd.Dodaj("@autor", SqlDbType.Int, idAktora);
            cmd.Dodaj("@data", SqlDbType.DateTime2, w.DataPlanowana);
            cmd.Dodaj("@zalecenia", SqlDbType.NVarChar, w.Zalecenia, -1);
            var id = (int)(await cmd.ExecuteScalarAsync(ct))!;
            await Audyt.ZapiszAsync(c, tx, idAktora, "WizytaMedyczna", id, "INSERT", ct);
            return id;
        }, ct);

    public Task<bool> OdnotujOdbycieAsync(int idWizyty, DateTime kiedy, string diagnoza, string? zalecenia,
        int idAktora, CancellationToken ct = default) =>
        WTransakcjiAsync(async (c, tx) =>
        {
            await using var cmd = new SqlCommand(@"
                UPDATE dbo.WizytaMedyczna
                SET data_odbycia = @kiedy, diagnoza = @diagnoza, zalecenia = COALESCE(@zalecenia, zalecenia)
                WHERE id_wizyty = @id AND data_odbycia IS NULL", c, tx);
            cmd.Dodaj("@kiedy", SqlDbType.DateTime2, kiedy);
            cmd.Dodaj("@diagnoza", SqlDbType.NVarChar, diagnoza, 500);
            cmd.Dodaj("@zalecenia", SqlDbType.NVarChar, zalecenia, -1);
            cmd.Dodaj("@id", SqlDbType.Int, idWizyty);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) return false;
            await Audyt.ZapiszAsync(c, tx, idAktora, "WizytaMedyczna", idWizyty, "UPDATE", ct);
            return true;
        }, ct);
}
