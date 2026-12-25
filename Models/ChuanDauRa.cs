using System.ComponentModel.DataAnnotations;

namespace _2221050640_baithi.Models;

public class ChuanDauRa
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

    public ICollection<KetQuaDanhGia> KetQuaDanhGias { get; set; } = new List<KetQuaDanhGia>();
}
