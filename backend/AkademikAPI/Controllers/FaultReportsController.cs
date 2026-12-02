using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AkademikAPI.Data;
using AkademikAPI.Models;

namespace AkademikAPI.Controllers;

/// <summary>
/// Kontroler cichego zgłaszania usterek (tabela fault_report) oraz kolejki personelu technicznego.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FaultReportsController : ControllerBase
{
    // Maksymalny dopuszczalny rozmiar załączonego zdjęcia (5 MB w bajtach)
    private const long MaxPhotoSizeBytes = 5 * 1024 * 1024;

    // Wartość zastępcza zapisywana w kolumnie 'photo' (NOT NULL) przy braku załączonego pliku graficznego
    private static readonly byte[] NoPhotoSentinel = Encoding.UTF8.GetBytes("brak zdjecia");

    private readonly AkademikDbContext _context;

    /// <summary>
    /// Inicjalizacja kontrolera ze wstrzykniętym kontekstem bazy danych Entity Framework Core.
    /// </summary>
    public FaultReportsController(AkademikDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Pobieranie informacji o przypisanym pokoju aktywnego mieszkańca na potrzeby automatycznego uzupełnienia lokalizacji.
    /// </summary>
    [HttpGet("student-room")]
    public async Task<IActionResult> GetStudentRoom([FromQuery] int studentId)
    {
        // Weryfikacja poprawności przekazanego identyfikatora studenta
        if (studentId <= 0)
            return BadRequest(new { message = "Nieprawidłowy identyfikator studenta." });

        // Wyszukiwanie rekordu studenta w tabeli students
        var student = await _context.Students.FirstOrDefaultAsync(s => s.Id == studentId);
        if (student == null)
            return NotFound(new { message = "Nie znaleziono studenta." });

        // Zwrócenie odpowiedzi z flagą hasRoom = false w przypadku braku przypisanego pokoju
        if (!student.RoomId.HasValue)
        {
            return Ok(new
            {
                hasRoom = false,
                roomId = (int?)null,
                roomNumber = (string?)null,
                dormitoryName = (string?)null,
                fullLabel = (string?)null
            });
        }

        // Pobranie pełnej etykiety pokoju i akademika na podstawie klucza RoomId
        var roomInfo = await ResolveRoomLabelAsync(student.RoomId.Value);
        return Ok(new
        {
            hasRoom = roomInfo != null,
            roomId = student.RoomId,
            roomNumber = roomInfo?.RoomNumber,
            dormitoryName = roomInfo?.DormitoryName,
            fullLabel = roomInfo?.FullLabel
        });
    }

    /// <summary>
    /// Tworzenie nowego zgłoszenia usterki w pokoju lub przestrzeni wspólnej wraz z opcjonalnym zdjęciem.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxPhotoSizeBytes + 1024 * 1024)]
    public async Task<IActionResult> CreateReport([FromForm] CreateFaultReportRequest request)
    {
        // Sprawdzenie poprawności identyfikatora studenta
        if (request.StudentId <= 0)
            return BadRequest(new { message = "Identyfikator studenta jest wymagany." });

        // Wyszukiwanie rekordu studenta w tabeli students
        var student = await _context.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId);
        if (student == null)
            return NotFound(new { message = "Nie znaleziono studenta w bazie danych." });

        // Weryfikacja statusu aktywnego mieszkańca (wymagany przypisany pokój)
        if (!student.RoomId.HasValue)
            return StatusCode(403, new { message = "Zgłaszać usterki mogą wyłącznie aktywni mieszkańcy akademika z przydzielonym pokojem." });

        // Walidacja wymaganego opisu problemu oraz jego maksymalnej długości
        var description = request.Description?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(description))
            return BadRequest(new { message = "Opis problemu jest wymagany." });

        if (description.Length > 2000)
            return BadRequest(new { message = "Opis problemu może zawierać maksymalnie 2000 znaków." });

        // Oczyszczenie opcjonalnego tytułu zgłoszenia oraz sprawdzenie limitu długości
        var title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();
        if (title != null && title.Length > 200)
            return BadRequest(new { message = "Tytuł zgłoszenia może zawierać maksymalnie 200 znaków." });

        // Ujednolicenie typu lokalizacji oraz ustalenie docelowej nazwy miejsca usterki
        var locationType = NormalizeLocationType(request.LocationType);
        string resolvedLocation;

        if (locationType == "Room")
        {
            // Automatyczne pobranie danych przypisanego pokoju studenta dla usterki w pokoju
            var roomInfo = await ResolveRoomLabelAsync(student.RoomId.Value);
            resolvedLocation = roomInfo?.FullLabel ?? $"Pokój #{student.RoomId.Value}";
        }
        else
        {
            // Walidacja ręcznie podanej lokalizacji dla przestrzeni wspólnej
            var customLocation = request.Location?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(customLocation))
                return BadRequest(new { message = "Podaj lokalizację przestrzeni wspólnej (np. kuchnia, korytarz, piętro)." });

            if (customLocation.Length > 200)
                return BadRequest(new { message = "Lokalizacja może zawierać maksymalnie 200 znaków." });

            resolvedLocation = customLocation;
        }

        // Odczyt i walidacja opcjonalnego zdjęcia (rozmiar oraz nagłówek binarny pliku)
        var (photoBytes, photoContentType, photoError) = await ReadAndValidatePhotoAsync(request.Photo);
        if (photoError != null)
            return BadRequest(new { message = photoError });

        // Utworzenie encji zgłoszenia z początkowym statusem Pending oraz bieżącą datą UTC
        var report = new FaultReport
        {
            StudentId = student.Id,
            Title = title,
            LocationType = locationType,
            Location = resolvedLocation,
            Description = description,
            Photo = photoBytes,
            PhotoContentType = photoContentType,
            SubmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = ReportStatus.Pending,
            StaffNote = null
        };

        // Zapisanie nowego zgłoszenia w tabeli fault_report
        _context.FaultReports.Add(report);
        await _context.SaveChangesAsync();

        // Zwrócenie kodu 201 Created z potwierdzeniem przyjęcia i danymi utworzonego zgłoszenia
        return CreatedAtAction(
            nameof(GetMyReports),
            new { studentId = student.Id },
            new
            {
                message = $"Zgłoszenie #{report.Id} zostało przyjęte i trafiło do kolejki personelu technicznego.",
                report = MapToDto(report)
            }
        );
    }

    /// <summary>
    /// Pobieranie listy zgłoszeń przypisanych do konkretnego studenta w celu śledzenia statusu naprawy.
    /// </summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMyReports([FromQuery] int studentId)
    {
        // Sprawdzenie poprawności przekazanego identyfikatora studenta
        if (studentId <= 0)
            return BadRequest(new { message = "Nieprawidłowy identyfikator studenta." });

        // Weryfikacja istnienia studenta o podanym ID w tabeli students
        var studentExists = await _context.Students.AnyAsync(s => s.Id == studentId);
        if (!studentExists)
            return NotFound(new { message = "Nie znaleziono studenta." });

        // Pobranie zgłoszeń studenta z tabeli fault_report posortowanych od najnowszych według daty i identyfikatora
        var reports = await _context.FaultReports
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.SubmissionDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync();

        // Mapowanie rekordów na lekkie obiekty DTO (bez przesyłania surowych bajtów zdjęcia)
        return Ok(reports.Select(r => MapToDto(r)));
    }

    /// <summary>
    /// Pobieranie załączonego do zgłoszenia zdjęcia jako pliku binarnego z właściwym nagłówkiem Content-Type.
    /// </summary>
    [HttpGet("{id:int}/photo")]
    public async Task<IActionResult> GetReportPhoto(int id)
    {
        // Wyszukiwanie zgłoszenia o wskazanym identyfikatorze w tabeli fault_report
        var report = await _context.FaultReports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
            return NotFound(new { message = "Nie znaleziono zgłoszenia." });

        // Sprawdzenie, czy zapisane bajty stanowią prawidłowy obraz (odrzucenie m.in. wartości zastępczej "brak zdjecia")
        var contentType = ResolveImageContentType(report.Photo, report.PhotoContentType);
        if (contentType == null)
            return NotFound(new { message = "Zgłoszenie nie zawiera zdjęcia." });

        // Zwrócenie surowych bajtów obrazu z rozpoznanym typem MIME
        return File(report.Photo, contentType);
    }

    /// <summary>
    /// Pobieranie kolejki zgłoszeń usterek dla personelu technicznego wraz z opcjonalnym filtrowaniem i podsumowaniem statusów.
    /// </summary>
    [HttpGet("queue")]
    public async Task<IActionResult> GetTechnicalQueue(
        [FromQuery] string? status,
        [FromQuery] string? locationType)
    {
        var query = _context.FaultReports.AsQueryable();

        // Ograniczenie zapytania po filtrze statusu (dla wartości innych niż "All")
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryParseStatus(status, out var parsedStatus))
                return BadRequest(new { message = "Nieprawidłowy filtr statusu zgłoszenia." });

            query = query.Where(r => r.Status == parsedStatus);
        }

        // Ograniczenie zapytania po typie lokalizacji (dla wartości innych niż "All")
        if (!string.IsNullOrWhiteSpace(locationType) && !locationType.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedLoc = NormalizeLocationType(locationType);
            query = query.Where(r => r.LocationType == normalizedLoc);
        }

        // Pobranie wszystkich zgłoszeń do wyliczenia globalnych liczników oraz zgłoszeń spełniających filtry
        var allReports = await _context.FaultReports.ToListAsync();
        var filteredReports = await query.ToListAsync();

        // Zbiorcze pobranie powiązanych studentów, użytkowników i etykiet pokoi w celu uniknięcia wielokrotnych zapytań w pętli
        var studentIds = filteredReports.Select(r => r.StudentId).Distinct().ToList();
        var students = await _context.Students
            .Where(s => studentIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id);

        var userIds = students.Values.Select(s => s.UserId).Distinct().ToList();
        var users = await _context.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id);

        var roomIds = students.Values.Where(s => s.RoomId.HasValue).Select(s => s.RoomId!.Value).Distinct().ToList();
        var roomLookup = await ResolveRoomLabelsBatchAsync(roomIds);

        // Sortowanie kolejki według priorytetu obsługi (Oczekujące -> W trakcie -> Naprawione -> Odrzucone), a następnie od najnowszych
        var ordered = filteredReports
            .OrderBy(r => GetQueuePriority(r.Status))
            .ThenByDescending(r => r.SubmissionDate)
            .ThenByDescending(r => r.Id)
            .Select(r =>
            {
                students.TryGetValue(r.StudentId, out var student);
                Users? user = null;
                if (student != null)
                    users.TryGetValue(student.UserId, out user);

                string? studentRoom = null;
                if (student?.RoomId != null && roomLookup.TryGetValue(student.RoomId.Value, out var label))
                    studentRoom = label;

                return MapToQueueDto(r, student, user, studentRoom);
            });

        // Zwrócenie podsumowania liczbowego statusów oraz posortowanej listy zgłoszeń do obsługi
        return Ok(new
        {
            summary = new
            {
                total = allReports.Count,
                pending = allReports.Count(r => r.Status == ReportStatus.Pending),
                inProgress = allReports.Count(r => r.Status == ReportStatus.InProgress),
                resolved = allReports.Count(r => r.Status == ReportStatus.Resolved),
                rejected = allReports.Count(r => r.Status == ReportStatus.Rejected)
            },
            items = ordered
        });
    }

    /// <summary>
    /// Aktualizacja statusu naprawy oraz opcjonalnej notatki serwisowej dla wybranego zgłoszenia.
    /// </summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateFaultStatusRequest request)
    {
        // Sprawdzenie obecności żądania oraz poprawności identyfikatora pracownika
        if (request == null || request.WorkerId <= 0)
            return BadRequest(new { message = "Identyfikator pracownika jest wymagany." });

        // Weryfikacja uprawnień w tabelach workers i users (wymagana rola Worker)
        var isValidWorker = await (from w in _context.Workers
                                   join u in _context.Users on w.UserId equals u.Id
                                   where w.Id == request.WorkerId && u.Role == UserRole.Worker
                                   select w.Id).AnyAsync();

        if (!isValidWorker)
            return StatusCode(403, new { message = "Tylko uprawniony personel techniczny lub administracja może zmieniać status zgłoszeń." });

        // Parsowanie nowego statusu zgłoszenia
        if (!TryParseStatus(request.Status, out var newStatus))
            return BadRequest(new { message = "Nieprawidłowy status zgłoszenia." });

        // Przycięcie białych znaków w notatce serwisowej oraz sprawdzenie limitu długości
        var staffNote = string.IsNullOrWhiteSpace(request.StaffNote) ? null : request.StaffNote.Trim();
        if (staffNote != null && staffNote.Length > 1000)
            return BadRequest(new { message = "Komentarz personelu może zawierać maksymalnie 1000 znaków." });

        // Wyszukiwanie docelowego zgłoszenia w tabeli fault_report
        var report = await _context.FaultReports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null)
            return NotFound(new { message = "Nie znaleziono zgłoszenia o podanym identyfikatorze." });

        // Zapisanie nowego statusu oraz notatki personelu w bazie danych
        report.Status = newStatus;
        report.StaffNote = staffNote;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = $"Status zgłoszenia #{report.Id} zmieniono na: {ToStatusLabel(report.Status)}.",
            report = MapToDto(report)
        });
    }

    /// <summary>
    /// Pobieranie z bazy pełnej informacji o pokoju (nazwa akademika oraz numer segmentu z prefiksem) dla pojedynczego roomId.
    /// </summary>
    private async Task<RoomLabelInfo?> ResolveRoomLabelAsync(int roomId)
    {
        return await (from p in _context.Pokoje
                      join u in _context.Units on p.UnitId equals u.Id
                      join d in _context.Dormitories on u.DormitoryId equals d.Id
                      where p.Id == roomId
                      select new RoomLabelInfo(
                          d.Name,
                          $"{u.UnitNumber}/{p.RoomPrefix}",
                          $"{d.Name}, pokój {u.UnitNumber}/{p.RoomPrefix}"
                      )).FirstOrDefaultAsync();
    }

    /// <summary>
    /// Zbiorcze pobieranie słownika etykiet pokoi dla podanej listy identyfikatorów roomIds.
    /// </summary>
    private async Task<Dictionary<int, string>> ResolveRoomLabelsBatchAsync(List<int> roomIds)
    {
        if (roomIds.Count == 0)
            return new Dictionary<int, string>();

        var rows = await (from p in _context.Pokoje
                          join u in _context.Units on p.UnitId equals u.Id
                          join d in _context.Dormitories on u.DormitoryId equals d.Id
                          where roomIds.Contains(p.Id)
                          select new
                          {
                              p.Id,
                              Label = $"{d.Name}, pokój {u.UnitNumber}/{p.RoomPrefix}"
                          }).ToListAsync();

        return rows.ToDictionary(x => x.Id, x => x.Label);
    }

    /// <summary>
    /// Odczyt opcjonalnego pliku zdjęcia, sprawdzenie limitu rozmiaru oraz weryfikacja formatu na podstawie sygnatury binarnej.
    /// </summary>
    private static async Task<(byte[] Bytes, string? ContentType, string? Error)> ReadAndValidatePhotoAsync(IFormFile? file)
    {
        // Zwrócenie bajtów napisu zastępczego i braku typu MIME przy braku załączonego pliku
        if (file == null || file.Length == 0)
            return (NoPhotoSentinel, null, null);

        if (file.Length > MaxPhotoSizeBytes)
            return ([], null, "Załączone zdjęcie nie może przekraczać 5 MB.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var bytes = ms.ToArray();

        // Sprawdzenie nagłówka binarnego pliku w celu odrzucenia plików niebędących obsługiwanymi obrazami
        var detectedType = DetectImageMagicBytes(bytes);
        if (detectedType == null)
            return ([], null, "Dozwolone są wyłącznie pliki graficzne (JPG, PNG, WEBP, GIF).");

        return (bytes, detectedType, null);
    }

    /// <summary>
    /// Ustalenie typu MIME obrazu po uprzedniej weryfikacji poprawności sygnatury pliku graficznego.
    /// </summary>
    private static string? ResolveImageContentType(byte[]? bytes, string? storedContentType)
    {
        var detected = DetectImageMagicBytes(bytes);
        if (detected == null)
            return null;

        return !string.IsNullOrWhiteSpace(storedContentType) ? storedContentType : detected;
    }

    /// <summary>
    /// Rozpoznawanie formatu obrazu (JPEG, PNG, GIF lub WEBP) na podstawie początkowych bajtów (tzw. magic bytes).
    /// </summary>
    private static string? DetectImageMagicBytes(byte[]? bytes)
    {
        if (bytes == null || bytes.Length < 4)
            return null;

        // Sygnatura JPEG: FF D8 FF
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";

        // Sygnatura PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytes.Length >= 8 &&
            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
            return "image/png";

        // Sygnatura GIF: ASCII "GIF8"
        if (bytes.Length >= 6 && bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38)
            return "image/gif";

        // Sygnatura WEBP: "RIFF" na bajtach 0..3 oraz "WEBP" na bajtach 8..11
        if (bytes.Length >= 12 &&
            bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
            bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
            return "image/webp";

        return null;
    }

    /// <summary>
    /// Ujednolicenie tekstowej nazwy typu lokalizacji do jednej ze stałych wartości: "CommonArea" albo "Room".
    /// </summary>
    private static string NormalizeLocationType(string? locationType)
    {
        if (!string.IsNullOrWhiteSpace(locationType) &&
            (locationType.Equals("CommonArea", StringComparison.OrdinalIgnoreCase) ||
             locationType.Equals("Common", StringComparison.OrdinalIgnoreCase)))
        {
            return "CommonArea";
        }

        return "Room";
    }

    /// <summary>
    /// Konwersja tekstowej nazwy statusu na wartość enuma ReportStatus (bez rozróżniania wielkości liter).
    /// </summary>
    private static bool TryParseStatus(string? value, out ReportStatus status)
    {
        status = ReportStatus.Pending;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        switch (value.Trim().ToLowerInvariant())
        {
            case "pending":
                status = ReportStatus.Pending;
                return true;
            case "inprogress":
            case "in progress":
                status = ReportStatus.InProgress;
                return true;
            case "resolved":
                status = ReportStatus.Resolved;
                return true;
            case "rejected":
                status = ReportStatus.Rejected;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Wyznaczenie wagi priorytetu używanej do sortowania kolejki personelu (najniższa wartość oznacza najwyższy priorytet).
    /// </summary>
    private static int GetQueuePriority(ReportStatus status) => status switch
    {
        ReportStatus.Pending => 0,
        ReportStatus.InProgress => 1,
        ReportStatus.Resolved => 2,
        ReportStatus.Rejected => 3,
        _ => 4
    };

    /// <summary>
    /// Mapowanie enuma ReportStatus na ustandaryzowany klucz tekstowy dla API.
    /// </summary>
    private static string ToStatusKey(ReportStatus status) => status switch
    {
        ReportStatus.Pending => "Pending",
        ReportStatus.InProgress => "InProgress",
        ReportStatus.Resolved => "Resolved",
        ReportStatus.Rejected => "Rejected",
        _ => "Pending"
    };

    /// <summary>
    /// Mapowanie enuma ReportStatus na polską etykietę przeznaczoną do wyświetlenia użytkownikowi.
    /// </summary>
    private static string ToStatusLabel(ReportStatus status) => status switch
    {
        ReportStatus.Pending => "Oczekujące",
        ReportStatus.InProgress => "W trakcie naprawy",
        ReportStatus.Resolved => "Naprawione",
        ReportStatus.Rejected => "Odrzucone",
        _ => "Oczekujące"
    };

    /// <summary>
    /// Mapowanie encji FaultReport na obiekt DTO zwracany studentowi (bez surowej tablicy bajtów zdjęcia).
    /// </summary>
    private static object MapToDto(FaultReport report)
    {
        var hasPhoto = ResolveImageContentType(report.Photo, report.PhotoContentType) != null;
        return new
        {
            id = report.Id,
            studentId = report.StudentId,
            title = report.Title,
            locationType = report.LocationType ?? "CommonArea",
            location = report.Location,
            description = report.Description,
            submissionDate = report.SubmissionDate.ToString("yyyy-MM-dd"),
            status = ToStatusKey(report.Status),
            statusLabel = ToStatusLabel(report.Status),
            hasPhoto,
            photoUrl = hasPhoto ? $"/api/faultreports/{report.Id}/photo" : null,
            staffNote = report.StaffNote
        };
    }

    /// <summary>
    /// Mapowanie encji FaultReport wraz z danymi studenta i jego pokoju na obiekt DTO dla kolejki personelu technicznego.
    /// </summary>
    private static object MapToQueueDto(FaultReport report, Student? student, Users? user, string? studentRoom)
    {
        var hasPhoto = ResolveImageContentType(report.Photo, report.PhotoContentType) != null;
        return new
        {
            id = report.Id,
            studentId = report.StudentId,
            studentNumber = student?.StudentNumber ?? "Brak",
            studentName = user != null ? $"{user.FirstName} {user.LastName}" : "Mieszkaniec",
            studentRoom,
            title = report.Title,
            locationType = report.LocationType ?? "CommonArea",
            location = report.Location,
            description = report.Description,
            submissionDate = report.SubmissionDate.ToString("yyyy-MM-dd"),
            status = ToStatusKey(report.Status),
            statusLabel = ToStatusLabel(report.Status),
            hasPhoto,
            photoUrl = hasPhoto ? $"/api/faultreports/{report.Id}/photo" : null,
            staffNote = report.StaffNote
        };
    }

    // Wewnętrzny rekord pomocniczy przechowujący składowe nazwy pokoju
    private sealed record RoomLabelInfo(string DormitoryName, string RoomNumber, string FullLabel);
}

/// <summary>
/// Model danych formularza przyjmowanego przy tworzeniu nowego zgłoszenia usterki.
/// </summary>
public class CreateFaultReportRequest
{
    public int StudentId { get; set; }
    public string? Title { get; set; }
    public string? LocationType { get; set; }
    public string? Location { get; set; }
    public string Description { get; set; } = string.Empty;
    public IFormFile? Photo { get; set; }
}

/// <summary>
/// Model danych żądania używanego przez personel do zmiany statusu zgłoszenia oraz dodania komentarza.
/// </summary>
public class UpdateFaultStatusRequest
{
    public int WorkerId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? StaffNote { get; set; }
}
