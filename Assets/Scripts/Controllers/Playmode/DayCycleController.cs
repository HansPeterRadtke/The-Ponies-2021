using Assets.Scripts.Util;
using UnityEngine;

namespace Assets.Scripts.Controllers {

public class DayCycleController:SingletonMonoBehaviour<DayCycleController> {
    public Light dirLight;
    public Material skyboxMaterialBase;

    private float currentTime;

    private Material skyboxMaterial;

    [System.Serializable]
    public class LightSettings {
        ///***Starting times***
        [Header("Time Cycle")]
        
        [Range(0f, 24f)] public float startingSunrise = 6f;
        [Range(0f, 24f)] public float endingSunrise = 10f;
        [Range(0f, 24f)] public float startingDay = 12f;
        [Range(0f, 24f)] public float startingSunset = 18f;
        [Range(0f, 24f)] public float startingNight = 20f;

        [Header("Light Intensity")]
        
        [Range(0f, 1f)] public float sunriseLightIntensity = 0.6f;
        [Range(0f, 1f)] public float endingSunriseLightIntensity = 0.8f;
        [Range(0f, 1f)] public float dayLightIntensity = 1.0f;
        [Range(0f, 1f)] public float sunsetLightIntensity = 0.7f;
        [Range(0f, 1f)] public float nightLightIntensity = 0.4f;

        ///***COLORS***
        [Header("Light Colors")] //Sun
        public Color sunriseLightColor;
        public Color dayLightColor;
        public Color sunsetLightColor;
        public Color moonNightLightColor;

        [Header("Skybox Colors")] // Skybox
        public Color sunriseSkyTintColor;
        public Color daySkyTintColor;
        public Color sunsetSkyTintColor;
        public Color nightSkyTintColor;
    }

    private LightSettings currentSettings;
    public LightSettings springSettings;
    public LightSettings summerSettings;
    public LightSettings autumnSettings;
    public LightSettings winterSettings;

    public GameObject sunriseParticle;
    public GameObject dayParticle;
    public GameObject sunsetParticle;
    public GameObject nightParticle;

    public int Preview { get; private set; }
    public float Daylight { get; private set; } = 1f;
    public string Caption => Preview==0 ? "Clock  L" : Preview==1 ? "Sunset  L" :
        Preview==2 ? "Night  L" : "Noon  L";
    public void NextLight() { Preview=(Preview+1)%4; }

    [HideInInspector] public Timeset currTimeset;
    [HideInInspector] public Seasons currSeason;

    private static readonly int TintProperty = Shader.PropertyToID("_Tint");

    public enum Timeset {
        SUNRISE,
        SUNRISEENDING,
        DAY,
        SUNSET,
        NIGHT
    };

    public enum Seasons {
        SPRING,
        SUMMER,
        AUTUMN,
        WINTER
    };

    private void Start() {
        skyboxMaterial = new Material(skyboxMaterialBase);
        RenderSettings.skybox = skyboxMaterial;
        currentSettings = springSettings;
    }

    private void Update() {
        UpdateSeasons();
        var s=currentSettings;
        currentTime=TimeController.Instance.GetHourOfDay()+TimeController.Instance.GetMinuteOfHour()/60f;
        if(Preview==1) currentTime=Mathf.Lerp(s.startingSunset,s.startingNight,.45f);
        if(Preview==2) currentTime=0;
        if(Preview==3) currentTime=s.startingDay;

        // Half-open intervals also cover exact season boundaries without toggling every frame.
        currTimeset=currentTime<s.startingSunrise || currentTime>=s.startingNight ? Timeset.NIGHT :
            currentTime<s.endingSunrise ? Timeset.SUNRISE :
            currentTime<s.startingDay ? Timeset.SUNRISEENDING :
            currentTime<s.startingSunset ? Timeset.DAY : Timeset.SUNSET;
        SetLightAndParticles();
    }

    private void UpdateSeasons() {
        float currMonth = TimeController.Instance.GetMonth();
        switch (currMonth) {
            case 1:
                SetCurrentSeason(Seasons.SUMMER);
                currentSettings = summerSettings;
                break;
            case 2:
                SetCurrentSeason(Seasons.AUTUMN);
                currentSettings = autumnSettings;
                break;
            case 3:
                SetCurrentSeason(Seasons.WINTER);
                currentSettings = winterSettings;
                break;
            default:
                SetCurrentSeason(Seasons.SPRING);
                currentSettings = springSettings;
                break;
        }
    }

    private void SetCurrentSeason(Seasons currentSeason) {
        currSeason = currentSeason;
    }

    private static float Ease(float a,float b,float value) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));

    private void SetLightAndParticles() {
        var s=currentSettings;
        float h=currentTime;
        float morning=Ease(s.startingSunrise-.9f,s.endingSunrise,h);
        float evening=Ease(s.startingSunset,s.startingNight+.12f,h);
        float sunset=Ease(s.startingSunset-1.6f,s.startingSunset+.5f,h)*(1-Ease(s.startingSunset+.5f,s.startingNight,h));
        float dawn=Ease(s.startingSunrise-1,s.startingSunrise+.6f,h)*(1-Ease(s.startingSunrise+.6f,s.endingSunrise+1,h));
        Daylight=morning*(1-evening);
        var air=Color.Lerp(new Color(.43f,.48f,.73f),new Color(.97f,1f,1.04f),Daylight);
        air=Color.Lerp(air,new Color(.89f,.68f,.78f),sunset*.77f+dawn*.43f);
        float rain=Shader.GetGlobalFloat("_BriarRain");
        air=Color.Lerp(air,new Color(air.r*.78f,air.g*.91f,air.b*1.04f),rain);
        Shader.SetGlobalVector("_OrchardAir",new Vector4(air.r,air.g,air.b,1));
        RenderSettings.ambientLight=Color.Lerp(new Color(.14f,.155f,.29f),new Color(.33f,.336f,.376f),Daylight);
        float arc=Mathf.InverseLerp(s.startingSunrise,s.startingNight,h);
        float altitude=17f+52f*Mathf.Sin(arc*Mathf.PI);
        float yaw=Mathf.Lerp(-43,126,arc);
        // Keep the moon above the horizon through the midnight rollover.
        float nightProgress=(h<s.startingSunrise ? h+24 : h)-s.startingNight;
        float moon=Mathf.Clamp01(nightProgress/(24-s.startingNight+s.startingSunrise));
        if(currTimeset==Timeset.NIGHT) { altitude=17+44*Mathf.Sin(moon*Mathf.PI); yaw=Mathf.Lerp(126,317,moon); }
        dirLight.transform.localRotation=Quaternion.Euler(altitude,yaw,0);
        dirLight.color=Color.Lerp(new Color(.50f,.56f,1f),s.dayLightColor,Daylight);
        dirLight.color=Color.Lerp(dirLight.color,s.sunriseLightColor,dawn);
        dirLight.color=Color.Lerp(dirLight.color,new Color(1f,.49f,.24f),sunset);
        dirLight.intensity=Mathf.Lerp(.49f,s.dayLightIntensity,Daylight)+.18f*(sunset+dawn);
        dirLight.intensity*=1-.4f*rain;
        dirLight.shadows=LightShadows.Hard;
        dirLight.shadowStrength=Mathf.Lerp(.39f,.66f,Daylight)*(1-.69f*rain);
        dirLight.shadowNormalBias=.28f;
        dirLight.shadowBias=.032f;
        var sky=Color.Lerp(s.nightSkyTintColor,s.daySkyTintColor,Daylight);
        sky=Color.Lerp(Color.Lerp(sky,s.sunriseSkyTintColor,dawn),s.sunsetSkyTintColor,sunset);
        skyboxMaterial.SetColor(TintProperty,sky);
        SetTimesetParticleActive(sunriseParticle, currTimeset == Timeset.SUNRISE || currTimeset == Timeset.SUNRISEENDING);
        SetTimesetParticleActive(dayParticle, currTimeset == Timeset.DAY);
        SetTimesetParticleActive(sunsetParticle, currTimeset == Timeset.SUNSET);
        SetTimesetParticleActive(nightParticle, currTimeset == Timeset.NIGHT);
    }

    private void OnDestroy() {
        if(skyboxMaterial) Destroy(skyboxMaterial);
        Shader.SetGlobalVector("_OrchardAir",Vector4.zero);
    }

    private void SetTimesetParticleActive(GameObject currParticles, bool active) {
        if (currParticles == null)
            return;

        ParticleSystem particleSystem = currParticles.gameObject.GetComponent<ParticleSystem>();
        if (particleSystem != null) {
            currParticles.SetActive(active);
            if (active) { // Alternatively, you could combine the active and isPlaying into one if-else-if set.
                if (!particleSystem.isPlaying) {
                    particleSystem.Play(true);
                }
            } else if (particleSystem.isPlaying) {
                particleSystem.Stop(true);
            }
        }
    }

}

}
