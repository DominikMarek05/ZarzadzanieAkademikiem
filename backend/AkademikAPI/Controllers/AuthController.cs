using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AkademikAPI.Data;
using AkademikAPI.Models;

namespace AkademikAPI.Controllers;

/// <summary>
/// Kontroler uwierzytelniania studentów i personelu technicznego.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AkademikDbContext _context;

    /// <summary>
    /// Inicjalizacja kontrolera ze wstrzykniętym kontekstem bazy danych Entity Framework Core.
    /// </summary>
    public AuthController(AkademikDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Logowanie studenta na podstawie numeru indeksu oraz pobranie podstawowych danych lokalowych.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        // Walidacja obecności numeru indeksu w żądaniu
        if (request == null || string.IsNullOrWhiteSpace(request.StudentNumber))
        {
            return BadRequest("Numer indeksu/albumu studenta jest wymagany.");
        }

        var normalizedNumber = request.StudentNumber.Trim();

        // Weryfikacja wyłącznie w tabeli students
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentNumber == normalizedNumber);

        if (student == null)
        {
            return Unauthorized(new { message = "Nie znaleziono studenta o podanym numerze indeksu w tabeli students." });
        }

        // Pobranie imienia i nazwiska z tabeli users na podstawie klucza student.UserId
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == student.UserId);

        // Pobranie numeru pokoju i nazwy akademika dla studenta z przypisanym pokojem
        string? roomNumber = null;
        string? dormitoryName = null;
        if (student.RoomId.HasValue)
        {
            var roomInfo = await (from p in _context.Pokoje
                                  join u in _context.Units on p.UnitId equals u.Id
                                  join d in _context.Dormitories on u.DormitoryId equals d.Id
                                  where p.Id == student.RoomId.Value
                                  select new
                                  {
                                      RoomNumber = $"{u.UnitNumber}/{p.RoomPrefix}",
                                      DormitoryName = d.Name
                                  }).FirstOrDefaultAsync();

            if (roomInfo != null)
            {
                roomNumber = roomInfo.RoomNumber;
                dormitoryName = roomInfo.DormitoryName;
            }
        }

        // Zwrócenie profilu zalogowanego studenta
        return Ok(new
        {
            message = "Logowanie udane.",
            student = new
            {
                id = student.Id,
                userId = student.UserId,
                studentNumber = student.StudentNumber,
                fieldOfStudy = student.FieldOfStudy,
                yearOfStudy = student.YearOfStudy,
                roomId = student.RoomId,
                roomNumber,
                dormitoryName,
                name = user != null ? $"{user.FirstName} {user.LastName}" : null
            }
        });
    }

    /// <summary>
    /// Logowanie pracownika personelu technicznego lub administracji na podstawie adresu e-mail.
    /// </summary>
    [HttpPost("worker-login")]
    public async Task<IActionResult> WorkerLogin([FromBody] WorkerLoginRequest request)
    {
        // Walidacja obecności adresu e-mail w żądaniu
        if (request == null || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Adres e-mail pracownika jest wymagany." });
        }

        // Normalizacja adresu e-mail do postaci małych liter bez spacji brzegowych
        var normalizedEmail = request.Email.Trim().ToLower();

        // Weryfikacja pracownika w złączeniu tabel workers i users (wymagana rola Worker)
        var workerInfo = await (from w in _context.Workers
                                join u in _context.Users on w.UserId equals u.Id
                                where u.Email.ToLower() == normalizedEmail && u.Role == UserRole.Worker
                                select new
                                {
                                    w.Id,
                                    w.UserId,
                                    w.JobPosition,
                                    u.Email,
                                    u.FirstName,
                                    u.LastName
                                }).FirstOrDefaultAsync();

        // Zwrócenie błędu 401 w przypadku braku pasującego konta pracownika
        if (workerInfo == null)
        {
            return Unauthorized(new { message = "Nie znaleziono konta personelu o podanym adresie e-mail." });
        }

        // Zwrócenie danych zalogowanego pracownika
        return Ok(new
        {
            message = "Logowanie personelu udane.",
            worker = new
            {
                id = workerInfo.Id,
                userId = workerInfo.UserId,
                email = workerInfo.Email,
                jobPosition = workerInfo.JobPosition,
                name = $"{workerInfo.FirstName} {workerInfo.LastName}",
                role = "Worker"
            }
        });
    }

    /// <summary>
    /// Pobieranie podstawowych danych studenta z tabeli students na podstawie identyfikatora.
    /// </summary>
    [HttpGet("student/{id:int}")]
    public async Task<IActionResult> GetStudent(int id)
    {
        // Wyszukiwanie rekordu studenta w tabeli students
        var student = await _context.Students.FirstOrDefaultAsync(s => s.Id == id);
        return student == null ? NotFound("Nie znaleziono studenta.") : Ok(student);
    }
}

/// <summary>
/// Model żądania logowania studenta.
/// </summary>
public class LoginRequest
{
    public string StudentNumber { get; set; } = "";
}

/// <summary>
/// Model żądania logowania pracownika personelu.
/// </summary>
public class WorkerLoginRequest
{
    public string Email { get; set; } = "";
}
