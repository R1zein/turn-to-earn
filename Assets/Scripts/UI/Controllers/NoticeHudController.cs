using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

// Notices as lines under the top centre, newest last; each fades out on its own. The
// same text again only stays longer: swinging at a full storage must not fill the screen.
public class NoticeHudController : IInitializable, IDisposable, ITickable
{
    private const float ShownSeconds = 3f;
    private const float FadeSeconds = 0.5f;

    private class Line
    {
        public string Text;
        public VisualElement Element;
        public float SecondsLeft;
    }

    [Inject] private UIDocument document;
    [Inject] private Notices notices;

    private readonly List<Line> lines = new List<Line>();
    private VisualElement list;
    private VisualTreeAsset template;

    public void Initialize()
    {
        list = document.rootVisualElement.Q("NoticeList");
        template = document.rootVisualElement.Q<TemplateContainer>("NoticeTemplate").templateSource;
        notices.OnShown += Show;
    }

    public void Dispose() => notices.OnShown -= Show;

    public void Tick()
    {
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            Line line = lines[i];
            line.SecondsLeft -= Time.unscaledDeltaTime;
            line.Element.style.opacity = Mathf.Clamp01(line.SecondsLeft / FadeSeconds);
            if (line.SecondsLeft > 0f)
                continue;

            line.Element.RemoveFromHierarchy();
            lines.RemoveAt(i);
        }
    }

    private void Show(string text)
    {
        Line line = lines.Find(shown => shown.Text == text);
        if (line == null)
        {
            line = new Line { Text = text, Element = template.Instantiate() };
            line.Element.pickingMode = PickingMode.Ignore;
            line.Element.Q<Label>("NoticeText").text = text;
            list.Add(line.Element);
            lines.Add(line);
        }
        line.SecondsLeft = ShownSeconds + FadeSeconds;
    }
}
