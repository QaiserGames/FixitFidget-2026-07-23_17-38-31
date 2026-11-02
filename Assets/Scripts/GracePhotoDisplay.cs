using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// A scene-mounted placeholder keepsake. Saved memory chooses visibility; the
// scene carries no separate collected flag that could drift from the checkpoint.
//
// THE CAPTION DRAWS WHERE WALLS HIDE IT (playtest 1 Nov 2026; his words at 40:31, on Back Street at night: "why is that being
// put on in the back? Like, I shouldn't be able to see this on the back."). The caption under the photo was an old TextMesh
// (Fixit Fidget › Content › Grace showcase made it) in Unity's default font material, whose shader ("GUI/Text Shader") skips
// the depth test and draws over everything: from behind the café the back wall showed "FINALLY IN THE FRAME / Grace's family
// reunion", mirrored, through the wall. So, as play starts, the caption is drawn again as a TextMesh Pro text in the game's
// own font (UiSkin.Font), which walls hide like any other thing in the room, in the same place, size and ink; the old text's
// renderer is switched off. Nothing in the scene or the prefab changes (both are his local content); the old text still
// carries the words (RefreshDisplay writes both). The lab: Fixit Fidget › Playtest › World looks - play check, which also
// fails on any world text left that ignores walls (WorldLooksCheck).
public class GracePhotoDisplay : MonoBehaviour
{
    [SerializeField] private GameObject photograph;
    [SerializeField] private GameObject smudge;
    [SerializeField] private TextMesh caption;
    private TextMeshPro worldCaption;
    private float nextRefresh;
    public string DisplayedVariant { get; private set; } = "";
    /// <summary>The caption as it is drawn (TextMesh Pro: walls hide it); null before play starts or with no caption (labs).</summary>
    public TextMeshPro WorldCaption => worldCaption;
    /// <summary>The scene's old caption (its renderer off while playing; labs).</summary>
    public TextMesh OldCaption => caption;

    private void Start()
    {
        MakeTheCaption();
        RefreshDisplay();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.5f;
        RefreshDisplay();
    }

    public static bool CanDisplay(RegularMemoryData memory) => memory != null
        && memory.profileId == GraceCameraEpisode.ProfileId && memory.gracePhotoClaimed
        && (memory.gracePhotoVariant == nameof(GracePhotoOutcome.Clear)
            || memory.gracePhotoVariant == nameof(GracePhotoOutcome.Imperfect));

    public void RefreshDisplay()
    {
        RegularMemoryData memory = SaveManager.Instance != null
            ? SaveManager.Instance.MemoryForId(GraceCameraEpisode.ProfileId) : null;
        bool visible = CanDisplay(memory);
        DisplayedVariant = visible ? memory.gracePhotoVariant : "";
        if (photograph != null) photograph.SetActive(visible);
        if (smudge != null) smudge.SetActive(visible && DisplayedVariant == nameof(GracePhotoOutcome.Imperfect));
        string words = visible
            ? (DisplayedVariant == nameof(GracePhotoOutcome.Clear)
                ? "FINALLY IN THE FRAME\nGrace's family reunion"
                : "ARTISTIC, APPARENTLY\nGrace's family reunion")
            : "";
        if (caption != null) caption.text = words;
        if (worldCaption != null && worldCaption.text != words) worldCaption.text = words;
    }

    // The same place as the old text (a sibling, so it shows and hides with the photograph), the same size (a TextMesh's
    // letters are its font size times its character size, tenths of a metre; a TextMesh Pro text's are its font size, the
    // same tenths), the same ink, centred both ways as the old text's anchor was.
    private void MakeTheCaption()
    {
        if (caption == null || worldCaption != null || !Application.isPlaying) return;
        Transform old = caption.transform;
        var go = new GameObject("Photo caption (TextMesh Pro: walls hide it)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        go.transform.SetParent(old.parent, false);
        go.transform.localPosition = old.localPosition;
        go.transform.localRotation = old.localRotation;
        go.transform.localScale = old.localScale;
        worldCaption = go.AddComponent<TextMeshPro>();
        UiSkin.UseFont(worldCaption);
        worldCaption.fontSize = (caption.fontSize > 0 ? caption.fontSize : 16) * caption.characterSize;
        worldCaption.color = caption.color;
        worldCaption.alignment = TextAlignmentOptions.Center;
        worldCaption.textWrappingMode = TextWrappingModes.NoWrap;
        worldCaption.overflowMode = TextOverflowModes.Overflow;
        worldCaption.rectTransform.sizeDelta = new Vector2(.6f, .2f);
        worldCaption.text = caption.text;
        MeshRenderer drawn = go.GetComponent<MeshRenderer>();
        if (drawn != null)
        {
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
        }
        Renderer before = caption.GetComponent<Renderer>();
        if (before != null) before.enabled = false;
        Debug.Log("[Grace's photo] Its caption is drawn in the game's font now, where walls hide it (it showed through the café's back wall: his playtest of 1 Nov).");
    }
}
