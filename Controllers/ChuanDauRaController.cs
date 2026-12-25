using _2221050640_baithi.Data;
using _2221050640_baithi.Models;
using _2221050640_baithi.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace _2221050640_baithi.Controllers;

public class ChuanDauRaController(ApplicationDbContext dbContext) : Controller
{
    private const int PageSize = 10;

    [HttpGet]
    public async Task<IActionResult> Index(string? searchTerm, int page = 1)
    {
        return ModelState.IsValid ? View(await BuildListAsync(searchTerm, page)) : BadRequest();
    }

    [HttpGet]
    public async Task<IActionResult> Table(string? searchTerm, int page = 1)
    {
        return ModelState.IsValid
            ? PartialView("_ChuanDauRaTable", await BuildListAsync(searchTerm, page))
            : BadRequest();
    }

    [HttpGet]
    public IActionResult Create() => PartialView("_CreateModal", new ChuanDauRaFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ChuanDauRaFormViewModel model)
    {
        Normalize(model);
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        if (await dbContext.ChuanDauRa.AnyAsync(item => item.MaChuan == model.MaChuan))
        {
            ModelState.AddModelError(nameof(model.MaChuan), "Mã chuẩn đã tồn tại.");
            return ValidationFailure();
        }

        dbContext.ChuanDauRa.Add(new ChuanDauRa
        {
            MaChuan = model.MaChuan,
            TenChuan = model.TenChuan,
            MoTa = model.MoTa,
            MucDo = model.MucDo
        });

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            ModelState.AddModelError(nameof(model.MaChuan), "Mã chuẩn đã tồn tại.");
            return ValidationFailure();
        }

        return Ok(new { message = "Đã thêm chuẩn đầu ra." });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var standard = await dbContext.ChuanDauRa.AsNoTracking()
            .Include(item => item.KetQuaDanhGias)
            .SingleOrDefaultAsync(item => item.Id == id);
        return standard is null ? NotFound() : PartialView("_DetailModal", standard);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await dbContext.ChuanDauRa.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new ChuanDauRaFormViewModel
            {
                Id = item.Id,
                MaChuan = item.MaChuan,
                TenChuan = item.TenChuan,
                MoTa = item.MoTa,
                MucDo = item.MucDo
            })
            .SingleOrDefaultAsync();
        return model is null ? NotFound() : PartialView("_EditModal", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ChuanDauRaFormViewModel model)
    {
        if (id != model.Id)
        {
            ModelState.AddModelError(nameof(model.Id), "Mã chuẩn không hợp lệ.");
        }

        Normalize(model);
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        if (await dbContext.ChuanDauRa.AnyAsync(item =>
            item.Id != id && item.MaChuan == model.MaChuan))
        {
            ModelState.AddModelError(nameof(model.MaChuan), "Mã chuẩn đã tồn tại.");
            return ValidationFailure();
        }

        var standard = await dbContext.ChuanDauRa.FindAsync(id);
        if (standard is null)
        {
            return NotFound();
        }

        standard.MaChuan = model.MaChuan;
        standard.TenChuan = model.TenChuan;
        standard.MoTa = model.MoTa;
        standard.MucDo = model.MucDo;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            ModelState.AddModelError(nameof(model.MaChuan), "Mã chuẩn đã tồn tại.");
            return ValidationFailure();
        }

        return Ok(new { message = "Đã cập nhật chuẩn đầu ra." });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var standard = await dbContext.ChuanDauRa.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);
        return standard is null ? NotFound() : PartialView("_DeleteModal", standard);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var standard = await dbContext.ChuanDauRa.FindAsync(id);
        if (standard is null)
        {
            return NotFound();
        }

        if (await dbContext.KetQuaDanhGia.AnyAsync(item => item.ChuanDauRaId == id))
        {
            return BadRequest(new
            {
                message = "Không thể xóa chuẩn đầu ra đang được sử dụng.",
                errors = new Dictionary<string, string[]> { [string.Empty] = ["Không thể xóa chuẩn đầu ra đang được sử dụng."] }
            });
        }

        dbContext.ChuanDauRa.Remove(standard);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            return BadRequest(new
            {
                message = "Không thể xóa chuẩn đầu ra đang được sử dụng.",
                errors = new Dictionary<string, string[]> { [string.Empty] = ["Không thể xóa chuẩn đầu ra đang được sử dụng."] }
            });
        }

        return Ok(new { message = "Đã xóa chuẩn đầu ra." });
    }

    private async Task<ChuanDauRaListViewModel> BuildListAsync(string? searchTerm, int page)
    {
        var search = searchTerm?.Trim() ?? string.Empty;
        var query = dbContext.ChuanDauRa.AsNoTracking().AsQueryable();
        if (search.Length > 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(item =>
                EF.Functions.Like(item.MaChuan, pattern, "\\") ||
                EF.Functions.Like(item.TenChuan, pattern, "\\") ||
                EF.Functions.Like(item.MucDo, pattern, "\\"));
        }

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);
        var items = await query.OrderBy(item => item.MaChuan)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(item => new ChuanDauRaRowViewModel
            {
                Id = item.Id,
                MaChuan = item.MaChuan,
                TenChuan = item.TenChuan,
                MoTa = item.MoTa,
                MucDo = item.MucDo,
                SoKetQua = item.KetQuaDanhGias.Count
            })
            .ToListAsync();

        return new ChuanDauRaListViewModel
        {
            SearchTerm = search,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalItems = totalItems,
            Items = items
        };
    }

    private void Normalize(ChuanDauRaFormViewModel model)
    {
        model.MaChuan = model.MaChuan?.Trim() ?? string.Empty;
        model.TenChuan = model.TenChuan?.Trim() ?? string.Empty;
        model.MucDo = model.MucDo?.Trim() ?? string.Empty;
        model.MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim();
        if (model.MaChuan.Length == 0)
        {
            ModelState.AddModelError(nameof(model.MaChuan), "Vui lòng nhập mã chuẩn.");
        }
        if (model.TenChuan.Length == 0)
        {
            ModelState.AddModelError(nameof(model.TenChuan), "Vui lòng nhập tên chuẩn.");
        }
        if (model.MucDo.Length == 0)
        {
            ModelState.AddModelError(nameof(model.MucDo), "Vui lòng nhập mức độ.");
        }
    }

    private BadRequestObjectResult ValidationFailure()
    {
        var errors = ModelState.Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Giá trị không hợp lệ." : error.ErrorMessage).ToArray());
        return BadRequest(new { message = "Vui lòng kiểm tra dữ liệu.", errors });
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 };

    private static bool IsForeignKeyViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: 787 };
}
