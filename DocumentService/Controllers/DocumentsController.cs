using DocumentService.Data;
using DocumentService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentService.Controllers;

[ApiController]
[Route("api/documents")]
public class DocumentsController : ControllerBase
{
    private readonly DocDbContext _db;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(DocDbContext db, ILogger<DocumentsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // Инициализация хранилища для заявки (вызывается синхронно из ApplicationService)
    [HttpPost("init/{applicationId}")]
    public async Task<IActionResult> InitStorage(int applicationId)
    {
        var existing = await _db.Storages.FirstOrDefaultAsync(s => s.ApplicationId == applicationId);
        if (existing != null) return Ok(existing);

        var storage = new DocumentStorage { ApplicationId = applicationId, Initialized = true };
        _db.Storages.Add(storage);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Storage initialized for application {Id}", applicationId);
        return Ok(storage);
    }

    // Загрузка документа (эмуляция — сохраняем метаданные)
    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromBody] UploadDocumentDto dto)
    {
        var storage = await _db.Storages.FirstOrDefaultAsync(s => s.ApplicationId == dto.ApplicationId);
        if (storage == null)
            return BadRequest(new { error = "Storage not initialized for this application" });

        var doc = new Document
        {
            ApplicationId = dto.ApplicationId,
            FileName = dto.FileName,
            FileType = dto.FileType,
            FileSize = dto.FileSize,
            StoragePath = $"/storage/app_{dto.ApplicationId}/{dto.FileName}"
        };
        _db.Documents.Add(doc);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Document {Name} uploaded for application {AppId}", dto.FileName, dto.ApplicationId);
        return Ok(doc);
    }

    [HttpGet("by-application/{applicationId}")]
    public async Task<IActionResult> GetByApplication(int applicationId) =>
        Ok(await _db.Documents.Where(d => d.ApplicationId == applicationId).ToListAsync());

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var doc = await _db.Documents.FindAsync(id);
        if (doc is null) return NotFound();
        _db.Documents.Remove(doc);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public record UploadDocumentDto(int ApplicationId, string FileName, string FileType, long FileSize);
