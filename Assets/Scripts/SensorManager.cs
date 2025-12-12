using UnityEngine;
using System.Collections.Generic;

public class SensorManager : MonoBehaviour
{
    [Header("UI References")]
    public Canvas uiCanvas;
    public GameObject sensorIconPrefab;
    public GameObject parameterPanelPrefab;

    [Header("Settings")]
    public LayerMask sensorLayer;

    private Dictionary<Transform, GameObject> sensorIcons = new Dictionary<Transform, GameObject>();
    private GameObject activeParameterPanel;

    void Start()
    {
        FindAndInitializeSensors();
    }

    void Update()
    {
        UpdateSensorIcons();
    }

    void FindAndInitializeSensors()
    {
        SensorTransform[] allSensors = FindObjectsOfType<SensorTransform>();

        foreach (var sensor in allSensors)
        {
            CreateSensorIcon(sensor);
        }
    }

    void CreateSensorIcon(SensorTransform sensor)
    {
        if (sensorIconPrefab == null || uiCanvas == null) return;

        GameObject iconObj = Instantiate(sensorIconPrefab, uiCanvas.transform);
        iconObj.name = "SensorIcon_" + (string.IsNullOrEmpty(sensor.sensorName) ? "Unamed" : sensor.sensorName);

        SensorIcon iconScript = iconObj.GetComponent<SensorIcon>();

        if (iconScript != null)
        {
            iconScript.Initialize(sensor, this);
            sensorIcons[sensor.transform] = iconObj;
        }
    }

    void UpdateSensorIcons()
    {
        foreach (var pair in sensorIcons)
        {
            Transform sensorTransform = pair.Key;
            GameObject iconObj = pair.Value;

            if (Camera.main != null && iconObj != null && sensorTransform != null)
            {
                Vector3 screenPos = Camera.main.WorldToScreenPoint(sensorTransform.position);

                // Only show if in front of camera
                if (screenPos.z > 0)
                {
                    iconObj.transform.position = screenPos;
                    bool isVisible = IsTransformVisible(sensorTransform);
                    iconObj.SetActive(isVisible);
                }
                else
                {
                    iconObj.SetActive(false);
                }
            }
        }
    }

    bool IsTransformVisible(Transform transform)
    {
        Vector3 directionToTransform = transform.position - Camera.main.transform.position;
        float distance = directionToTransform.magnitude;

        RaycastHit hit;
        if (Physics.Raycast(Camera.main.transform.position, directionToTransform.normalized, out hit, distance, sensorLayer))
        {
            return hit.transform == transform;
        }
        // If nothing hit (open air), it's visible. Or if we hit the object itself.
        // If we hit something else, it's occluded.
        return true;
    }

    public void OnSensorIconClicked(SensorTransform sensor)
    {
        CloseParameterPanel();
        ShowParameterPanel(sensor);
    }

    void ShowParameterPanel(SensorTransform sensor)
    {
        if (parameterPanelPrefab == null) return;

        GameObject panelObj = Instantiate(parameterPanelPrefab, uiCanvas.transform);
        activeParameterPanel = panelObj;

        ParameterPanel panelScript = panelObj.GetComponent<ParameterPanel>();
        if (panelScript != null)
        {
            // Updated Initialize signature
            panelScript.Initialize(sensor, this);

            // Basic positioning logic
            Vector3 screenPos = Camera.main.WorldToScreenPoint(sensor.transform.position);
            // Clamp to screen bounds logic could be added here
            panelObj.transform.position = screenPos + new Vector3(200, 100f, 0);
        }
    }

    public void CloseParameterPanel()
    {
        if (activeParameterPanel != null)
        {
            Destroy(activeParameterPanel.gameObject);
            activeParameterPanel = null;
        }
    }
}
