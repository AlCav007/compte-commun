using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace CompteCommun.Models;

/// <summary>Un versement d'argent d'une personne à l'autre (table « remboursements »).</summary>
[Table("remboursements")]
public class Remboursement : BaseModel
{
    [PrimaryKey("id", false)]
    public string Id { get; set; } = "";

    /// <summary>Personne qui verse l'argent : « Alain » ou « Caro ».</summary>
    [Column("from_person")]
    public string DePersonne { get; set; } = Personnes.Caro;

    [Column("amount")]
    public decimal Montant { get; set; }

    /// <summary>Jour seulement, sans heure ni fuseau (colonne « date » de Postgres).</summary>
    [Column("date")]
    public DateTime Date { get => _date; set => _date = DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified); }
    private DateTime _date = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified);

    [Column("note")]
    public string Remarque { get; set; } = "";

    [Column("created_at", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public DateTime CreeLe { get; set; }

    [JsonIgnore]
    public string APersonne => Personnes.Autre(DePersonne);
}
