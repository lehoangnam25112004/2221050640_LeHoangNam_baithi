using _2221050640_baithi.Services;
using _2221050640_baithi.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace _2221050640_baithi.Controllers;

public class ImportController(KetQuaDanhGiaExcelImportService importService) : Controller
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    public IActionResult Index() => View(new ImportPageViewModel());

    [HttpGet]
    public IActionResult Template() =>
        File(importService.CreateTemplate(), ExcelContentType, "mau-ket-qua-danh-gia.xlsx");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Preview(IFormFile? file)
    {
        try
        {
            var preview = await importService.PreviewAsync(file);
            return View("Index", new ImportPageViewModel { Preview = preview });
        }
        catch (ExcelImportException exception)
        {
            return View("Index", new ImportPageViewModel { ErrorMessage = exception.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(string? token, AssessmentImportMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            return View("Index", new ImportPageViewModel
            {
                ErrorMessage = "Chế độ nhập dữ liệu không hợp lệ."
            });
        }

        try
        {
            var result = await importService.ConfirmAsync(token, mode);
            return View("Index", new ImportPageViewModel { Result = result });
        }
        catch (ExcelImportException exception)
        {
            return View("Index", new ImportPageViewModel { ErrorMessage = exception.Message });
        }
    }
}
