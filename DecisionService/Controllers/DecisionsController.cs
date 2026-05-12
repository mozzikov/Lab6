using DecisionService.Data;
using DecisionService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DecisionService.Controllers;

[ApiController]
[Route("api/decisions")]
public class DecisionsController : ControllerBase
{
    private readonly DecisionDbContext _db;
    private readonly ILogger<DecisionsController> _logger;

    public DecisionsController(DecisionDbContext db, ILogger<DecisionsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpPost("check")]
    public async Task<IActionResult> Check([FromBody] CheckRequest request)
    {
        _logger.LogInformation("Проверка заявки {Id}: тип={Type}, площадь={Area}, этажей={Floors}",
            request.ApplicationId, request.BuildingType, request.AreaSqMeters, request.Floors);

        var violations = new List<string>();
        var appliedRules = new List<string>();
        var type = request.BuildingType?.ToLower() ?? "";

        // Правило 1: Ограничение этажности
        var maxFloors = type switch
        {
            "residential" => 30,
            "commercial" => 20,
            "industrial" => 5,
            _ => 0
        };
        if (maxFloors > 0 && request.Floors > maxFloors)
        {
            violations.Add($"Для {TypeName(type).ToLower()} здания допускается не более {maxFloors} этажей, указано {request.Floors}");
            appliedRules.Add("ОграничениеЭтажности");
        }

        // Правило 2: Ограничение площади
        var maxArea = type switch
        {
            "residential" => 40000.0,
            "commercial" => 80000.0,
            "industrial" => 150000.0,
            _ => 0.0
        };
        if (maxArea > 0 && request.AreaSqMeters > maxArea)
        {
            violations.Add($"Площадь {request.AreaSqMeters:N0} м² превышает допустимый максимум {maxArea:N0} м² для {TypeName(type).ToLower()} здания");
            appliedRules.Add("ОграничениеПлощади");
        }

        // Правило 3: Плотность застройки
        var maxAreaPerFloor = type switch
        {
            "residential" => 3000.0,
            "commercial" => 5000.0,
            "industrial" => 30000.0,
            _ => 0.0
        };
        if (maxAreaPerFloor > 0 && request.Floors > 0)
        {
            var areaPerFloor = request.AreaSqMeters / request.Floors;
            if (areaPerFloor > maxAreaPerFloor)
            {
                violations.Add($"Слишком большая площадь на один этаж: {areaPerFloor:N0} м², допускается не более {maxAreaPerFloor:N0} м² для {TypeName(type).ToLower()} здания. Уменьшите общую площадь или увеличьте этажность");
                appliedRules.Add("ПлотностьЗастройки");
            }
        }

        // Правило 4: Минимальная площадь
        var minArea = type switch
        {
            "residential" => 150.0,
            "commercial" => 50.0,
            "industrial" => 200.0,
            _ => 0.0
        };
        if (minArea > 0 && request.AreaSqMeters < minArea)
        {
            violations.Add($"Площадь {request.AreaSqMeters:N0} м² ниже минимально допустимой {minArea:N0} м² для {TypeName(type).ToLower()} здания");
            appliedRules.Add("МинимальнаяПлощадь");
        }

        // Правило 5: Анализ рисков (эмуляция ИИ)
        appliedRules.Add("АнализРисков");
        var aiWarning = AnalyzeRisks(type, request.AreaSqMeters, request.Floors);
        if (aiWarning != null)
            violations.Add(aiWarning);

        // Итоговое решение
        var approved = violations.Count == 0;
        var comment = approved
            ? "Все параметры соответствуют нормам. Разрешение на строительство одобрено."
            : string.Join(". ", violations) + ".";

        var confidenceScore = Math.Max(0, 100 - violations.Count * 20);

        var decision = new Decision
        {
            ApplicationId = request.ApplicationId,
            Approved = approved,
            Comment = comment,
            RulesApplied = string.Join(", ", appliedRules),
            ConfidenceScore = confidenceScore
        };
        _db.Decisions.Add(decision);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Решение по заявке {Id}: {Status}",
            request.ApplicationId, approved ? "ОДОБРЕНО" : "ОТКЛОНЕНО");

        return Ok(new { approved, comment });
    }

    private static string? AnalyzeRisks(string type, double area, int floors)
    {
        if (type == "residential" && floors > 20 && area > 25000)
            return $"Жилое здание выше 20 этажей с площадью более 25 000 м² создаёт повышенную нагрузку на городскую инфраструктуру (дороги, коммуникации, парковки). Необходимо предоставить заключение о достаточности инфраструктуры";

        if (type == "industrial" && area > 100000)
            return $"Промышленный объект площадью более 100 000 м² требует проведения экологической экспертизы и оценки воздействия на окружающую среду перед выдачей разрешения";

        var loadFactor = (double)floors * area / 100000.0;
        if (loadFactor > 5.0)
            return $"Сочетание этажности ({floors} эт.) и площади ({area:N0} м²) указывает на крупномасштабный объект, для которого требуется дополнительная проверка несущей способности грунтов и инженерных сетей";

        return null;
    }

    private static string TypeName(string type) => type switch
    {
        "residential" => "Жилое",
        "commercial" => "Коммерческое",
        "industrial" => "Промышленное",
        _ => type
    };

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Decisions.OrderByDescending(d => d.CheckedAt).ToListAsync());

    [HttpGet("by-application/{applicationId}")]
    public async Task<IActionResult> GetByApplication(int applicationId) =>
        Ok(await _db.Decisions.Where(d => d.ApplicationId == applicationId).ToListAsync());

    [HttpGet("rules")]
    public async Task<IActionResult> GetRules() =>
        Ok(await _db.Rules.ToListAsync());
}

public record CheckRequest(int ApplicationId, string BuildingType, double AreaSqMeters, int Floors, string? Address);
