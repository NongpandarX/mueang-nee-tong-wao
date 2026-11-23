using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Applies a consistent village theme to the existing HUD and dialogue controls.</summary>
public static class VillageUiTheme
{
    private static readonly Color PanelColor = new Color(0.075f, 0.13f, 0.105f, 0.97f);
    private static readonly Color HudColor = new Color(0.075f, 0.13f, 0.105f, 0.94f);
    private static readonly Color Ink = new Color(0.97f, 0.95f, 0.87f, 1f);
    private static readonly Color Muted = new Color(0.78f, 0.85f, 0.75f, 1f);
    private static readonly Color Accent = new Color(0.91f, 0.69f, 0.35f, 1f);
    private static readonly Color Primary = new Color(0.22f, 0.46f, 0.31f, 1f);
    private static readonly Color Secondary = new Color(0.31f, 0.34f, 0.28f, 1f);

    public static void Apply(Canvas canvas)
    {
        if (canvas == null) return;
        Transform root = canvas.transform;
        var hud = root.Find("Mission HUD");
        if (hud != null) StyleHud(hud);
        var shop = root.Find("Dialogue Window");
        if (shop != null) StyleShop(shop);
        var quest = root.Find("Quest Window");
        if (quest != null) StyleQuest(quest);
        var prompt = root.Find("Shop prompt");
        if (prompt != null && prompt.TryGetComponent<TextMeshProUGUI>(out var promptText))
        {
            promptText.fontSize = 24f;
            promptText.color = Ink;
            promptText.fontStyle = FontStyles.Bold;
            promptText.enableAutoSizing = true;
            promptText.fontSizeMin = 18f;
            promptText.fontSizeMax = 24f;
        }
    }

    private static void StyleHud(Transform root)
    {
        SetPanel(root,HudColor);
        Place(root,new Vector2(0,1),new Vector2(0,1),new Vector2(0,1),new Vector2(22,-22),new Vector2(420,126));
        Strip(root,"Theme accent",new Color(0.91f,0.69f,0.35f,1f),new Vector2(0,1),new Vector2(0,1),new Vector2(0,1),new Vector2(0,0),new Vector2(5,126));
        Label(root,"Mission",20,Ink,true);
        SetStretchTop(root.Find("Mission"), 18, -16, -34, 48);
        Label(root,"Wallet",18,Accent,true);
        Place(root.Find("Wallet"),new Vector2(0,0),new Vector2(0.45f,0),new Vector2(0,0),new Vector2(18,14),new Vector2(-18,28));
        Label(root,"Inventory",18,Ink,false);
        Place(root.Find("Inventory"),new Vector2(0.45f,0),new Vector2(1,0),new Vector2(0,0),new Vector2(7,14),new Vector2(-22,28));
    }

    private static void StyleShop(Transform root)
    {
        SetPanel(root,PanelColor);
        Place(root,new Vector2(0.5f,0),new Vector2(0.5f,0),new Vector2(0.5f,0),new Vector2(0,20),new Vector2(800,390));
        Strip(root,"Theme accent",Accent,new Vector2(0,1),new Vector2(1,1),new Vector2(0,1),Vector2.zero,new Vector2(0,5));
        Label(root,"Shop name",26,Ink,true); FixedTop(root,"Shop name",26,16,530,42);
        StyleButton(root,"Close",Secondary); FixedTop(root,"Close",696,18,78,40);
        Label(root,"NPC reply",22,Ink,false); FixedTop(root,"NPC reply",26,68,748,55);
        Label(root,"Recognized transcript",18,Muted,false); FixedTop(root,"Recognized transcript",26,128,748,40);
        Label(root,"Speech status",16,Accent,false); FixedTop(root,"Speech status",26,170,748,30);
        StyleButton(root,"Microphone",Primary); FixedTop(root,"Microphone",26,208,180,46);
        Label(root,"Text test label",16,Muted,false); FixedTop(root,"Text test label",225,213,548,33);
        FixedTop(root,"Test input",26,265,610,45);
        var input=root.Find("Test input");
        if(input!=null && input.TryGetComponent<UnityEngine.UI.Image>(out var inputImage))
            inputImage.color=new Color(0.97f,0.97f,0.93f,1f);
        StyleButton(root,"Test submit",Primary); FixedTop(root,"Test submit",646,265,128,45);
        StyleButton(root,"Restart",Secondary); FixedTop(root,"Restart",26,329,125,42);
        Label(root,"Mic guidance",15,Muted,false); FixedTop(root,"Mic guidance",166,332,608,36);
    }

    private static void StyleQuest(Transform root)
    {
        SetPanel(root,PanelColor);
        Place(root,new Vector2(0.5f,0.5f),new Vector2(0.5f,0.5f),new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(680,270));
        Strip(root,"Theme accent",Accent,new Vector2(0,1),new Vector2(1,1),new Vector2(0,1),Vector2.zero,new Vector2(0,5));
        Label(root,"Quest giver name",26,Ink,true); FixedTop(root,"Quest giver name",24,17,500,42);
        StyleButton(root,"Quest close",Secondary); FixedTop(root,"Quest close",576,18,78,40);
        Label(root,"Quest message",22,Ink,false); FixedTop(root,"Quest message",24,70,632,105);
        StyleButton(root,"Quest action",Primary); FixedTop(root,"Quest action",24,199,190,48);
    }

    private static void SetPanel(Transform t,Color color)
    { if(t.TryGetComponent<UnityEngine.UI.Image>(out var image)){image.color=color; image.raycastTarget=true;} }
    private static void Label(Transform root,string name,float size,Color color,bool bold)
    {
        var t=root.Find(name);
        if(t==null || !t.TryGetComponent<TextMeshProUGUI>(out var text)) return;
        text.fontSize=size; text.color=color; text.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
        text.raycastTarget=false; text.enableAutoSizing=true; text.fontSizeMin=size-3f; text.fontSizeMax=size;
    }
    private static void StyleButton(Transform root,string name,Color color)
    {
        var t=root.Find(name);
        if(t==null || !t.TryGetComponent<UnityEngine.UI.Button>(out var button)) return;
        if(t.TryGetComponent<UnityEngine.UI.Image>(out var image)){image.color=Color.white; image.raycastTarget=true;}
        var colors=button.colors; colors.normalColor=color;
        colors.highlightedColor=Color.Lerp(color,Color.white,0.18f);
        colors.pressedColor=Color.Lerp(color,Color.black,0.18f);
        colors.disabledColor=new Color(0.35f,0.38f,0.34f,0.65f); button.colors=colors;
        var label=t.GetComponentInChildren<TextMeshProUGUI>(true);
        if(label!=null){label.color=Ink; label.fontSize=18f; label.fontStyle=FontStyles.Bold; label.raycastTarget=false;}
    }
    private static void FixedTop(Transform parent,string child,float x,float y,float w,float h)
    { Place(parent.Find(child),new Vector2(0,1),new Vector2(0,1),new Vector2(0,1),new Vector2(x,-y),new Vector2(w,h)); }
    private static void SetStretchTop(Transform t,float x,float y,float width,float height)
    { Place(t,new Vector2(0,1),new Vector2(1,1),new Vector2(0,1),new Vector2(x,y),new Vector2(width,height)); }
    private static void Place(Transform t,Vector2 min,Vector2 max,Vector2 pivot,Vector2 pos,Vector2 size)
    {
        if(t==null || !(t is RectTransform r)) return;
        r.anchorMin=min; r.anchorMax=max; r.pivot=pivot; r.anchoredPosition=pos; r.sizeDelta=size;
    }
    private static void Strip(Transform parent,string name,Color color,Vector2 min,Vector2 max,Vector2 pivot,Vector2 pos,Vector2 size)
    {
        var t=parent.Find(name);
        if(t==null)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent,false); go.transform.SetAsFirstSibling(); t=go.transform;
        }
        if(t.TryGetComponent<UnityEngine.UI.Image>(out var image)){image.color=color; image.raycastTarget=false;}
        Place(t,min,max,pivot,pos,size);
    }
}
