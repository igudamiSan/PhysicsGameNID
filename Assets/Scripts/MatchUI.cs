using UnityEngine;
using UnityEngine.UI;

// Creates and updates the score and winner text.
public class MatchUI : MonoBehaviour
{
    public int scoreSize = 60;
    public int titleSize = 130;
    public int subtitleSize = 50;

    Text score, title, subtitle;

    void Awake()
    {
        var canvasObject = new GameObject("Match Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        score = CreateText(canvasObject.transform, "Score", scoreSize, 470f);
        title = CreateText(canvasObject.transform, "Title", titleSize, 60f);
        subtitle = CreateText(canvasObject.transform, "Subtitle", subtitleSize, -60f);
    }

    public void ShowScore(WormTail[] players, int[] wins)
    {
        score.text = Colored(players[0].playerName + "  " + wins[0], players[0].playerColor)
            + "   -   "
            + Colored(wins[1] + "  " + players[1].playerName, players[1].playerColor);
    }

    public void ShowMessage(string main, string small, Color color)
    {
        title.text = main;
        title.color = color;
        subtitle.text = small;
    }

    static string Colored(string text, Color color) =>
        "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";

    // y is measured from the middle of a 1080-high screen.
    static Text CreateText(Transform parent, string name, int size, float y)
    {
        var text = new GameObject(name, typeof(Text), typeof(Outline)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.rectTransform.sizeDelta = new Vector2(1800f, size * 1.5f);
        text.rectTransform.anchoredPosition = new Vector2(0f, y);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;

        // Keeps the text readable over the floor, walls and worms.
        var outline = text.GetComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(3f, -3f);
        return text;
    }
}
