using System.ComponentModel.DataAnnotations.Schema;
using NpgsqlTypes;

namespace AkademikAPI.Models;

/// <summary>
/// Status zgłoszenia usterki odpowiadający typowi enum 'report_status' w PostgreSQL.
/// </summary>
public enum ReportStatus
{
    [PgName("Pending")]
    Pending,

    [PgName("In Progress")]
    InProgress,

    [PgName("Resolved")]
    Resolved,

    [PgName("Rejected")]
    Rejected
}

/// <summary>
/// Reprezentuje zgłoszenie awarii lub usterki technicznej w tabeli fault_report.
/// </summary>
[Table("fault_report", Schema = "public")]
public class FaultReport
{
    [Column("id")]
    public int Id { get; set; }

    [Column("student_id")]
    public int StudentId { get; set; }

    [Column("title")]
    public string? Title { get; set; }

    [Column("location_type")]
    public string? LocationType { get; set; }

    [Column("location")]
    public string? Location { get; set; }

    [Column("description")]
    public string Description { get; set; } = string.Empty;

    [Column("photo")]
    public byte[] Photo { get; set; } = [];

    [Column("photo_content_type")]
    public string? PhotoContentType { get; set; }

    [Column("submission_date")]
    public DateOnly SubmissionDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [Column("status")]
    public ReportStatus Status { get; set; } = ReportStatus.Pending;

    [Column("staff_note")]
    public string? StaffNote { get; set; }
}
