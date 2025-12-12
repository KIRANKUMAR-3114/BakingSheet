using UnityEngine;
using System.Collections.Generic;

public class DataManager : MonoBehaviour
{
    public static DataManager Instance { get; private set; }

    private ExcelDataLoader excelLoader;

    // Expose time labels for graphs
    public List<string> timeLabels => excelLoader != null ? excelLoader.globalTimeLabels : new List<string>();

    [Header("Configuration")]
    public string excelFileName = "PlantData.xlsx";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadFacilityData();
        }
    }

    public void LoadFacilityData()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, excelFileName);
        excelLoader = new ExcelDataLoader();
        excelLoader.LoadData(path);
    }

    /// <summary>
    /// Gets the specific Parameter data located at the given Sheet and Cell (e.g., "Sheet1", "B2").
    /// </summary>
    public Parameter GetParameter(string sheetName, string cellReference)
    {
        if (excelLoader == null) return null;
        return excelLoader.GetParameterByCell(sheetName, cellReference);
    }

    /// <summary>
    /// Gets ALL parameters associated with the component found at the given cell.
    /// E.g. If "B2" is "Pump A", this returns [RPM, Temp, Pressure] for Pump A.
    /// </summary>
    public List<Parameter> GetComponentParameters(string sheetName, string cellReference)
    {
        if (excelLoader == null) return new List<Parameter>();
        return excelLoader.GetComponentParametersByCell(sheetName, cellReference);
    }
}
