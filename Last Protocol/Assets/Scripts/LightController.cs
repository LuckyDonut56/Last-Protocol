using UnityEngine;

public class LightController : MonoBehaviour
{
    [Header("Light Settings")]
    public Color alarmColor = Color.red;
    public float minIntensity = 0.5f;    
    public float maxIntensity = 5f;  
    public float speed = 5f;           

    private Light pointLight;
    private bool isAlarmActive = true;

    private void Start()
    {
        pointLight = GetComponent<Light>();
        pointLight.type = LightType.Point;

        pointLight.intensity = 0f;
    }

    private void Update()
    {
        if (!isAlarmActive) return;

        float t = Mathf.PingPong(Time.time * speed, 1f);
        pointLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
        pointLight.color = alarmColor;
    }

    public void StartAlarm()
    {
        isAlarmActive = true;
    }

    public void StopAlarm()
    {
        isAlarmActive = false;
        pointLight.color = new Color(.84f,.96f,1f);
        pointLight.intensity = 10f; 
    }
}
