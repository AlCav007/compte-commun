using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace CompteCommun.Models;

/// <summary>Une dépense payée par l'une des deux personnes (table « depenses »).</summary>
[Table("depenses")]
public class Depense : BaseModel
{
    [PrimaryKey("id", false)]
    public string Id { get; set; } = "";

    /// <summary>« Alain » ou « Caro ».</summary>
    [Column("payer")]
    public string Payeur { get; set; } = Personnes.Alain;

    [Column("amount")]
    public decimal Montant { get; set; }

    /// <summary>Jour seulement, sans heure ni fuseau (colonne « date » de Postgres).</summary>
    [Column("date")]
    public DateTime Date { get => _date; set => _date = DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified); }
    private DateTime _date = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified);

    [Column("label")]
    public string Libelle { get; set; } = "";

    [Column("category")]
    public string Categorie { get; set; } = Categories.Defaut;

    /// <summary>Part due par l'autre : 0,5 (partagé 50/50) ou 1 (entièrement pour l'autre).</summary>
    [Column("part")]
    public decimal Part { get; set; } = 0.5m;

    [Column("note")]
    public string Remarque { get; set; } = "";

    /// <summary>Ligne marquée « à vérifier ».</summary>
    [Column("verify")]
    public bool AVerifier { get; set; }

    [Column("source")]
    public string? Source { get; set; }

    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTime CreeLe { get; set; }

    /// <summary>Montant que l'autre personne doit au payeur pour cette dépense.</summary>
    [JsonIgnore]
    public decimal Du => Math.Round(Montant * Part, 2);

    [JsonIgnore]
    public bool PourLAutre => Part >= 1m;
}
