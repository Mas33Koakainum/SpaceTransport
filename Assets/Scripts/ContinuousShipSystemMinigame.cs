using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Four continuously simulated ship systems with persistent faults and timed maintenance.</summary>
public sealed class ContinuousShipSystemMinigame : MonoBehaviour
{
    public enum SystemKind { Pressure, Thermal, Power, Oxygen }
    public enum SystemState { Stable, Danger, Critical }

    private sealed class Station
    {
        public readonly SystemKind kind;
        public GameObject overlay;
        public TMP_Text readout, stateLabel, repairLabel;
        public Image lamp, progressFill, targetBand;
        public RectTransform valueMarker;
        public TMP_Text targetLabel;
        public readonly List<Slider> controls = new List<Slider>();
        public readonly List<TMP_Text> controlLabels = new List<TMP_Text>();
        public readonly float[] powerDemand = { 58f, 58f, 58f };
        public SystemState state;
        public float value, stress, faultTime, repairTime, eventClock;
        public bool pumpOn = true, failed;
        public Station(SystemKind value) { kind = value; }
    }

    private static ContinuousShipSystemMinigame instance;
    private static readonly Station[] stations = new Station[4];
    private static readonly Color Blue = new Color(.08f, .52f, 1f), Yellow = new Color(1f, .72f, .08f), Red = new Color(1f, .12f, .1f);
    private static readonly string[] Titles = { "REGULATOR CIŚNIENIA", "OBIEG TERMICZNY", "ROZDZIELNIA ENERGII", "ATMOSFERA / TLEN" };
    private static readonly string[] Units = { "kPa", "°C", "%", "% O2" };
    private static readonly float[] SafeCenter = { 100f, 55f, 0f, 21f };

    public static bool AnyOpen { get; private set; }
    public static void OpenFor(SystemKind kind) { if (instance != null) instance.Open(kind); }
    public static Color GetStateColor(SystemKind kind)
    {
        Station s = stations[(int)kind];
        if (s == null) return Blue;
        return s.state == SystemState.Critical ? Red : s.state == SystemState.Danger ? Yellow : Blue;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance == null) new GameObject("Continuous Ship Systems").AddComponent<ContinuousShipSystemMinigame>();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("Ship Systems EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        for (int i = 0; i < stations.Length; i++)
        {
            stations[i] = new Station((SystemKind)i);
            stations[i].value = SafeCenter[i] + Random.Range(-2f, 2f);
            BuildPanel(stations[i]);
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < stations.Length; i++) Simulate(stations[i], dt);
        if (AnyOpen && Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) CloseAll();
    }

    private void Simulate(Station s, float dt)
    {
        float disturbance = Mathf.Sin(Time.unscaledTime * (.23f + (int)s.kind * .07f)) * .2f;
        switch (s.kind)
        {
            case SystemKind.Pressure:
                s.eventClock += dt;
                if (s.eventClock > 11f) { s.eventClock = 0f; s.stress = Random.Range(-8f, 9f); }
                s.value += (s.controls[0].value - s.controls[1].value - 18f + s.stress) * .045f * dt + disturbance * dt;
                break;
            case SystemKind.Thermal:
                // The reactor adds heat; pump and radiator settings remove it.
                // Zero cooling must always let a cold system warm back up.
                s.value += (1.6f - s.controls[0].value * .025f - s.controls[1].value * .018f) * dt + disturbance * dt;
                break;
            case SystemKind.Power:
                s.eventClock += dt;
                if (s.eventClock > 9f)
                {
                    s.eventClock = 0f;
                    int bus = Random.Range(0, 3);
                    s.powerDemand[bus] = Mathf.Clamp(s.powerDemand[bus] + Random.Range(-16f, 17f), 25f, 90f);
                }
                float mismatch = 0f;
                for (int i = 0; i < 3; i++) mismatch += Mathf.Abs(s.controls[i].value - s.powerDemand[i]);
                float overload = Mathf.Clamp(mismatch * .7f, 0f, 100f);
                s.value = Mathf.MoveTowards(s.value, overload, 12f * dt);
                break;
            case SystemKind.Oxygen:
                s.eventClock += dt;
                if (s.eventClock > 9f) { s.eventClock = 0f; s.stress = Random.Range(-7f, 8f); }
                // Strong valve authority lets players recover even after a cascade has started.
                s.value += (s.controls[0].value - 46f - s.stress) * .08f * dt - .12f * dt + disturbance * dt;
                break;
        }
        float distance = Mathf.Abs(s.value - SafeCenter[(int)s.kind]);
        float dangerLimit = s.kind == SystemKind.Thermal ? 25f : s.kind == SystemKind.Oxygen ? 5f : s.kind == SystemKind.Power ? 12f : 24f;
        float criticalLimit = s.kind == SystemKind.Thermal ? 38f : s.kind == SystemKind.Oxygen ? 7f : s.kind == SystemKind.Power ? 25f : 38f;
        s.state = s.failed || distance >= criticalLimit ? SystemState.Critical : distance >= dangerLimit ? SystemState.Danger : SystemState.Stable;
        if (s.state == SystemState.Critical)
        {
            s.faultTime += dt;
            if (s.faultTime >= 12f) { s.failed = true; s.value += Mathf.Sign(s.value - SafeCenter[(int)s.kind]) * dt * .45f; }
        }
        else s.faultTime = Mathf.Max(0f, s.faultTime - dt * .7f);

        bool maintained = distance <= (s.kind == SystemKind.Thermal ? 7f : s.kind == SystemKind.Oxygen ? 2f : 8f);
        s.repairTime = maintained ? Mathf.Min(6f, s.repairTime + dt) : Mathf.Max(0f, s.repairTime - dt * .8f);
        if (s.repairTime >= 6f) { s.failed = false; s.faultTime = 0f; }
        RefreshPanel(s);
    }

    private void BuildPanel(Station s)
    {
        GameObject canvasObject = new GameObject(Titles[(int)s.kind] + " Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 210;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
        s.overlay = Panel("Dim", canvasObject.transform, Vector2.zero, Vector2.zero, new Color(.005f, .015f, .03f, .9f));
        RectTransform backdrop = s.overlay.GetComponent<RectTransform>(); backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one; backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        GameObject board = Panel("Holographic maintenance console", s.overlay.transform, Vector2.zero, new Vector2(1120, 760), new Color(.035f, .075f, .11f));
        Text(board.transform, "A.E.G.I.S.  /  SHIP SYSTEMS", 14, new Vector2(0, 335), new Vector2(850, 26), new Color(.2f, .74f, .9f));
        Text(board.transform, Titles[(int)s.kind], 32, new Vector2(0, 285), new Vector2(900, 52), Color.white);
        s.lamp = Panel("State beacon", board.transform, new Vector2(-440, 212), new Vector2(24, 24), Blue).GetComponent<Image>();
        s.stateLabel = Text(board.transform, "STABILNY", 18, new Vector2(-285, 212), new Vector2(280, 35), Blue);
        s.readout = Text(board.transform, "", 25, new Vector2(0, 178), new Vector2(800, 42), Color.white);
        s.targetLabel = Text(board.transform, "", 14, new Vector2(0, 146), new Vector2(800, 26), new Color(.2f, 1f, .48f));
        GameObject range = Panel("Green maintenance target range", board.transform, new Vector2(0, 119), new Vector2(720, 12), new Color(.08f,.16f,.19f));
        GameObject band = Panel("Safe target band", range.transform, Vector2.zero, Vector2.zero, new Color(.12f,.85f,.36f));
        s.targetBand = band.GetComponent<Image>();
        RectTransform br = band.GetComponent<RectTransform>(); br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(0, 1); br.pivot = new Vector2(0, .5f); br.offsetMin = br.offsetMax = Vector2.zero;
        GameObject marker = Panel("Current reading marker", range.transform, Vector2.zero, new Vector2(4, 22), Color.white);
        s.valueMarker = marker.GetComponent<RectTransform>();
        Text(board.transform, "PANEL STEROWANIA", 15, new Vector2(-365, 87), new Vector2(280, 28), new Color(.4f, .78f, .9f));
        BuildControls(s, board.transform);
        Text(board.transform, "POSTĘP KALIBRACJI / UTRZYMAJ ZAKRES PRZEZ 6 S", 14, new Vector2(0, -235), new Vector2(740, 30), Color.white);
        GameObject progress = Panel("Repair progress track", board.transform, new Vector2(0, -270), new Vector2(720, 16), new Color(.08f, .16f, .21f));
        GameObject fill = Panel("Repair progress", progress.transform, Vector2.zero, Vector2.zero, Blue); s.progressFill = fill.GetComponent<Image>();
        RectTransform fr = fill.GetComponent<RectTransform>(); fr.anchorMin = new Vector2(0, 0); fr.anchorMax = new Vector2(0, 1); fr.pivot = new Vector2(0, .5f); fr.offsetMin = fr.offsetMax = Vector2.zero;
        s.repairLabel = Text(board.transform, "", 15, new Vector2(0, -304), new Vector2(800, 28), Color.white);
        Button(board.transform, "ZAMKNIJ PANEL  [F3]", new Vector2(0, -350), new Vector2(240, 46), () => CloseAll());
        s.overlay.SetActive(false);
    }

    private void BuildControls(Station s, Transform board)
    {
        if (s.kind == SystemKind.Pressure)
        {
            AddSlider(s, board, "ZAWÓR DOPŁYWU", new Vector2(-220, 30), 0, 100, 38);
            AddSlider(s, board, "ZAWÓR ODPOWIETRZANIA", new Vector2(220, 30), 0, 100, 20);
            Text(board, "Bilans obu zaworów utrzymuje ciśnienie w kabinie.", 14, new Vector2(0, -60), new Vector2(700, 28), new Color(.62f,.76f,.83f));
        }
        else if (s.kind == SystemKind.Thermal)
        {
            Button(board, "POMPA CHŁODZENIA  /  WŁĄCZ-WYŁĄCZ", new Vector2(0, 47), new Vector2(390, 52), () => { s.pumpOn = !s.pumpOn; s.controls[0].value = s.pumpOn ? 40 : 0; });
            AddSlider(s, board, "MOC POMPY CHŁODZĄCEJ", new Vector2(0, -35), 0, 100, 40);
            AddSlider(s, board, "ŻALUZJE RADIATORA", new Vector2(0, -125), 0, 100, 35);
            Text(board, "Za zimno? Zmniejsz chłodzenie i zamknij żaluzje. Za gorąco? Zwiększ oba.", 14, new Vector2(0, -175), new Vector2(850, 28), new Color(.62f,.76f,.83f));
        }
        else if (s.kind == SystemKind.Power)
        {
            AddSlider(s, board, "MAGISTRALA A", new Vector2(-220, 35), 0, 100, 58);
            AddSlider(s, board, "MAGISTRALA B", new Vector2(220, 35), 0, 100, 58);
            AddSlider(s, board, "MAGISTRALA C", new Vector2(0, -75), 0, 100, 58);
            Text(board, "Ustaw każdy suwak na wartość ZAPOTRZEBOWANIA wyświetloną nad nim.", 14, new Vector2(0, -145), new Vector2(800, 30), new Color(.62f,.76f,.83f));
        }
        else AddSlider(s, board, "ZAWÓR REGENERACJI O2", new Vector2(0, 10), 0, 100, 48);
    }

    private void AddSlider(Station s, Transform parent, string label, Vector2 position, float min, float max, float start)
    {
        TMP_Text controlLabel = Text(parent, label, 14, position + new Vector2(0, 32), new Vector2(360, 28), new Color(.72f,.88f,.94f));
        GameObject go = Panel(label, parent, position, new Vector2(350, 24), new Color(.08f,.15f,.2f));
        Slider slider = go.AddComponent<Slider>(); slider.minValue = min; slider.maxValue = max; slider.wholeNumbers = false;
        GameObject fill = Panel("Fill", go.transform, Vector2.zero, Vector2.zero, new Color(.1f,.72f,.95f)); RectTransform fr = fill.GetComponent<RectTransform>(); fr.anchorMin = new Vector2(0, .2f); fr.anchorMax = new Vector2(0, .8f); fr.offsetMin = fr.offsetMax = Vector2.zero;
        GameObject handle = Panel("Handle", go.transform, Vector2.zero, new Vector2(18, 30), Color.white); RectTransform hr = handle.GetComponent<RectTransform>(); hr.anchorMin = new Vector2(0, .5f); hr.anchorMax = new Vector2(1, .5f);
        slider.fillRect = fr; slider.handleRect = hr; slider.targetGraphic = handle.GetComponent<Image>(); slider.value = start;
        s.controls.Add(slider); s.controlLabels.Add(controlLabel);
    }

    private void RefreshPanel(Station s)
    {
        Color c = GetStateColor(s.kind);
        s.lamp.color = c; s.stateLabel.color = c;
        s.stateLabel.text = s.state == SystemState.Critical ? (s.failed ? "AWARIA / KASKADA" : "KRYTYCZNE") : s.state == SystemState.Danger ? "ZAGROŻENIE" : "STABILNY";
        s.readout.text = s.kind == SystemKind.Power ? "PRZECIĄŻENIE SZYN: " + s.value.ToString("0") + " %" : "PARAMETR: " + s.value.ToString("0.0") + " " + Units[(int)s.kind];
        GetGaugeRange(s.kind, out float gaugeMin, out float gaugeMax, out float safeMin, out float safeMax);
        float safeStart = Mathf.InverseLerp(gaugeMin, gaugeMax, safeMin);
        float safeEnd = Mathf.InverseLerp(gaugeMin, gaugeMax, safeMax);
        s.targetBand.rectTransform.anchorMin = new Vector2(safeStart, 0);
        s.targetBand.rectTransform.anchorMax = new Vector2(safeEnd, 1);
        float markerX = Mathf.InverseLerp(gaugeMin, gaugeMax, s.value);
        s.valueMarker.anchorMin = s.valueMarker.anchorMax = new Vector2(markerX, .5f);
        s.targetLabel.text = "ZIEL: " + safeMin.ToString("0.#") + "–" + safeMax.ToString("0.#") + " " + Units[(int)s.kind] + "  •  ZIEL ZAZNACZONY NA ZIELONO";
        if (s.kind == SystemKind.Power)
        {
            for (int i = 0; i < 3; i++)
                s.controlLabels[i].text = "MAGISTRALA " + (char)('A' + i) + "  /  USTAW: " + s.powerDemand[i].ToString("0") + "%  •  JEST: " + s.controls[i].value.ToString("0") + "%";
        }
        else if (s.kind == SystemKind.Pressure)
        {
            s.controlLabels[0].text = "ZAWÓR DOPŁYWU: " + s.controls[0].value.ToString("0") + "%";
            s.controlLabels[1].text = "ZAWÓR ODPOWIETRZANIA: " + s.controls[1].value.ToString("0") + "%";
        }
        else if (s.kind == SystemKind.Thermal)
        {
            s.controlLabels[0].text = "MOC POMPY CHŁODZĄCEJ: " + s.controls[0].value.ToString("0") + "%";
            s.controlLabels[1].text = "ŻALUZJE RADIATORA: " + s.controls[1].value.ToString("0") + "%";
        }
        else if (s.kind == SystemKind.Oxygen)
        {
            s.controlLabels[0].text = "ZAWÓR REGENERACJI O2: " + s.controls[0].value.ToString("0") + "%";
        }
        s.progressFill.rectTransform.anchorMax = new Vector2(s.repairTime / 6f, 1);
        s.repairLabel.text = s.repairTime >= 6f ? "KONSERWACJA ZAKOŃCZONA — SYSTEM UTRZYMANY" : s.repairTime > 0f ? "KALIBRACJA: " + s.repairTime.ToString("0.0") + " / 6.0 s" : "KOREKTA PARAMETRU WYMAGANA";
    }

    private static void GetGaugeRange(SystemKind kind, out float min, out float max, out float safeMin, out float safeMax)
    {
        switch (kind)
        {
            case SystemKind.Pressure: min = 60f; max = 140f; safeMin = 92f; safeMax = 108f; break;
            case SystemKind.Thermal: min = 0f; max = 110f; safeMin = 48f; safeMax = 62f; break;
            case SystemKind.Power: min = 0f; max = 40f; safeMin = 0f; safeMax = 8f; break;
            default: min = 0f; max = 30f; safeMin = 19f; safeMax = 23f; break;
        }
    }

    private void Open(SystemKind kind)
    {
        CloseAll();
        Station s = stations[(int)kind]; s.overlay.SetActive(true); AnyOpen = true;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    private void CloseAll()
    {
        foreach (Station s in stations) if (s != null && s.overlay != null) s.overlay.SetActive(false);
        AnyOpen = false;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    private static GameObject Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f,.5f); r.anchoredPosition = pos; r.sizeDelta = size; go.GetComponent<Image>().color = color; return go;
    }
    private static TMP_Text Text(Transform parent, string value, int size, Vector2 pos, Vector2 dimensions, Color color)
    {
        GameObject go = new GameObject("Console text", typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f,.5f); r.anchoredPosition = pos; r.sizeDelta = dimensions;
        TMP_Text t = go.GetComponent<TMP_Text>(); t.text = value; t.fontSize = size; t.color = color; t.alignment = TextAlignmentOptions.Center; return t;
    }
    private static void Button(Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = Panel("Control " + label, parent, pos, size, new Color(.1f,.28f,.38f)); Button button = go.AddComponent<Button>(); button.targetGraphic = go.GetComponent<Image>(); button.onClick.AddListener(action); Text(go.transform,label,14,Vector2.zero,size,Color.white);
    }
}
