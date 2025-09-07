using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TreeApi.Data;
using TreeApi.DTO;
using static TreeApi.Validation.InputValidator;

namespace TreeApi.Controllers;

[ApiController]
[Authorize]
[Route("/api/v1/user/journal")]
public class JournalController : ControllerBase
{
    private readonly AppDbContext _db;
    public JournalController(AppDbContext db) { _db = db; }

    /// <summary>
    /// Returns the Ids of the filtered exception journal records as paginated list
    /// </summary>
    /// <param name="skip">How many records to skip</param>
    /// <param name="take">How many records to take</param>
    /// <param name="filter">Filtering object</param>
    /// <returns>Returns the short data of the journal records
    [HttpGet]
    [Route("{skip}/{take}")]
    public async Task<ActionResult<MRange_MJournalInfo>> GetRange(int skip, int take, [FromQuery] VJournalFilter? filter)
    {
        Validate(skip, "Skip parameter", 0);
        Validate(take, "Take parameter");
        if (filter?.Search != null)
            Validate(filter?.Search, "Search parameter");

        if (take > 50)
            take = 50;

        var q = _db.Journals.AsNoTracking();

        if (filter?.From is DateTime from)
            q = q.Where(j => j.CreatedAt >= from);
        if (filter?.To is DateTime to)
            q = q.Where(j => j.CreatedAt <= to);
        if (!string.IsNullOrWhiteSpace(filter?.Search))
            q = q.Where(j => j.Text.ToLower().Contains(filter!.Search!.ToLower()));

        var items = await q
            .OrderBy(j => j.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Select(x => new MJournalInfo { Id = x.Id, EventId = x.EventId, CreatedAt = x.CreatedAt })
            .ToListAsync();

        return Ok(new MRange_MJournalInfo { Skip = skip, Count = items.Count, Items = items });
    }

    /// <summary>
    /// Returns the <see cref="MJournal"/> for the specified id
    /// </summary>
    /// <param name="id">The journal record's Id</param>
    /// <returns>Returns status code = 200 and the <see cref="MJournal"/> for the specified id</returns>
    [HttpGet]
    [Route("{id}")]
    public async Task<ActionResult<MJournal>> GetSingle(long id)
    {
        Validate(id, "Id");

        var j = await _db.Journals.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);

        if (j == null)
            return NotFound();

        return Ok(new MJournal { Id = j.Id, EventId = j.EventId, CreatedAt = j.CreatedAt, Text = j.Text });
    }
}
