using System.ComponentModel.DataAnnotations;

namespace _2221050640_baithi.ViewModels;

public class ChuanDauRaFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã chuẩn.")]
    [StringLength(20, ErrorMessage = "Mã chuẩn không được vượt quá 20 ký tự.")]
    public string MaChuan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên chuẩn.")]
    [StringLength(100, ErrorMessage = "Tên chuẩn không được vượt quá 100 ký tự.")]
    public string TenChuan { get; set; } = string.Empty;

    public string? MoTa { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mức độ.")]
    [StringLength(50, ErrorMessage = "Mức độ không được vượt quá 50 ký tự.")]
    public string MucDo { get; set; } = string.Empty;
}

public class ChuanDauRaRowViewModel
{
    public int Id { get; init; }
    public string MaChuan { get; init; } = string.Empty;
    public string TenChuan { get; init; } = string.Empty;
    public string? MoTa { get; init; }
    public string MucDo { get; init; } = string.Empty;
    public int SoKetQua { get; init; }
}

public class ChuanDauRaListViewModel
{
    public string SearchTerm { get; init; } = string.Empty;
    public int CurrentPage { get; init; }
    public int TotalPages { get; init; }
    public int TotalItems { get; init; }
    public IReadOnlyList<ChuanDauRaRowViewModel> Items { get; init; } = [];
}
