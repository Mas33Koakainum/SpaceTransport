using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Fast calibration task: match randomized wave frequency and amplitude.</summary>
public sealed class FrequencyMatchMinigame : RandomTaskMinigame
{
    private static FrequencyMatchMinigame instance;
    private Slider frequency, amplitude;
    private TMP_Text targetText;
    private float targetFrequency, targetAmplitude;
    public static bool IsOpen => instance != null && instance.IsTaskOpen;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] private static void Bootstrap() { if (instance == null) new GameObject("Frequency Match Minigame").AddComponent<FrequencyMatchMinigame>(); }
    private void Awake() { if (instance != null && instance != this) { Destroy(gameObject); return; } instance = this; DontDestroyOnLoad(gameObject); BuildBoard("DOPASUJ CZĘSTOTLIWOŚĆ", "Ustaw oba suwaki tak, aby fale pokryły się ze wzorcem."); }
    public static void OpenFor(Interactable value) { if (instance != null) instance.OpenTask(value); }
    protected override void BuildControls(Transform board) { targetText = Text(board, "WZORZEC", 19, new Vector2(0, 130), new Vector2(850, 35), FontStyles.Bold); Text(board, "CZĘSTOTLIWOŚĆ", 15, new Vector2(-380, 65), new Vector2(220, 32), FontStyles.Bold); frequency = MakeSlider(board, new Vector2(0, 65), 0, 100); Text(board, "AMPLITUDA", 15, new Vector2(-380, -35), new Vector2(220, 32), FontStyles.Bold); amplitude = MakeSlider(board, new Vector2(0, -35), 0, 100); }
    protected override void NewRound() { targetFrequency = Random.Range(15, 86); targetAmplitude = Random.Range(15, 86); frequency.value = Random.Range(0, 101); amplitude.value = Random.Range(0, 101); targetText.text = "WZORZEC  •  CZĘSTOTLIWOŚĆ " + Mathf.RoundToInt(targetFrequency) + "  /  AMPLITUDA " + Mathf.RoundToInt(targetAmplitude); status.color = Color.white; status.text = "DOPASUJ OBA PARAMETRY"; }
    protected override void Update() { base.Update(); if (!isOpen) return; bool match = Mathf.Abs(frequency.value - targetFrequency) <= 5 && Mathf.Abs(amplitude.value - targetAmplitude) <= 5; if (match) Win("SYGNAŁ ZSYNCHRONIZOWANY!"); }
    internal static Slider MakeSlider(Transform parent, Vector2 position, float min, float max)
    {
        GameObject go = Panel("Slider", parent, position, new Vector2(600, 28), new Color(.08f, .13f, .18f)); Slider slider = go.AddComponent<Slider>(); slider.minValue = min; slider.maxValue = max; slider.wholeNumbers = true;
        GameObject fill = Panel("Fill", go.transform, Vector2.zero, Vector2.zero, new Color(.2f,.72f,.9f)); RectTransform fr = fill.GetComponent<RectTransform>(); fr.anchorMin = new Vector2(0,.25f); fr.anchorMax = new Vector2(0,.75f); fr.offsetMin = fr.offsetMax = Vector2.zero;
        GameObject handle = Panel("Handle", go.transform, Vector2.zero, new Vector2(20,36), Color.white); RectTransform hr=handle.GetComponent<RectTransform>(); hr.anchorMin=new Vector2(0,.5f); hr.anchorMax=new Vector2(1,.5f); slider.fillRect=fr; slider.handleRect=hr; slider.targetGraphic=handle.GetComponent<Image>(); return slider;
    }
}

/// <summary>Fast mechanical repair: rotate three gears into randomized target positions.</summary>
public sealed class GearMechanismMinigame : RandomTaskMinigame
{
    private static GearMechanismMinigame instance;
    private readonly int[] current = new int[3], targetPositions = new int[3];
    private readonly TMP_Text[] gearLabels = new TMP_Text[3];
    public static bool IsOpen => instance != null && instance.IsTaskOpen;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] private static void Bootstrap() { if(instance==null)new GameObject("Gear Mechanism Minigame").AddComponent<GearMechanismMinigame>(); }
    private void Awake() { if(instance!=null&&instance!=this){Destroy(gameObject);return;} instance=this;DontDestroyOnLoad(gameObject);BuildBoard("ZABLOKOWANY MECHANIZM","Obracaj koła, aż znaczniki ustawią się w pozycji docelowej."); }
    public static void OpenFor(Interactable value){if(instance!=null)instance.OpenTask(value);}
    protected override void BuildControls(Transform board) { for(int i=0;i<3;i++){int index=i; float x=(i-1)*250; gearLabels[i]=Text(board,"KOŁO",20,new Vector2(x,55),new Vector2(220,55),FontStyles.Bold); Button(board,"⟲ OBRÓĆ",new Vector2(x,0),new Vector2(165,52),()=>Rotate(index));} }
    protected override void NewRound(){for(int i=0;i<3;i++){targetPositions[i]=Random.Range(0,4);current[i]=Random.Range(0,4);if(current[i]==targetPositions[i])current[i]=(current[i]+1)%4;Refresh(i);}status.color=Color.white;status.text="USTAW WSZYSTKIE TRZY KOŁA";}
    private void Rotate(int i){if(!isOpen)return;current[i]=(current[i]+1)%4;Refresh(i);if(current[0]==targetPositions[0]&&current[1]==targetPositions[1]&&current[2]==targetPositions[2])Win("MECHANIZM URUCHOMIONY!");}
    private void Refresh(int i){string[] marks={"▲","▶","▼","◀"};gearLabels[i].text="KOŁO "+(i+1)+"\n"+marks[current[i]]+"   CEL: "+marks[targetPositions[i]];}
}

/// <summary>Fast leak repair: patch three randomized pipe segments before time runs out.</summary>
public sealed class LeakSealingMinigame : RandomTaskMinigame
{
    private static LeakSealingMinigame instance;
    private readonly bool[] leaking=new bool[6], patched=new bool[6];
    private TMP_Text mapText;
    private float timeLeft;
    public static bool IsOpen=>instance!=null&&instance.IsTaskOpen;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] private static void Bootstrap(){if(instance==null)new GameObject("Leak Sealing Minigame").AddComponent<LeakSealingMinigame>();}
    private void Awake(){if(instance!=null&&instance!=this){Destroy(gameObject);return;}instance=this;DontDestroyOnLoad(gameObject);BuildBoard("USZCZELNIANIE PRZECIEKU","Znajdź i załataj trzy uszkodzone fragmenty rury, zanim skończy się czas.");}
    public static void OpenFor(Interactable value){if(instance!=null)instance.OpenTask(value);}
    protected override void BuildControls(Transform board){mapText=Text(board,"RURA",18,new Vector2(0,125),new Vector2(850,55),FontStyles.Bold);for(int i=0;i<6;i++){int index=i;Button(board,"SEGMENT "+(i+1),new Vector2((i%3-1)*240,55-(i/3)*90),new Vector2(190,60),()=>Patch(index));}}
    protected override void NewRound(){for(int i=0;i<6;i++){leaking[i]=false;patched[i]=false;}int count=0;while(count<3){int i=Random.Range(0,6);if(!leaking[i]){leaking[i]=true;count++;}}timeLeft=14;UpdateMap();status.color=Color.white;status.text="PRZECIEK! ŁATY: 0 / 3  •  CZAS: 14";}
    protected override void Update(){base.Update();if(!isOpen)return;timeLeft-=Time.unscaledDeltaTime;if(timeLeft<=0){NewRound();status.color=new Color(1,.45f,.35f);status.text="GAZ UCIEKŁ — NOWE USZKODZENIA!";}else if(status.text.StartsWith("PRZECIEK"))status.text="PRZECIEK! ŁATY: "+PatchedCount()+" / 3  •  CZAS: "+Mathf.CeilToInt(timeLeft);}
    private void Patch(int i){if(!isOpen||patched[i])return;if(!leaking[i]){status.color=new Color(1,.45f,.35f);status.text="TEN SEGMENT JEST SPRAWNY!";timeLeft=Mathf.Max(0,timeLeft-1.5f);return;}patched[i]=true;UpdateMap();if(PatchedCount()==3)Win("PRZECIEK ZATRZYMANY!");}
    private int PatchedCount(){int n=0;for(int i=0;i<6;i++)if(patched[i])n++;return n;}
    private void UpdateMap(){string s="RURA:  ";for(int i=0;i<6;i++)s+=patched[i]?"[ZAŁATANE]  ":leaking[i]?"[WYCIEK!]  ":"[OK]  ";mapText.text=s;}
}

