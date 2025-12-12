using System.Collections.Generic;

[System.Serializable]
public class Parameter
{
    // Original fields
    public string unit;
    public double[] values;

    // Added metadata fields (populated by ExcelDataLoader)
    public string systemName;
    public string componentName;
    public string parameterName;
}
