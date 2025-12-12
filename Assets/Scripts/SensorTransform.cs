using UnityEngine;
using System.Collections.Generic;

public class SensorTransform : MonoBehaviour
{
    [Header("Excel Mapping")]
    [Tooltip("The name of the Excel Sheet containing the data.")]
    public string sheetName = "Sheet1";

    [Tooltip("The cell reference for the System/Component (e.g., B2). This anchors the sensor to a specific column.")]
    public string cellReference = "B2";

    [Header("Display Settings")]
    public string sensorName; // Display Name (optional override)
    public Sprite sensorIcon;
    public Color iconColor = Color.white;
    public float iconSize = 50f;

    // Runtime Cache
    private Parameter _cachedParameter;
    private List<Parameter> _cachedComponentGroup;

    private void Start()
    {
        // Optional: Auto-set name if empty
        if (string.IsNullOrEmpty(sensorName))
        {
            var p = GetMainParameter();
            if (p != null) sensorName = $"{p.parameterName} ({p.componentName})";
        }
    }

    /// <summary>
    /// Returns the specific parameter linked to this cell.
    /// </summary>
    public Parameter GetMainParameter()
    {
        if (_cachedParameter == null && DataManager.Instance != null)
        {
            _cachedParameter = DataManager.Instance.GetParameter(sheetName, cellReference);
        }
        return _cachedParameter;
    }

    /// <summary>
    /// Returns all parameters that belong to the same component as the linked cell.
    /// Useful for the Detail Panel.
    /// </summary>
    public List<Parameter> GetComponentParameters()
    {
        if (_cachedComponentGroup == null && DataManager.Instance != null)
        {
            _cachedComponentGroup = DataManager.Instance.GetComponentParameters(sheetName, cellReference);
        }
        return _cachedComponentGroup;
    }

    // Compatibility properties for existing SensorIcon / Manager code
    public string componentPath => $"{sheetName}/{cellReference}";
}
