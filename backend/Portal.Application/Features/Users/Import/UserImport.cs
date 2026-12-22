using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Users.Commands.InviteBatch;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Import;

public static class ImportStatus
{
    public const string Ready = "ready";
    public const string Invalid = "invalid";
    public const string Exists = "exists";
}

public class ImportRowError
{
    public string Field { get; set; } = string.Empty;

    /// <summary>email_missing, email_invalid, email_duplicate, name_missing, role_unknown, department_unknown, role_beyond, department_beyond.</summary>
    public string Code { get; set; } = string.Empty;
}

public class ImportRowDto
{
    public int Line { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string Status { get; set; } = ImportStatus.Ready;
    public List<ImportRowError> Errors { get; set; } = [];
}

public class ParsedImport
{
    public ErrorCode? Failure { get; set; }
    public List<ImportRowDto> Rows { get; set; } = [];
}

/// <summary>What a caller who is not an administrator may hand out: the role names they can assign and the department codes they can use.</summary>
public record ImportLimits(HashSet<string> RoleKeys, HashSet<string>? DepartmentCodes);

public static class UserImport
{
    public const int MaxRows = 1000;

    private static readonly string[] Required = ["email", "ho_ten"];

    public static string Fold(string value)
    {
        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }
        return builder.ToString().Replace('đ', 'd').Replace('Đ', 'D').ToLowerInvariant();
    }

    /// <summary>Reads CSV with quoted cells. The delimiter (comma or semicolon) comes from the header line.</summary>
    public static List<List<string>> ReadCells(string content)
    {
        var text = content.TrimStart('﻿');
        var firstLine = text.Split('\n')[0];
        var delimiter = firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ';' : ',';

        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else if (ch == '"')
                {
                    quoted = false;
                }
                else
                {
                    cell.Append(ch);
                }
                continue;
            }

            if (ch == '"')
            {
                quoted = true;
            }
            else if (ch == delimiter)
            {
                row.Add(cell.ToString());
                cell.Clear();
            }
            else if (ch == '\n' || ch == '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }
                row.Add(cell.ToString());
                cell.Clear();
                rows.Add(row);
                row = [];
            }
            else
            {
                cell.Append(ch);
            }
        }
        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            rows.Add(row);
        }
        return rows;
    }

    /// <summary>Parses and validates every row against the current data. Line numbers are file line numbers (the header is line 1).</summary>
    public static async Task<ParsedImport> EvaluateAsync(string content, IUnitOfWork uow, UserManager<AppUser> users, CancellationToken ct, ImportLimits? limits = null)
    {
        var result = new ParsedImport();
        var cells = ReadCells(content);
        if (cells.Count == 0)
        {
            result.Failure = ErrorCode.IMPORT_EMPTY;
            return result;
        }

        var header = cells[0].Select(c => Fold(c)).ToList();
        if (Required.Any(r => !header.Contains(r)))
        {
            result.Failure = ErrorCode.IMPORT_HEADER_INVALID;
            return result;
        }

        var data = new List<(int Line, List<string> Cells)>();
        for (var i = 1; i < cells.Count; i++)
        {
            if (cells[i].All(c => string.IsNullOrWhiteSpace(c)))
            {
                continue;
            }
            data.Add((i + 1, cells[i]));
        }
        if (data.Count == 0)
        {
            result.Failure = ErrorCode.IMPORT_EMPTY;
            return result;
        }
        if (data.Count > MaxRows)
        {
            result.Failure = ErrorCode.IMPORT_TOO_MANY_ROWS;
            return result;
        }

        string Cell(List<string> row, string column)
        {
            var index = header.IndexOf(column);
            return index >= 0 && index < row.Count ? row[index].Trim() : string.Empty;
        }

        // System roles (administrator) can never be handed out through a file.
        var roles = await uow.Role.GetAll().AsNoTracking().Where(r => !r.IsSystem).Select(r => r.Name!).ToListAsync(ct);
        var roleKeys = roles.Select(Fold).ToHashSet();
        var systemRoles = await uow.Role.GetAll().AsNoTracking().Where(r => r.IsSystem).Select(r => r.Name!).ToListAsync(ct);
        var systemKeys = systemRoles.Select(Fold).ToHashSet();
        var departments = await uow.Department.GetAll().AsNoTracking().Select(d => d.Code).ToListAsync(ct);
        var departmentKeys = departments.Select(d => d.ToUpperInvariant()).ToHashSet();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (line, row) in data)
        {
            var dto = new ImportRowDto
            {
                Line = line,
                Email = Cell(row, "email"),
                FullName = Cell(row, "ho_ten"),
                Role = Cell(row, "vai_tro"),
                Department = Cell(row, "ma_phong"),
                JobTitle = Cell(row, "chuc_danh"),
            };

            if (dto.Email.Length == 0)
            {
                dto.Errors.Add(new ImportRowError { Field = "email", Code = "email_missing" });
            }
            else if (!InviteRules.IsEmail(dto.Email))
            {
                dto.Errors.Add(new ImportRowError { Field = "email", Code = "email_invalid" });
            }
            else if (!seen.Add(dto.Email))
            {
                dto.Errors.Add(new ImportRowError { Field = "email", Code = "email_duplicate" });
            }

            if (dto.FullName.Length == 0)
            {
                dto.Errors.Add(new ImportRowError { Field = "ho_ten", Code = "name_missing" });
            }
            if (dto.Role.Length > 0)
            {
                var key = Fold(dto.Role);
                var known = roleKeys.Contains(key) || (limits is not null && systemKeys.Contains(key));
                if (!known)
                {
                    dto.Errors.Add(new ImportRowError { Field = "vai_tro", Code = "role_unknown" });
                }
                else if (limits is not null && !limits.RoleKeys.Contains(key))
                {
                    dto.Errors.Add(new ImportRowError { Field = "vai_tro", Code = "role_beyond" });
                }
            }
            if (dto.Department.Length > 0)
            {
                var code = dto.Department.ToUpperInvariant();
                if (!departmentKeys.Contains(code))
                {
                    dto.Errors.Add(new ImportRowError { Field = "ma_phong", Code = "department_unknown" });
                }
                else if (limits?.DepartmentCodes is not null && !limits.DepartmentCodes.Contains(code))
                {
                    dto.Errors.Add(new ImportRowError { Field = "ma_phong", Code = "department_beyond" });
                }
            }

            if (dto.Errors.Any(e => e.Field is "email" or "ho_ten"))
            {
                dto.Status = ImportStatus.Invalid;
            }
            else if (await users.FindByEmailAsync(dto.Email) is not null)
            {
                dto.Status = ImportStatus.Exists;
            }
            else if (dto.Errors.Count > 0)
            {
                dto.Status = ImportStatus.Invalid;
            }
            result.Rows.Add(dto);
        }
        return result;
    }
}
