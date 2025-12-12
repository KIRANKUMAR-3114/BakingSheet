using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Collections;

public class ParameterPanel : MonoBehaviour
{
    [Header("Components")]
    public TextMeshProUGUI titleText;
    public Transform parameterContainer;
    public GameObject parameterItemPrefab;
    public Button closeButton;
    public GameObject trendGraphPanelPrefab;

    // We now store the list of parameters directly
    private List<Parameter> parameters;
    private Dictionary<Parameter, ParameterItem> displayedItems = new Dictionary<Parameter, ParameterItem>();

    private Coroutine dataUpdateCoroutine;
    private SensorManager sensorManager;

    // New Initialize that takes a SensorTransform directly
    public void Initialize(SensorTransform sensor, SensorManager manager)
    {
        sensorManager = manager;

        // 1. Fetch Data
        parameters = sensor.GetComponentParameters();

        if (parameters == null || parameters.Count == 0)
        {
            Debug.LogWarning("No parameters found for sensor: " + sensor.name);
            if (titleText != null) titleText.text = "No Data";
            return;
        }

        // 2. Set Title (Use Component Name from first parameter)
        if (titleText != null)
        {
            titleText.text = parameters[0].componentName + " Parameters";
        }

        // 3. Create UI Items
        CreateAllParameterItems();

        if (closeButton != null) closeButton.onClick.AddListener(OnCloseClicked);

        if (dataUpdateCoroutine != null) StopCoroutine(dataUpdateCoroutine);
        dataUpdateCoroutine = StartCoroutine(UpdateDataRoutine());
    }

    void OnCloseClicked()
    {
        if (dataUpdateCoroutine != null) StopCoroutine(dataUpdateCoroutine);
        sensorManager.CloseParameterPanel();
    }

    void CreateAllParameterItems()
    {
        // Clear old items
        foreach(Transform child in parameterContainer) Destroy(child.gameObject);
        displayedItems.Clear();

        foreach (var param in parameters)
        {
            CreateParameterItem(param);
        }
    }

    void CreateParameterItem(Parameter param)
    {
        GameObject itemObj = Instantiate(parameterItemPrefab, parameterContainer);
        ParameterItem itemScript = itemObj.GetComponent<ParameterItem>();

        string initialValue = (param.values != null && param.values.Length > 0 && !double.IsNaN(param.values[0]))
            ? param.values[0].ToString("F2")
            : "N/A";

        // We use the parameter object itself as the key logic, passing its Name as the ID for now
        // Note: The original ParameterItem.Initialize took (name, value, unit, panel, key).
        // We can pass 'param.parameterName' as the key.
        itemScript.Initialize(param.parameterName, initialValue, param.unit, this, param.parameterName);

        displayedItems.Add(param, itemScript);
    }

    private IEnumerator UpdateDataRoutine()
    {
        if (DataManager.Instance == null) yield break;

        List<string> timeLabels = DataManager.Instance.timeLabels;
        int maxIndex = timeLabels.Count;
        int timeIndex = 0;

        while (true)
        {
            foreach (var pair in displayedItems)
            {
                Parameter param = pair.Key;
                ParameterItem item = pair.Value;

                if (param.values != null && timeIndex < param.values.Length)
                {
                    double value = param.values[timeIndex];
                    if (double.IsNaN(value))
                        item.UpdateValue("N/A");
                    else
                        item.UpdateValue(value.ToString("F2"));
                }
            }
            yield return new WaitForSeconds(2f);
            timeIndex = (timeIndex + 1) % maxIndex;
        }
    }

    public void RequestGraphDisplay(string parameterName)
    {
        // Find the parameter object
        Parameter selectedParam = parameters.Find(p => p.parameterName == parameterName);

        if (selectedParam == null)
        {
            Debug.LogError("Parameter not found: " + parameterName);
            return;
        }

        GameObject graphPanelObj = Instantiate(trendGraphPanelPrefab, transform.parent);
        TrendGraphPanel graphPanelScript = graphPanelObj.GetComponent<TrendGraphPanel>();

        if (graphPanelScript != null)
        {
            List<GraphDataPoint> dataPoints = new List<GraphDataPoint>();
            List<string> timeLabels = DataManager.Instance.timeLabels;

            int count = Mathf.Min(timeLabels.Count, selectedParam.values.Length);

            for (int i = 0; i < count; i++)
            {
                if (!double.IsNaN(selectedParam.values[i]))
                {
                    dataPoints.Add(new GraphDataPoint
                    {
                        time = timeLabels[i],
                        value = selectedParam.values[i]
                    });
                }
            }

            // Pass full name for title
            string fullName = $"{selectedParam.systemName}/{selectedParam.componentName}/{selectedParam.parameterName}";
            graphPanelScript.DisplayGraph(fullName, dataPoints);

            Button graphCloseButton = graphPanelScript.GetComponentInChildren<Button>();
            if(graphCloseButton != null)
            {
                graphCloseButton.onClick.AddListener(graphPanelScript.ClosePanel);
            }
        }
    }
}
