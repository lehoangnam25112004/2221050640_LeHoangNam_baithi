using System.Globalization;
using System.IO.Compression;
using System.Xml;
using _2221050640_baithi.Data;
using _2221050640_baithi.Models;
using _2221050640_baithi.ViewModels;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace _2221050640_baithi.Services;

public sealed class ExcelImportException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class KetQuaDanhGiaExcelImportService(
    ApplicationDbContext dbContext,
    IMemoryCache memoryCache,
    ILogger<KetQuaDanhGiaExcelImportService> logger)
{
    private const long MaximumFileSize = 5 * 1024 * 1024;
    private const long MaximumExpandedSize = 50 * 1024 * 1024;
    private const int MaximumDataRows = 2000;
    private const string CacheKeyPrefix = "assessment-excel-preview:";
    private static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(20);
    private static readonly string[] Headers =
    [
        "MaSinhVien", "HoTenSinhVien", "DiemDanhGia", "NgayDanhGia", "MaChuan"
    ];

    public byte[] CreateTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("KetQuaDanhGia");
        for (var index = 0; index < Headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = Headers[index];
        }

        var header = sheet.Range(1, 1, 1, Headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        header.SetAutoFilter();
        sheet.SheetView.FreezeRows(1);
        sheet.Column(1).Style.NumberFormat.Format = "@";
        sheet.Column(5).Style.NumberFormat.Format = "@";
        sheet.Cell(2, 1).Value = "SV003";
        sheet.Cell(2, 2).Value = "Lê Hoàng Nam";
        sheet.Cell(2, 3).Value = 8.5;
        sheet.Cell(2, 4).Value = DateTime.Today;
        sheet.Cell(2, 4).Style.DateFormat.Format = "yyyy-MM-dd";
        sheet.Cell(2, 5).Value = "TH01";
        sheet.Columns().AdjustToContents();

        var guide = workbook.Worksheets.Add("HuongDan");
        guide.Cell(1, 1).Value = "Nhập dữ liệu tại trang KetQuaDanhGia từ dòng 2, giữ nguyên tên cột.";
        guide.Cell(2, 1).Value = "MaChuan phải trùng với mã chuẩn đầu ra đã có trong hệ thống.";
        guide.Cell(3, 1).Value = "DiemDanhGia phải từ 0 đến 10; NgayDanhGia dùng định dạng yyyy-MM-dd.";
        guide.Cell(4, 1).Value = "Mỗi cặp MaSinhVien và MaChuan chỉ được xuất hiện một lần trong file.";
        guide.Columns().AdjustToContents();

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    public async Task<AssessmentImportPreviewViewModel> PreviewAsync(IFormFile? file)
    {
        ValidateFile(file);

        using var stream = file!.OpenReadStream();
        using var workbook = LoadWorkbook(stream);
        var sheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new ExcelImportException("Tệp Excel không có trang tính.");
        var columns = ReadHeaders(sheet);
        var missing = Headers.Where(header => !columns.ContainsKey(header)).ToArray();
        if (missing.Length > 0)
        {
            throw new ExcelImportException($"Thiếu cột bắt buộc: {string.Join(", ", missing)}.");
        }

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow - 1 > MaximumDataRows)
        {
            throw new ExcelImportException($"Mỗi lần chỉ nhập tối đa {MaximumDataRows} dòng.");
        }

        var parsedRows = new List<ParsedRow>();
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            if (Headers.All(header => sheet.Cell(rowNumber, columns[header]).IsEmpty()))
            {
                continue;
            }

            parsedRows.Add(ParseRow(sheet, rowNumber, columns));
        }
        if (parsedRows.Count == 0)
        {
            throw new ExcelImportException("Tệp Excel chưa có dòng dữ liệu.");
        }

        var standards = await dbContext.ChuanDauRa.AsNoTracking()
            .Select(item => new { item.Id, item.MaChuan })
            .ToDictionaryAsync(item => item.MaChuan, item => item.Id, StringComparer.Ordinal);
        foreach (var row in parsedRows.Where(row =>
            row.Preview.Errors.Count == 0 && row.Record is not null))
        {
            if (!standards.TryGetValue(row.Record!.MaChuan, out var standardId))
            {
                row.Preview.Errors.Add("Mã chuẩn đầu ra không tồn tại.");
                row.Record = null;
                continue;
            }

            row.Record = row.Record with { ChuanDauRaId = standardId };
        }

        var repeatedKeys = parsedRows
            .Where(row => row.Record is not null && row.Preview.Errors.Count == 0)
            .GroupBy(row => KeyFor(row.Record!))
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet();
        foreach (var row in parsedRows.Where(row =>
            row.Record is not null && repeatedKeys.Contains(KeyFor(row.Record))))
        {
            row.Preview.IsFileDuplicate = true;
            row.Preview.Errors.Add("Cặp mã sinh viên và mã chuẩn xuất hiện nhiều lần trong file.");
        }

        var eligible = parsedRows
            .Where(row => row.Preview.Errors.Count == 0 && row.Record is not null)
            .Select(row => row.Record!)
            .ToArray();
        var existingKeys = await LoadExistingKeysAsync(eligible);
        foreach (var row in parsedRows.Where(row =>
            row.Record is not null && row.Preview.Errors.Count == 0))
        {
            row.Preview.IsDatabaseDuplicate = existingKeys.Contains(KeyFor(row.Record!));
        }

        var token = string.Empty;
        if (eligible.Length > 0)
        {
            token = Guid.NewGuid().ToString("N");
            memoryCache.Set(
                CacheKeyPrefix + token,
                new PendingImport(
                    token,
                    eligible,
                    existingKeys,
                    parsedRows.Count(row => row.Preview.Errors.Count > 0 && !row.Preview.IsFileDuplicate),
                    parsedRows.Count(row => row.Preview.IsFileDuplicate || row.Preview.IsDatabaseDuplicate)),
                PreviewLifetime);
        }

        return new AssessmentImportPreviewViewModel
        {
            Token = token,
            Rows = parsedRows.Select(row => row.Preview).ToArray()
        };
    }

    public async Task<AssessmentImportResultViewModel> ConfirmAsync(string? token, AssessmentImportMode mode)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            !memoryCache.TryGetValue<PendingImport>(CacheKeyPrefix + token, out var pending) ||
            pending is null || pending.Token != token)
        {
            throw new ExcelImportException("Bản xem trước đã hết hạn hoặc không hợp lệ. Hãy tải lại tệp.");
        }

        await pending.Gate.WaitAsync();
        try
        {
            if (!memoryCache.TryGetValue<PendingImport>(CacheKeyPrefix + token, out var current) ||
                !ReferenceEquals(current, pending))
            {
                throw new ExcelImportException("Bản xem trước đã hết hạn hoặc đã được sử dụng. Hãy tải lại tệp.");
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var standardIds = pending.Rows.Select(row => row.ChuanDauRaId).Distinct().ToArray();
                var currentStandardIds = new HashSet<int>();
                foreach (var batch in standardIds.Chunk(300))
                {
                    var ids = await dbContext.ChuanDauRa.AsNoTracking()
                        .Where(item => batch.Contains(item.Id))
                        .Select(item => item.Id)
                        .ToListAsync();
                    currentStandardIds.UnionWith(ids);
                }
                if (currentStandardIds.Count != standardIds.Length)
                {
                    throw new ExcelImportException("Danh sách chuẩn đầu ra đã thay đổi. Không có dữ liệu nào được ghi; hãy tải lại tệp.");
                }

                var existingEntities = await LoadExistingEntitiesAsync(pending.Rows);
                var currentKeys = existingEntities.Keys.ToHashSet();
                if (!pending.ExistingKeys.SetEquals(currentKeys))
                {
                    throw new ExcelImportException("Dữ liệu trùng đã thay đổi. Không có dữ liệu nào được ghi; hãy tải lại tệp.");
                }

                var added = 0;
                var updated = 0;
                var skipped = 0;
                foreach (var row in pending.Rows)
                {
                    var key = KeyFor(row);
                    if (existingEntities.TryGetValue(key, out var existing))
                    {
                        if (mode == AssessmentImportMode.Skip)
                        {
                            skipped++;
                            continue;
                        }

                        Apply(row, existing);
                        updated++;
                    }
                    else
                    {
                        dbContext.KetQuaDanhGia.Add(ToEntity(row));
                        added++;
                    }
                }

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                memoryCache.Remove(CacheKeyPrefix + token);
                return new AssessmentImportResultViewModel
                {
                    ValidRows = pending.Rows.Count,
                    ErrorRows = pending.ErrorRows,
                    DuplicateRows = pending.DuplicateRows,
                    Added = added,
                    Updated = updated,
                    Skipped = skipped
                };
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is SqliteException { SqliteErrorCode: 19 })
            {
                await transaction.RollbackAsync();
                logger.LogWarning(exception, "Assessment Excel import conflicted with database constraints.");
                throw new ExcelImportException("Dữ liệu đã thay đổi hoặc bị trùng. Không có dòng nào được ghi; hãy xem trước lại tệp.", exception);
            }
        }
        finally
        {
            pending.Gate.Release();
        }
    }

    private async Task<HashSet<AssessmentKey>> LoadExistingKeysAsync(IReadOnlyList<AssessmentRecord> rows)
    {
        var candidateKeys = rows.Select(KeyFor).ToHashSet();
        var codes = rows.Select(row => row.MaSinhVien).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var keys = new HashSet<AssessmentKey>();
        foreach (var batch in codes.Chunk(300))
        {
            var existing = await dbContext.KetQuaDanhGia.AsNoTracking()
                .Where(item => batch.Contains(item.MaSinhVien))
                .Select(item => new { item.MaSinhVien, item.ChuanDauRaId })
                .ToListAsync();
            foreach (var item in existing)
            {
                var key = new AssessmentKey(NormalizeKey(item.MaSinhVien), item.ChuanDauRaId);
                if (candidateKeys.Contains(key))
                {
                    keys.Add(key);
                }
            }
        }
        return keys;
    }

    private async Task<Dictionary<AssessmentKey, KetQuaDanhGia>> LoadExistingEntitiesAsync(
        IReadOnlyList<AssessmentRecord> rows)
    {
        var candidateKeys = rows.Select(KeyFor).ToHashSet();
        var codes = rows.Select(row => row.MaSinhVien).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var results = new Dictionary<AssessmentKey, KetQuaDanhGia>();
        foreach (var batch in codes.Chunk(300))
        {
            var entities = await dbContext.KetQuaDanhGia
                .Where(item => batch.Contains(item.MaSinhVien))
                .ToListAsync();
            foreach (var entity in entities)
            {
                var key = new AssessmentKey(NormalizeKey(entity.MaSinhVien), entity.ChuanDauRaId);
                if (candidateKeys.Contains(key))
                {
                    results[key] = entity;
                }
            }
        }
        return results;
    }

    private static ParsedRow ParseRow(IXLWorksheet sheet, int rowNumber, IReadOnlyDictionary<string, int> columns)
    {
        IXLCell Cell(string header) => sheet.Cell(rowNumber, columns[header]);
        var errors = new List<string>();
        var studentCode = ReadText(Cell("MaSinhVien"), "Mã sinh viên", errors);
        var fullName = ReadText(Cell("HoTenSinhVien"), "Họ tên sinh viên", errors);
        var score = ReadScore(Cell("DiemDanhGia"), errors);
        var date = ReadDate(Cell("NgayDanhGia"), errors);
        var standardCode = ReadText(Cell("MaChuan"), "Mã chuẩn", errors);
        if (studentCode.Length == 0)
        {
            errors.Add("Mã sinh viên không được để trống.");
        }
        else if (studentCode.Length > 20)
        {
            errors.Add("Mã sinh viên không được vượt quá 20 ký tự.");
        }
        if (fullName.Length == 0)
        {
            errors.Add("Họ tên sinh viên không được để trống.");
        }
        else if (fullName.Length > 100)
        {
            errors.Add("Họ tên sinh viên không được vượt quá 100 ký tự.");
        }
        if (standardCode.Length == 0)
        {
            errors.Add("Mã chuẩn không được để trống.");
        }
        else if (standardCode.Length > 20)
        {
            errors.Add("Mã chuẩn không được vượt quá 20 ký tự.");
        }

        var preview = new AssessmentImportRowViewModel
        {
            RowNumber = rowNumber,
            MaSinhVien = Display(Cell("MaSinhVien")),
            HoTenSinhVien = Display(Cell("HoTenSinhVien")),
            DiemDanhGia = Display(Cell("DiemDanhGia")),
            NgayDanhGia = Display(Cell("NgayDanhGia")),
            MaChuan = Display(Cell("MaChuan")),
            Errors = errors
        };
        var record = errors.Count == 0
            ? new AssessmentRecord(studentCode, fullName, score, date, standardCode, 0)
            : null;
        return new ParsedRow(preview, record);
    }

    private static string ReadText(IXLCell cell, string label, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add($"{label} không được là công thức.");
            return string.Empty;
        }

        return cell.DataType == XLDataType.Number && cell.TryGetValue<decimal>(out var number)
            ? number.ToString("0.################", CultureInfo.InvariantCulture).Trim()
            : cell.GetString().Trim();
    }

    private static double ReadScore(IXLCell cell, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add("Điểm đánh giá không được là công thức.");
            return 0;
        }

        decimal score;
        var parsed = cell.DataType == XLDataType.Number
            ? cell.TryGetValue(out score)
            : decimal.TryParse(cell.GetString().Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out score);
        if (!parsed)
        {
            errors.Add("Điểm đánh giá không phải số hợp lệ.");
            return 0;
        }
        if (score < 0 || score > 10)
        {
            errors.Add("Điểm đánh giá phải từ 0 đến 10.");
        }
        return (double)score;
    }

    private static DateTime ReadDate(IXLCell cell, ICollection<string> errors)
    {
        if (cell.HasFormula)
        {
            errors.Add("Ngày đánh giá không được là công thức.");
            return default;
        }
        if (cell.DataType == XLDataType.DateTime && cell.TryGetValue<DateTime>(out var excelDate))
        {
            return excelDate.Date;
        }

        var text = cell.GetString().Trim();
        if (DateTime.TryParseExact(text, ["yyyy-MM-dd", "dd/MM/yyyy"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return parsedDate.Date;
        }

        errors.Add("Ngày đánh giá phải là ngày hợp lệ (yyyy-MM-dd hoặc dd/MM/yyyy).");
        return default;
    }

    private static string Display(IXLCell cell) =>
        cell.HasFormula ? "(công thức)" : cell.GetFormattedString().Trim();

    private static Dictionary<string, int> ReadHeaders(IXLWorksheet sheet)
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in sheet.Row(1).CellsUsed())
        {
            if (cell.HasFormula)
            {
                throw new ExcelImportException("Tiêu đề cột không được là công thức.");
            }
            var header = cell.GetString().Trim();
            if (header.Length > 0 && !result.TryAdd(header, cell.Address.ColumnNumber))
            {
                throw new ExcelImportException($"Cột '{header}' bị lặp trong dòng tiêu đề.");
            }
        }
        return result;
    }

    private static void ValidateFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            throw new ExcelImportException("Vui lòng chọn tệp Excel cần nhập.");
        }
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            throw new ExcelImportException("Chỉ chấp nhận tệp Excel .xlsx.");
        }
        if (file.Length > MaximumFileSize)
        {
            throw new ExcelImportException("Tệp Excel không được vượt quá 5 MB.");
        }

        try
        {
            using var stream = file.OpenReadStream();
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            long expandedSize = 0;
            if (archive.Entries.Count is 0 or > 2048 ||
                archive.GetEntry("[Content_Types].xml") is null ||
                archive.GetEntry("xl/workbook.xml") is null)
            {
                throw new ExcelImportException("Tệp tải lên không phải tệp .xlsx hợp lệ.");
            }
            foreach (var entry in archive.Entries)
            {
                if (entry.Length > MaximumExpandedSize - expandedSize)
                {
                    throw new ExcelImportException("Nội dung giải nén của tệp Excel quá lớn.");
                }
                expandedSize += entry.Length;
            }
        }
        catch (Exception exception) when (exception is InvalidDataException or ArgumentOutOfRangeException)
        {
            throw new ExcelImportException("Tệp tải lên không phải tệp .xlsx hợp lệ.", exception);
        }
    }

    private XLWorkbook LoadWorkbook(Stream stream)
    {
        try
        {
            return new XLWorkbook(stream);
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or ArgumentException or FormatException or XmlException ||
            exception.GetType().Namespace?.StartsWith("ClosedXML", StringComparison.Ordinal) == true ||
            exception.GetType().Namespace?.StartsWith("DocumentFormat.OpenXml", StringComparison.Ordinal) == true)
        {
            logger.LogWarning(exception, "Could not read uploaded assessment workbook.");
            throw new ExcelImportException("Không thể đọc tệp Excel. Hãy kiểm tra định dạng và thử lại.", exception);
        }
    }

    private static void Apply(AssessmentRecord row, KetQuaDanhGia entity)
    {
        entity.MaSinhVien = row.MaSinhVien;
        entity.HoTenSinhVien = row.HoTenSinhVien;
        entity.DiemDanhGia = row.DiemDanhGia;
        entity.NgayDanhGia = row.NgayDanhGia;
        entity.ChuanDauRaId = row.ChuanDauRaId;
    }

    private static KetQuaDanhGia ToEntity(AssessmentRecord row) => new()
    {
        MaSinhVien = row.MaSinhVien,
        HoTenSinhVien = row.HoTenSinhVien,
        DiemDanhGia = row.DiemDanhGia,
        NgayDanhGia = row.NgayDanhGia,
        ChuanDauRaId = row.ChuanDauRaId
    };

    private static AssessmentKey KeyFor(AssessmentRecord row) =>
        new(NormalizeKey(row.MaSinhVien), row.ChuanDauRaId);

    private static string NormalizeKey(string studentCode) => studentCode.ToUpperInvariant();

    private sealed record AssessmentRecord(
        string MaSinhVien,
        string HoTenSinhVien,
        double DiemDanhGia,
        DateTime NgayDanhGia,
        string MaChuan,
        int ChuanDauRaId);

    private readonly record struct AssessmentKey(string MaSinhVien, int ChuanDauRaId);

    private sealed class ParsedRow(AssessmentImportRowViewModel preview, AssessmentRecord? record)
    {
        public AssessmentImportRowViewModel Preview { get; } = preview;
        public AssessmentRecord? Record { get; set; } = record;
    }

    private sealed class PendingImport(
        string token,
        IReadOnlyList<AssessmentRecord> rows,
        HashSet<AssessmentKey> existingKeys,
        int errorRows,
        int duplicateRows)
    {
        public string Token { get; } = token;
        public IReadOnlyList<AssessmentRecord> Rows { get; } = rows;
        public HashSet<AssessmentKey> ExistingKeys { get; } = existingKeys;
        public int ErrorRows { get; } = errorRows;
        public int DuplicateRows { get; } = duplicateRows;
        public SemaphoreSlim Gate { get; } = new(1, 1);
    }
}
