using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using ExcelDataReader;
using UnityEngine;

public class ExcelDataLoader
{
    // Storage: SheetName -> ColumnIndex -> Parameter Data
    private Dictionary<string, Dictionary<int, Parameter>> excelDataStore = new Dictionary<string, Dictionary<int, Parameter>>();

    // Lookup: SheetName -> ComponentName -> List of Parameters belonging to that component
    private Dictionary<string, Dictionary<string, List<Parameter>>> componentLookup = new Dictionary<string, Dictionary<string, List<Parameter>>>();

    public List<string> globalTimeLabels = new List<string>();

    // Configuration: Which row contains the System Name?
    // If user says "B2", that's Row 2. In 0-based index, that's 1.
    private const int SYSTEM_ROW_INDEX = 1;
    private const int COMPONENT_ROW_INDEX = 2;
    private const int PARAM_ROW_INDEX = 3;
    private const int UNIT_ROW_INDEX = 4;
    private const int DATA_START_ROW_INDEX = 5;

    public void LoadData(string filePath)
    {
        // Essential for Unity IL2CPP / .NET Core
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        if (!File.Exists(filePath))
        {
            Debug.LogError($"Excel file not found at: {filePath}");
            return;
        }

        using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read))
        using (var reader = ExcelReaderFactory.CreateReader(stream))
        {
            var dataSet = reader.AsDataSet();

            excelDataStore.Clear();
            componentLookup.Clear();
            globalTimeLabels.Clear();

            foreach (DataTable table in dataSet.Tables)
            {
                string sheetName = table.TableName;
                int rowCount = table.Rows.Count;
                int colCount = table.Columns.Count;

                // Ensure we have enough rows for headers + at least 1 data point
                if (rowCount <= DATA_START_ROW_INDEX) continue;

                var sheetParams = new Dictionary<int, Parameter>();
                excelDataStore[sheetName] = sheetParams;

                if (!componentLookup.ContainsKey(sheetName))
                    componentLookup[sheetName] = new Dictionary<string, List<Parameter>>();

                // Parse Time from Column A (Index 0)
                // We assume time labels start at the Data Row Index
                if (globalTimeLabels.Count == 0)
                {
                    for (int r = DATA_START_ROW_INDEX; r < rowCount; r++)
                    {
                        var obj = table.Rows[r][0];
                        globalTimeLabels.Add(obj != null ? obj.ToString() : "");
                    }
                }

                // Parse Data Columns (Index 1 to End)
                for (int c = 1; c < colCount; c++)
                {
                    // Read Metadata using configured offsets
                    string sysName = table.Rows[SYSTEM_ROW_INDEX][c]?.ToString().Trim();
                    string compName = table.Rows[COMPONENT_ROW_INDEX][c]?.ToString().Trim();
                    string paramName = table.Rows[PARAM_ROW_INDEX][c]?.ToString().Trim();
                    string unit = table.Rows[UNIT_ROW_INDEX][c]?.ToString().Trim();

                    // Basic validation: System and Component are required
                    if (string.IsNullOrEmpty(sysName) || string.IsNullOrEmpty(compName))
                        continue;

                    // Read Values
                    List<double> values = new List<double>();
                    for (int r = DATA_START_ROW_INDEX; r < rowCount; r++)
                    {
                        string valStr = table.Rows[r][c]?.ToString();
                        if (double.TryParse(valStr, out double v))
                            values.Add(v);
                        else
                            values.Add(double.NaN);
                    }

                    // Create Parameter
                    Parameter p = new Parameter();
                    p.unit = unit;
                    p.values = values.ToArray();

                    // Attach metadata
                    p.systemName = sysName;
                    p.componentName = compName;
                    p.parameterName = paramName;

                    // Store by Index
                    sheetParams[c] = p;

                    // Store by Component
                    if (!componentLookup[sheetName].ContainsKey(compName))
                        componentLookup[sheetName][compName] = new List<Parameter>();

                    componentLookup[sheetName][compName].Add(p);
                }
            }
        }
        Debug.Log($"[ExcelDataLoader] Loaded {excelDataStore.Count} sheets. Time points: {globalTimeLabels.Count}");
    }

    public Parameter GetParameterByCell(string sheetName, string cellRef)
    {
        if (!excelDataStore.ContainsKey(sheetName)) return null;

        int colIndex = GetColumnIndexFromCell(cellRef);
        if (excelDataStore[sheetName].TryGetValue(colIndex, out Parameter p))
        {
            return p;
        }
        return null;
    }

    public List<Parameter> GetComponentParametersByCell(string sheetName, string cellRef)
    {
        Parameter seedParam = GetParameterByCell(sheetName, cellRef);
        if (seedParam == null || string.IsNullOrEmpty(seedParam.componentName)) return null;

        if (componentLookup.ContainsKey(sheetName) &&
            componentLookup[sheetName].TryGetValue(seedParam.componentName, out List<Parameter> list))
        {
            return list;
        }
        return new List<Parameter> { seedParam };
    }

    private int GetColumnIndexFromCell(string cellRef)
    {
        string columnPart = new string(cellRef.Where(c => char.IsLetter(c)).ToArray());
        int index = 0;
        int pow = 1;
        for (int i = columnPart.Length - 1; i >= 0; i--)
        {
            index += (char.ToUpper(columnPart[i]) - 'A' + 1) * pow;
            pow *= 26;
        }
        return index - 1;
    }
}
