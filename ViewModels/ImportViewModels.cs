namespace _2221050640_baithi.ViewModels;

public enum AssessmentImportMode
{
    Skip,
    Overwrite
}

public class ImportPageViewModel
{
    public string? ErrorMessage { get; init; }
    public AssessmentImportPreviewViewModel? Preview { get; init; }
    public AssessmentImportResultViewModel? Result { get; init; }
}

public class AssessmentImportPreviewViewModel
{
    public string Token { get; init; } = string.Empty;
    public IReadOnlyList<AssessmentImportRowViewModel> Rows { get; init; } = [];
    public int ValidRows => Rows.Count(row => row.Errors.Count == 0 && !row.IsFileDuplicate);
    public int ErrorRows => Rows.Count(row => row.Errors.Count > 0 && !row.IsFileDuplicate);
    public int FileDuplicates => Rows.Count(row => row.IsFileDuplicate);
    public int ExistingDuplicates => Rows.Count(row => row.IsDatabaseDuplicate);
    public bool CanConfirm => !string.IsNullOrEmpty(Token) && ValidRows > 0;
}

public class AssessmentImportRowViewModel
{
    public int RowNumber { get; init; }
    public string MaSinhVien { get; init; } = string.Empty;
    public string HoTenSinhVien { get; init; } = string.Empty;
    public string DiemDanhGia { get; init; } = string.Empty;
    public string NgayDanhGia { get; init; } = string.Empty;
    public string MaChuan { get; init; } = string.Empty;
    public bool IsFileDuplicate { get; set; }
    public bool IsDatabaseDuplicate { get; set; }
    public List<string> Errors { get; init; } = [];
}

public class AssessmentImportResultViewModel
{
    public int ValidRows { get; init; }
    public int ErrorRows { get; init; }
    public int DuplicateRows { get; init; }
    public int Added { get; init; }
    public int Updated { get; init; }
    public int Skipped { get; init; }
}
