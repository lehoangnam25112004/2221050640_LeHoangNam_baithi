using System.ComponentModel.DataAnnotations;

namespace _2221050640_baithi.Models;

public class KetQuaDanhGia
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã sinh viên.")]
    [StringLength(20, ErrorMessage = "Mã sinh viên không được vượt quá 20 ký tự.")]
    public string MaSinhVien { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên sinh viên.")]
    [StringLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự.")]
    public string HoTenSinhVien { get; set; } = string.Empty;

    [Range(0, 10, ErrorMessage = "Điểm đánh giá phải từ 0 đến 10.")]
    public double DiemDanhGia { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày đánh giá.")]
    [DataType(DataType.Date)]
    public DateTime NgayDanhGia { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn chuẩn đầu ra.")]
    public int ChuanDauRaId { get; set; }

    public ChuanDauRa? ChuanDauRa { get; set; }
}
