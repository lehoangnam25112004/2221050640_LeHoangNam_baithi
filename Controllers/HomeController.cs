using System.Diagnostics;
using _2221050640_baithi.Data;
using Microsoft.AspNetCore.Mvc;
using _2221050640_baithi.Models;
using _2221050640_baithi.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace _2221050640_baithi.Controllers;

public class HomeController(ApplicationDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index()
    {
        var passed = await dbContext.KetQuaDanhGia.CountAsync(item => item.DiemDanhGia >= 5);
        return View(new DashboardViewModel
        {
            TotalStandards = await dbContext.ChuanDauRa.CountAsync(),
            TotalStudentAssessments = await dbContext.KetQuaDanhGia
                .Select(item => item.MaSinhVien)
                .Distinct()
                .CountAsync(),
            PassedAssessments = passed,
            NotPassedAssessments = await dbContext.KetQuaDanhGia.CountAsync(item => item.DiemDanhGia < 5)
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
