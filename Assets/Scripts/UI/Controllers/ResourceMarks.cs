using UnityEngine.UIElements;

// Fills an element made from the ResourceMarks template. A price shows only what it
// asks for (FREE if nothing) and turns hot what the wallet is short of; an amount
// (the wallet, a capacity) always shows what is mined from the start, and coal and
// ingots only when there are any. Marks are named after ResourceKind.
public class ResourceMarks
{
    public void Show(VisualElement marks, AllResources amount, AllResources have, bool isPrice)
    {
        foreach (ResourceKind kind in AllResources.Kinds)
        {
            VisualElement mark = marks.Q(kind.ToString());
            int value = amount[kind];
            bool isShown = value > 0 || (!isPrice && kind <= ResourceKind.Gold);
            mark.EnableInClassList("hidden", !isShown);
            Label number = mark.Q<Label>("Value");
            number.text = value.ToString();
            bool isShort = isPrice && value > have[kind];
            number.EnableInClassList("text-hot", isShort);
            number.EnableInClassList("text-muted", !isShort);
        }
        marks.Q("Free").EnableInClassList("hidden", !isPrice || !amount.IsZero);
    }
}
