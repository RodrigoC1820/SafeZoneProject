using System.Linq;
using System.Web.Mvc;

public static class Dropdowns
{
    public static SelectList QuitoParishes(SafeZoneDbContext db, int? selectedId = null)
    {
        var items = db.Parishes
            .Where(p => p.IsActive)
            .OrderBy(p => p.ParishType)
            .ThenBy(p => p.ParishName)
            .Select(p => new { p.ParishId, p.ParishName })
            .ToList();

        return new SelectList(items, "ParishId", "ParishName", selectedId);
    }
}
