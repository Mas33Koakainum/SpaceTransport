using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Shared runtime UI and interaction flow for the additional repair tasks.</summary>
public abstract class RandomTaskMinigame : MonoBehaviour
{
    protected GameObject overlay;
    protected TMP_Text status;
    protected Interactable target;
    protected bool isOpen;
    private bool completionQueued;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;

    public bool IsTaskOpen => isOpen;

    protected void BuildBoard(string title, string instruction)
    {
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        GameObject canvasObject = new GameObject(title + " Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 201;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
        overlay = Panel("Dim Background", canvasObject.transform, new Vector2(0, 0), new Vector2(1920, 1080), new Color(.01f, .02f, .04f, .88f));
        RectTransform backdrop = overlay.GetComponent<RectTransform>(); backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one; backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        GameObject board = Panel("Repair Panel", overlay.transform, new Vector2(0, 0), new Vector2(1000, 680), new Color(.075f, .105f, .14f));
        RectTransform br = board.GetComponent<RectTransform>(); br.anchorMin = br.anchorMax = new Vector2(.5f, .5f);
        Text(board.transform, title, 30, new Vector2(0, 250), new Vector2(850, 55), FontStyles.Bold);
        Text(board.transform, instruction, 17, new Vector2(0, 205), new Vector2(900, 45), FontStyles.Normal);
        status = Text(board.transform, "GOTOWY", 18, new Vector2(0, -275), new Vector2(850, 38), FontStyles.Bold);
        Button(board.transform, "ZAMKNIJ [F3]", new Vector2(0, -320), new Vector2(200, 42), () => SetOpen(false));
        overlay.SetActive(false);
        BuildControls(board.transform);
    }

    protected abstract void BuildControls(Transform board);
    protected abstract void NewRound();
    protected void OpenTask(Interactable value) { completionQueued = false; target = value; NewRound(); SetOpen(true); }
    protected void Win(string message)
    {
        if (completionQueued) return;
        completionQueued = true;
        status.text = message; status.color = new Color(.35f, 1f, .58f);
        StartCoroutine(Finish());
    }
    private IEnumerator Finish() { yield return new WaitForSecondsRealtime(1.2f); Interactable completed = target; target = null; SetOpen(false); if (completed != null) completed.CompleteInteraction(); }
    protected void SetOpen(bool value)
    {
        if (value && !isOpen) { previousCursorLock = Cursor.lockState; previousCursorVisible = Cursor.visible; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        isOpen = value; if (overlay != null) overlay.SetActive(value);
        if (!value) { Cursor.lockState = previousCursorLock; Cursor.visible = previousCursorVisible; }
        if (value && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
    protected virtual void Update() { if (isOpen && Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) SetOpen(false); }
    protected static GameObject Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = position; r.sizeDelta = size;
        go.GetComponent<Image>().color = color; return go;
    }
    protected static TMP_Text Text(Transform parent, string value, int size, Vector2 position, Vector2 dimensions, FontStyles style)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        RectTransform r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.anchoredPosition = position; r.sizeDelta = dimensions;
        TMP_Text t = go.GetComponent<TMP_Text>(); t.text = value; t.fontSize = size; t.fontStyle = style; t.color = new Color(.9f, .94f, .98f); t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.Normal; return t;
    }
    protected static Button Button(Transform parent, string label, Vector2 position, Vector2 dimensions, UnityEngine.Events.UnityAction action)
    {
        GameObject go = Panel("Button " + label, parent, position, dimensions, new Color(.15f, .27f, .36f)); Button button = go.AddComponent<Button>(); button.targetGraphic = go.GetComponent<Image>();
        Text(go.transform, label, 16, Vector2.zero, dimensions, FontStyles.Bold); button.onClick.AddListener(action); return button;
    }
}

/// <summary>Simon Says style randomized memory sequence repair.</summary>
public sealed class SimonMinigame : RandomTaskMinigame
{
    private static SimonMinigame instance;
    private static readonly Color[] Colors = { new Color(.9f,.16f,.18f), new Color(.15f,.7f,.28f), new Color(.2f,.45f,.95f), new Color(.95f,.68f,.12f) };
    private readonly List<int> sequence = new List<int>();
    private int inputIndex;
    private bool accepting;
    public static bool IsOpen => instance != null && instance.IsTaskOpen;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] private static void Bootstrap() { if (instance == null) new GameObject("Simon Minigame").AddComponent<SimonMinigame>(); }
    private void Awake() { if (instance != null && instance != this) { Destroy(gameObject); return; } instance = this; DontDestroyOnLoad(gameObject); BuildBoard("SEKWENCJA ZASILANIA", "Zapamiętaj kolejność świateł i powtórz ją przyciskami."); }
    public static void OpenFor(Interactable value) { if (instance != null) instance.OpenTask(value); }
    protected override void BuildControls(Transform board) { for (int i=0;i<4;i++) { int index=i; Button b=Button(board, new[]{"CZERWONY","ZIELONY","NIEBIESKI","ŻÓŁTY"}[i], new Vector2((i%2==0?-1:1)*180, i<2?55:-85), new Vector2(220,100), ()=>Press(index)); b.GetComponent<Image>().color=Colors[i]; } }
    protected override void NewRound() { StopAllCoroutines(); sequence.Clear(); int length=Random.Range(4,7); for(int i=0;i<length;i++) sequence.Add(Random.Range(0,4)); inputIndex=0; accepting=false; status.color=Color.white; status.text="ZAPAMIĘTAJ SEKWENCJĘ..."; StartCoroutine(ShowSequence()); }
    private IEnumerator ShowSequence() { yield return new WaitForSecondsRealtime(.55f); foreach(int value in sequence) { status.text="PATRZ: "+new[]{"CZERWONY","ZIELONY","NIEBIESKI","ŻÓŁTY"}[value]; status.color=Colors[value]; yield return new WaitForSecondsRealtime(.48f); status.color=Color.white; status.text="..."; yield return new WaitForSecondsRealtime(.24f); } status.text="POWTÓRZ SEKWENCJĘ ("+sequence.Count+")"; accepting=true; }
    private void Press(int value) { if(!isOpen || !accepting) return; if(value!=sequence[inputIndex]) { accepting=false; status.color=new Color(1,.4f,.35f); status.text="BŁĄD! NOWA SEKWENCJA..."; StartCoroutine(Retry()); return; } inputIndex++; if(inputIndex==sequence.Count) { accepting=false; Win("SEKWENCJA ZATWIERDZONA!"); } }
    private IEnumerator Retry() { yield return new WaitForSecondsRealtime(.8f); NewRound(); }
}

/// <summary>Randomized four digit keypad lock repair.</summary>
public sealed class CodeLockMinigame : RandomTaskMinigame
{
    private static CodeLockMinigame instance;
    private readonly List<int> entered = new List<int>();
    private readonly int[] code = new int[4];
    private TMP_Text display;
    public static bool IsOpen => instance != null && instance.IsTaskOpen;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] private static void Bootstrap() { if(instance==null) new GameObject("Code Lock Minigame").AddComponent<CodeLockMinigame>(); }
    private void Awake() { if(instance!=null && instance!=this) { Destroy(gameObject); return; } instance=this; DontDestroyOnLoad(gameObject); BuildBoard("AWARYJNY ZAMEK", "Odszukaj losowy czterocyfrowy kod i odblokuj panel."); }
    public static void OpenFor(Interactable value) { if(instance!=null) instance.OpenTask(value); }
    protected override void BuildControls(Transform board) { display=Text(board,"_ _ _ _",26,new Vector2(0,120),new Vector2(450,55),FontStyles.Bold); for(int n=1;n<=9;n++) { int digit=n; int col=(n-1)%3,row=(n-1)/3; Button(board,n.ToString(),new Vector2((col-1)*100,35-row*82),new Vector2(78,62),()=>Digit(digit)); } Button(board,"0",new Vector2(0,-211),new Vector2(78,62),()=>Digit(0)); Button(board,"KASUJ",new Vector2(-125,-211),new Vector2(105,62),Clear); Button(board,"ENTER",new Vector2(125,-211),new Vector2(105,62),Submit); }
    protected override void NewRound() { StopAllCoroutines(); for(int i=0;i<4;i++) code[i]=Random.Range(0,10); entered.Clear(); UpdateDisplay(); status.color=Color.white; status.text="ZAPAMIĘTAJ KOD: "+code[0]+code[1]+code[2]+code[3]; StartCoroutine(HideCode()); }
    private IEnumerator HideCode() { yield return new WaitForSecondsRealtime(2.5f); if(isOpen) status.text="WPROWADŹ ZAPAMIĘTANY KOD"; }
    private void Digit(int n) { if(!isOpen || entered.Count>=4) return; entered.Add(n); UpdateDisplay(); }
    private void Clear() { if(!isOpen) return; entered.Clear(); UpdateDisplay(); }
    private void Submit() { if(!isOpen) return; if(entered.Count!=4) { status.text="KOD MUSI MIEĆ 4 CYFRY"; return; } for(int i=0;i<4;i++) if(entered[i]!=code[i]) { status.color=new Color(1,.4f,.35f); status.text="BŁĘDNY KOD — SPRÓBUJ PONOWNIE"; entered.Clear(); UpdateDisplay(); return; } Win("ZAMEK ODBLOKOWANY!"); }
    private void UpdateDisplay() { if(display==null)return; string value=""; for(int i=0;i<4;i++) value += (i<entered.Count?entered[i].ToString():"_")+(i<3?" ":""); display.text=value; }
}
