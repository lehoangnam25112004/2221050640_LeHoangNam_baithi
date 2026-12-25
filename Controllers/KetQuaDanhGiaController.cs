using _2221050640_baithi.Data;
using _2221050640_baithi.Models;
using _2221050640_baithi.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace _2221050640_baithi.Controllers;

public class KetQuaDanhGiaController(ApplicationDbContext dbContext) : Controller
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
            ? PartialView("_KetQuaDanhGiaTable", await BuildListAsync(searchTerm, page))
            : BadRequest();
    }

    [HttpGet]
    public async Task<IActionResult> Create() =>
        PartialView("_CreateModal", await CreateFormAsync(new KetQuaDanhGiaFormViewModel()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KetQuaDanhGiaFormViewModel model)
    {
        Normalize(model);
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        if (!await dbContext.ChuanDauRa.AnyAsync(item => item.Id == model.ChuanDauRaId))
        {
            ModelState.AddModelError(nameof(model.ChuanDauRaId), "Chuẩn đầu ra không tồn tại.");
        }
        if (await dbContext.KetQuaDanhGia.AnyAsync(item =>
            item.MaSinhVien == model.MaSinhVien && item.ChuanDauRaId == model.ChuanDauRaId))
        {
            ModelState.AddModelError(nameof(model.MaSinhVien), "Sinh viên đã có kết quả cho chuẩn đầu ra này.");
        }
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        dbContext.KetQuaDanhGia.Add(new KetQuaDanhGia
        {
            MaSinhVien = model.MaSinhVien,
            HoTenSinhVien = model.HoTenSinhVien,
            DiemDanhGia = model.DiemDanhGia!.Value,
            NgayDanhGia = model.NgayDanhGia.Date,
            ChuanDauRaId = model.ChuanDauRaId
        });

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            ModelState.AddModelError(nameof(model.MaSinhVien), "Sinh viên đã có kết quả cho chuẩn đầu ra này.");
            return ValidationFailure();
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            ModelState.AddModelError(nameof(model.ChuanDauRaId), "Chuẩn đầu ra không còn tồn tại.");
            return ValidationFailure();
        }

        return Ok(new { message = "Đã thêm kết quả đánh giá." });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await dbContext.KetQuaDanhGia.AsNoTracking()
            .Include(item => item.ChuanDauRa)
            .SingleOrDefaultAsync(item => item.Id == id);
        return result is null ? NotFound() : PartialView("_DetailModal", result);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await dbContext.KetQuaDanhGia.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new KetQuaDanhGiaFormViewModel
            {
                Id = item.Id,
                MaSinhVien = item.MaSinhVien,
                HoTenSinhVien = item.HoTenSinhVien,
                DiemDanhGia = item.DiemDanhGia,
                NgayDanhGia = item.NgayDanhGia,
                ChuanDauRaId = item.ChuanDauRaId
            })
            .SingleOrDefaultAsync();
        return model is null
            ? NotFound()
            : PartialView("_EditModal", await CreateFormAsync(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, KetQuaDanhGiaFormViewModel model)
    {
        if (id != model.Id)
        {
            ModelState.AddModelError(nameof(model.Id), "Mã kết quả không hợp lệ.");
        }
        Normalize(model);
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        if (!await dbContext.ChuanDauRa.AnyAsync(item => item.Id == model.ChuanDauRaId))
        {
            ModelState.AddModelError(nameof(model.ChuanDauRaId), "Chuẩn đầu ra không tồn tại.");
        }
        if (await dbContext.KetQuaDanhGia.AnyAsync(item =>
            item.Id != id && item.MaSinhVien == model.MaSinhVien && item.ChuanDauRaId == model.ChuanDauRaId))
        {
            ModelState.AddModelError(nameof(model.MaSinhVien), "Sinh viên đã có kết quả cho chuẩn đầu ra này.");
        }
        if (!ModelState.IsValid)
        {
            return ValidationFailure();
        }

        var result = await dbContext.KetQuaDanhGia.FindAsync(id);
        if (result is null)
        {
            return NotFound();
        }

        result.MaSinhVien = model.MaSinhVien;
        result.HoTenSinhVien = model.HoTenSinhVien;
        result.DiemDanhGia = model.DiemDanhGia!.Value;
        result.NgayDanhGia = model.NgayDanhGia.Date;
        result.ChuanDauRaId = model.ChuanDauRaId;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            ModelState.AddModelError(nameof(model.MaSinhVien), "Sinh viên đã có kết quả cho chuẩn đầu ra này.");
            return ValidationFailure();
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            ModelState.AddModelError(nameof(model.ChuanDauRaId), "Chuẩn đầu ra không còn tồn tại.");
            return ValidationFailure();
        }

        return Ok(new { message = "Đã cập nhật kết quả đánh giá." });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await dbContext.KetQuaDanhGia.AsNoTracking()
            .Include(item => item.ChuanDauRa)
            .SingleOrDefaultAsync(item => item.Id == id);
        return result is null ? NotFound() : PartialView("_DeleteModal", result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await dbContext.KetQuaDanhGia.FindAsync(id);
        if (result is null)
        {
            return NotFound();
        }

        dbContext.KetQuaDanhGia.Remove(result);
        await dbContext.SaveChangesAsync();
        return Ok(new { message = "Đã xóa kết quả đánh giá." });
    }

    private async Task<KetQuaDanhGiaListViewModel> BuildListAsync(string? searchTerm, int page)
    {
        var search = searchTerm?.Trim() ?? string.Empty;
        var query = dbContext.KetQuaDanhGia.AsNoTracking().Include(item => item.ChuanDauRa).AsQueryable();
        if (search.Length > 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(item =>
                EF.Functions.Like(item.MaSinhVien, pattern, "\\") ||
                EF.Functions.Like(item.HoTenSinhVien, pattern, "\\") ||
                (item.ChuanDauRa != null && EF.Functions.Like(item.ChuanDauRa.MaChuan, pattern, "\\")) ||
                (item.ChuanDauRa != null && EF.Functions.Like(item.ChuanDauRa.TenChuan, pattern, "\\")));
        }

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);
        var items = await query.OrderBy(item => item.Id)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .Select(item => new KetQuaDanhGiaRowViewModel
            {
                Id = item.Id,
                MaSinhVien = item.MaSinhVien,
                HoTenSinhVien = item.HoTenSinhVien,
                DiemDanhGia = item.DiemDanhGia,
                NgayDanhGia = item.NgayDanhGia,
                ChuanDauRaId = item.ChuanDauRaId,
                MaChuan = item.ChuanDauRa!.MaChuan,
                TenChuan = item.ChuanDauRa.TenChuan
            })
            .ToListAsync();

        return new KetQuaDanhGiaListViewModel
        {
            SearchTerm = search,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalItems = totalItems,
            Items = items
        };
    }

    private async Task<KetQuaDanhGiaFormViewModel> CreateFormAsync(KetQuaDanhGiaFormViewModel model)
    {
        model.Standards = await dbContext.ChuanDauRa.AsNoTracking()
            .OrderBy(item => item.MaChuan)
            .Select(item => new StandardOptionViewModel
            {
                Id = item.Id,
                MaChuan = item.MaChuan,
                TenChuan = item.TenChuan
            })
            .ToListAsync();
        return model;
    }

    private void Normalize(KetQuaDanhGiaFormViewModel model)
    {
        model.MaSinhVien = model.MaSinhVien?.Trim() ?? string.Empty;
        model.HoTenSinhVien = model.HoTenSinhVien?.Trim() ?? string.Empty;
        if (model.MaSinhVien.Length == 0)
        {
            ModelState.AddModelError(nameof(model.MaSinhVien), "Vui lòng nhập mã sinh viên.");
        }
        if (model.HoTenSinhVien.Length == 0)
        {
            ModelState.AddModelError(nameof(model.HoTenSinhVien), "Vui lòng nhập họ tên sinh viên.");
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
