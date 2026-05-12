using ApplicationService.Data;
using ApplicationService.Models;
using ApplicationService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace ApplicationService.Controllers;

[ApiController]
[Route("api/applications")]
public class ApplicationsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpFactory;
    private readonly RabbitMqPublisher _publisher;
    private readonly ILogger<ApplicationsController> _logger;

    public ApplicationsController(AppDbContext db, IHttpClientFactory httpFactory,
        RabbitMqPublisher publisher, ILogger<ApplicationsController> logger)
    {
        _db = db;
        _httpFactory = httpFactory;
        _publisher = publisher;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Applications.OrderByDescending(a => a.CreatedAt).ToListAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var app = await _db.Applications.FindAsync(id);
        return app is null ? NotFound() : Ok(app);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateApplicationDto dto)
    {
        var app = new PermitApplication
        {
            ApplicantName = dto.ApplicantName,
            ProjectName = dto.ProjectName,
            Address = dto.Address,
            BuildingType = dto.BuildingType,
            AreaSqMeters = dto.AreaSqMeters,
            Floors = dto.Floors,
            Status = "Submitted"
        };
        _db.Applications.Add(app);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Application {Id} created by {Name}", app.Id, app.ApplicantName);

        // СИНХРОННЫЙ вызов DocumentService — инициализация хранилища документов для заявки
        try
        {
            var docClient = _httpFactory.CreateClient("DocumentService");
            await docClient.PostAsync($"api/documents/init/{app.Id}",
                new StringContent("{}", Encoding.UTF8, "application/json"));
            _logger.LogInformation("Document storage initialized for application {Id}", app.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "DocumentService unavailable for application {Id}", app.Id);
        }

        return CreatedAtAction(nameof(GetById), new { id = app.Id }, app);
    }

    [HttpPost("{id}/submit-for-review")]
    public async Task<IActionResult> SubmitForReview(int id)
    {
        var app = await _db.Applications.FindAsync(id);
        if (app is null) return NotFound();
        if (app.Status != "Submitted")
            return BadRequest(new { error = "Application already processed" });

        app.Status = "UnderReview";
        await _db.SaveChangesAsync();

        // СИНХРОННЫЙ вызов DecisionService — автоматическая проверка
        try
        {
            var decClient = _httpFactory.CreateClient("DecisionService");
            var payload = JsonSerializer.Serialize(new
            {
                ApplicationId = app.Id,
                app.BuildingType,
                app.AreaSqMeters,
                app.Floors,
                app.Address
            });
            var response = await decClient.PostAsync("api/decisions/check",
                new StringContent(payload, Encoding.UTF8, "application/json"));

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DecisionResult>();
                app.Status = result?.Approved == true ? "Approved" : "Rejected";
                app.DecisionComment = result?.Comment;
                app.DecidedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                // АСИНХРОННОЕ уведомление через RabbitMQ
                _publisher.Publish("permit_decisions", new
                {
                    ApplicationId = app.Id,
                    app.ApplicantName,
                    app.ProjectName,
                    app.Status,
                    app.DecisionComment,
                    Timestamp = DateTime.UtcNow
                });
                _logger.LogInformation("Application {Id} decided: {Status}", app.Id, app.Status);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "DecisionService error for application {Id}", app.Id);
            app.Status = "Submitted";
            await _db.SaveChangesAsync();
        }

        return Ok(app);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var app = await _db.Applications.FindAsync(id);
        if (app is null) return NotFound();
        _db.Applications.Remove(app);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public record CreateApplicationDto(string ApplicantName, string ProjectName,
    string Address, string BuildingType, double AreaSqMeters, int Floors);
public record DecisionResult(bool Approved, string Comment);
