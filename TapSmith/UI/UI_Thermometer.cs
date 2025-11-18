using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class UI_Thermometer : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] Image BG;

    [Header("References")]
    public SmeltingFurnace furnace;
    public RectTransform barFill;         // 빨간색 Fill
    public RectTransform optimalZone;     // 연두색 영역
    public TextMeshProUGUI temperatureText;

    [Header("Bar Settings")]
    public float barHeight = 300f; // 전체 바의 높이(px)

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (furnace != null)
        {
            furnace.onTemperatureChanged.AddListener(UpdateThermometer);
        }
        DrawOptimalZone();
        UpdateThermometer(furnace.GetCurrentTemperature());
    }

    // BG를 터치하면 SmeltingFurnace의 온도를 올림
    public void OnPointerDown(PointerEventData eventData)
    {
        if (furnace != null)
        {
            furnace.OnTouch();
        }
    }

    private void DrawOptimalZone()
    {
        float min = furnace.temperature_min;
        float max = furnace.temperature_max;
        float optimal = furnace.optimalTemperature;
        float tol = furnace.temperatureTolerance;

        float zoneMin = Mathf.Clamp(optimal - tol, min, max);
        float zoneMax = Mathf.Clamp(optimal + tol, min, max);

        float yMin = (zoneMin - min) / (max - min) * barHeight;
        float yMax = (zoneMax - min) / (max - min) * barHeight;

        optimalZone.sizeDelta = new Vector2(optimalZone.sizeDelta.x, yMax - yMin);
        optimalZone.anchoredPosition = new Vector2(optimalZone.anchoredPosition.x, yMin + (yMax - yMin) / 2 - barHeight / 2);
    }

    public void UpdateThermometer(float temperature)
    {
        float min = furnace.temperature_min;
        float max = furnace.temperature_max;

        float fillHeight = Mathf.Clamp01((temperature - min) / (max - min)) * barHeight;
        barFill.sizeDelta = new Vector2(barFill.sizeDelta.x, fillHeight);
        //barFill.anchoredPosition = new Vector2(barFill.anchoredPosition.x, fillHeight / 2 - barHeight / 2);
        //arFill.anchoredPosition = new Vector2(0, fillHeight);

        if (temperatureText != null)
            temperatureText.text = $"{Mathf.RoundToInt(temperature)}°C";
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
