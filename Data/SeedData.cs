using _2221050640_baithi.Models;
using Microsoft.EntityFrameworkCore;

namespace _2221050640_baithi.Data;

public static class SeedData
{
    public static async Task SeedAsync(ApplicationDbContext dbContext)
    {
        var standards = new[]
        {
            new ChuanDauRa
            {
                MaChuan = "TH01",
                TenChuan = "Sử dụng máy tính cơ bản",
                MoTa = "Thao tác với hệ điều hành, tệp và thư mục.",
                MucDo = "Cơ bản"
            },
            new ChuanDauRa
            {
                MaChuan = "TH02",
                TenChuan = "Ứng dụng tin học văn phòng",
                MoTa = "Sử dụng phần mềm văn phòng trong học tập và công việc.",
                MucDo = "Ứng dụng"
            }
        };

        foreach (var standard in standards)
        {
            if (!await dbContext.ChuanDauRa.AnyAsync(item => item.MaChuan == standard.MaChuan))
            {
                dbContext.ChuanDauRa.Add(standard);
            }
        }

        await dbContext.SaveChangesAsync();

        var standardIds = await dbContext.ChuanDauRa
            .Where(item => item.MaChuan == "TH01" || item.MaChuan == "TH02")
            .ToDictionaryAsync(item => item.MaChuan, item => item.Id);

        var results = new[]
        {
            new KetQuaDanhGia
            {
                MaSinhVien = "SV001",
                HoTenSinhVien = "Nguyễn Minh Anh",
                DiemDanhGia = 8.5,
                NgayDanhGia = new DateTime(2026, 1, 15),
                ChuanDauRaId = standardIds["TH01"]
            },
            new KetQuaDanhGia
            {
                MaSinhVien = "SV002",
                HoTenSinhVien = "Trần Quốc Bình",
                DiemDanhGia = 4.5,
                NgayDanhGia = new DateTime(2026, 1, 20),
                ChuanDauRaId = standardIds["TH02"]
            }
        };

        foreach (var result in results)
        {
            if (!await dbContext.KetQuaDanhGia.AnyAsync(item =>
                item.MaSinhVien == result.MaSinhVien &&
                item.ChuanDauRaId == result.ChuanDauRaId))
            {
                dbContext.KetQuaDanhGia.Add(result);
            }
        }

        await dbContext.SaveChangesAsync();
    }
}
