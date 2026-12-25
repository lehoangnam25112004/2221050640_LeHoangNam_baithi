using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace _2221050640_baithi.ViewModels;

public class KetQuaDanhGiaFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên.")]
    [StringLength(20, ErrorMessage = "Mã sinh viên không được vượt quá 20 ký tự.")]
    public string MaSinhVien { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên sinh viên.")]
    [StringLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự.")]
    public string HoTenSinhVien { get; set; } = string.Empty;

    [ModelBinder(BinderType = typeof(InvariantDoubleModelBinder))]
    [Required(ErrorMessage = "Vui lòng nhập điểm đánh giá.")]
    [Range(0, 10, ErrorMessage = "Điểm đánh giá phải từ 0 đến 10.")]
    public double? DiemDanhGia { get; set; }

    [BindRequired]
    [Required(ErrorMessage = "Vui lòng nhập ngày đánh giá.")]
    [DataType(DataType.Date)]
    public DateTime NgayDanhGia { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Vui lòng chọn chuẩn đầu ra.")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn chuẩn đầu ra.")]
    public int ChuanDauRaId { get; set; }

    public IReadOnlyList<StandardOptionViewModel> Standards { get; set; } = [];
}

public class StandardOptionViewModel
{
    public int Id { get; init; }
    public string MaChuan { get; init; } = string.Empty;
    public string TenChuan { get; init; } = string.Empty;
}

public class KetQuaDanhGiaRowViewModel
{
    public int Id { get; init; }
    public string MaSinhVien { get; init; } = string.Empty;
    public string HoTenSinhVien { get; init; } = string.Empty;
    public double DiemDanhGia { get; init; }
    public DateTime NgayDanhGia { get; init; }
    public int ChuanDauRaId { get; init; }
    public string MaChuan { get; init; } = string.Empty;
    public string TenChuan { get; init; } = string.Empty;
}

public class KetQuaDanhGiaListViewModel
{
    public string SearchTerm { get; init; } = string.Empty;
    public int CurrentPage { get; init; }
    public int TotalPages { get; init; }
    public int TotalItems { get; init; }
    public IReadOnlyList<KetQuaDanhGiaRowViewModel> Items { get; init; } = [];
}
