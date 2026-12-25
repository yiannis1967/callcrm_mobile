using CallerIDEntities;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace CallCRM_Data
{
    public class ExcelImportService
    {
        public List<string> GetExcelColumns(Stream excelStream)
        {
            using var workbook = new XLWorkbook(excelStream);

            var worksheet = workbook.Worksheet(1);
            var firstRow = worksheet.FirstRowUsed();

            if (firstRow == null)
                throw new InvalidOperationException(
                    "The Excel file is empty.");

            return firstRow.CellsUsed()
                .Select(cell => cell.GetString().Trim())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList();
        }

        public List<PropertyColumnMappingData> GetImportProperties(
            Type importType)
        {
            return importType
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite)
                .Select(p => new PropertyColumnMappingData(p))
                .Where(p => !p.Ignore)
                .ToList();
        }

        public ExcelImportResult<T> Import<T>(
            Stream excelStream,
            List<PropertyColumnMappingData> mappings)
            where T : class, new()
        {
            var result = new ExcelImportResult<T>();

            using var workbook = new XLWorkbook(excelStream);

            var worksheet = workbook.Worksheet(1);
            var rows = worksheet.RowsUsed().ToList();

            if (rows.Count < 2)
            {
                result.Errors.Add(
                    "The Excel file contains no data rows.");

                return result;
            }

            var headerRow = rows.First();

            var excelColumns = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var cell in headerRow.CellsUsed())
            {
                string columnName = cell.GetString().Trim();

                if (string.IsNullOrWhiteSpace(columnName))
                    continue;

                if (excelColumns.ContainsKey(columnName))
                {
                    result.Errors.Add(
                        $"Duplicate Excel column: {columnName}");

                    return result;
                }

                excelColumns[columnName] =
                    cell.Address.ColumnNumber;
            }

            var activeMappings = mappings
                .Where(m => !string.IsNullOrWhiteSpace(m.ColumnName))
                .ToList();

            foreach (var mapping in activeMappings)
            {
                if (!excelColumns.ContainsKey(mapping.ColumnName.Trim()))
                {
                    result.Errors.Add(
                        $"Excel column '{mapping.ColumnName}' was not found.");
                }
            }

            if (result.Errors.Count > 0)
                return result;

            foreach (var row in rows.Skip(1))
            {
                int rowNumber = row.RowNumber();

                T importObject = new T();

                bool hasData = false;
                bool rowHasErrors = false;

                foreach (var mapping in activeMappings)
                {
                    try
                    {
                        int columnIndex =
                            excelColumns[mapping.ColumnName.Trim()];

                        var cell = row.Cell(columnIndex);

                        if (cell.IsEmpty())
                            continue;

                        object value = GetCellValue(cell);

                        if (value == null ||
                            string.IsNullOrWhiteSpace(value.ToString()))
                            continue;

                        hasData = true;

                        mapping.SetPropertyValue(
                            importObject,
                            value);
                    }
                    catch (Exception ex)
                    {
                        rowHasErrors = true;

                        result.Errors.Add(
                            $"Row {rowNumber}, " +
                            $"Property '{mapping.PropertyName}': " +
                            ex.Message);
                    }
                }

                if (!hasData || rowHasErrors)
                    continue;

                if (importObject is CallerTask task)
                {
                    task.DueDate = task.TaskDate.Date;
                }

                result.Objects.Add(importObject);
            }

            return result;
        }

        private static object GetCellValue(IXLCell cell)
        {
            return cell.DataType switch
            {
                XLDataType.Text => cell.GetString(),

                XLDataType.Number => cell.GetDouble(),

                XLDataType.DateTime => cell.GetDateTime(),

                XLDataType.Boolean => cell.GetBoolean(),

                XLDataType.TimeSpan => cell.GetTimeSpan(),

                _ => cell.GetString()
            };
        }
    }

    public class ExcelImportResult<T>
    {
        public List<T> Objects { get; set; } = new();

        public List<string> Errors { get; set; } = new();

        public bool Success => Errors.Count == 0;

        public int ImportedCount => Objects.Count;

        public int ErrorCount => Errors.Count;
    }
}