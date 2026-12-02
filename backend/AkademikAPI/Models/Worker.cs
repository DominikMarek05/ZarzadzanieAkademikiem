using System.ComponentModel.DataAnnotations.Schema;

namespace AkademikAPI.Models;

/// <summary>
/// Reprezentuje pracownika personelu lub administracji w tabeli workers.
/// </summary>
[Table("workers", Schema = "public")]
public class Worker
{
    [Column("id")]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("job_position")]
    public string JobPosition { get; set; } = string.Empty;
}
