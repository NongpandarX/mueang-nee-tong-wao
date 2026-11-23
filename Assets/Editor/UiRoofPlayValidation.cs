using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class UiRoofPlayValidation
{
    const string Request="Library/UiRoofPlayValidation.request";
    static int stage;
    static double nextAt;
    static ShopDemoController shop;
    static PlayerAndWorldController world;
    static UiRoofPlayValidation()
    {
        EditorApplication.delayCall += Begin;
        EditorApplication.playModeStateChanged += Changed;
    }
    static void Begin()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        if(SceneManager.GetActiveScene().path!="Assets/Scenes/BanBuaMarket.unity"||SceneManager.GetActiveScene().isDirty)return;
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!File.Exists(Request))return;
        stage=0; nextAt=EditorApplication.timeSinceStartup+3.0; EditorApplication.update+=Step;
    }
    static void Step()
    {
        if(EditorApplication.timeSinceStartup<nextAt)return;
        try
        {
            if(stage==0)
            {
                shop=UnityEngine.Object.FindAnyObjectByType<ShopDemoController>();
                world=UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
                Require(shop!=null && world!=null,"controllers");
                Require(UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length==1,"EventSystem");
                var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();
                Require(canvas!=null && canvas.GetComponent<GraphicRaycaster>()!=null,"GraphicRaycaster");
                var cc=world.PlayerTransform.GetComponent<CharacterController>();
                cc.enabled=false; world.PlayerTransform.position=new Vector3(-14,1,-15); cc.enabled=true;
                stage=1; nextAt=EditorApplication.timeSinceStartup+2; return;
            }
            if(stage==1)
            {
                ScreenCapture.CaptureScreenshot("Logs/RoofRepairPreview.png");
                stage=2; nextAt=EditorApplication.timeSinceStartup+2; return;
            }
            if(stage==2)
            {
                shop.OpenQuestDialogue(); Require(shop.IsDialogueOpen && world.IsLocked,"quest dialog opens");
                stage=3; nextAt=EditorApplication.timeSinceStartup+2; return;
            }
            if(stage==3)
            {
                ScreenCapture.CaptureScreenshot("Logs/QuestUiPreview.png");
                stage=4; nextAt=EditorApplication.timeSinceStartup+2; return;
            }
            if(stage==4)
            {
                shop.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Quest action").onClick.Invoke();
                Require(shop.QuestAccepted,"quest accept button");
                shop.CloseDialogue(); Require(!world.IsLocked,"quest close");
                shop.OpenDialogue();
                shop.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Choice 1").onClick.Invoke();
                Require(shop.Cash==30 && shop.QuestReadyToTurnIn && !shop.QuestComplete,"purchase UI");
                stage=5; nextAt=EditorApplication.timeSinceStartup+2; return;
            }
            if(stage==5)
            {
                ScreenCapture.CaptureScreenshot("Logs/ShopUiPreview.png");
                stage=6; nextAt=EditorApplication.timeSinceStartup+2; return;
            }
            shop.CloseDialogue(); shop.OpenQuestDialogue();
            shop.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Quest action").onClick.Invoke();
            Require(shop.QuestComplete && shop.PapayaInBag==0,"quest turn-in");
            shop.CloseDialogue(); Require(!world.IsLocked,"dialogue close");
            Debug.Log("UI_ROOF_PLAY_VALIDATION_PASSED: event system, quest/shop UI buttons, purchase and turn-in. Visual previews saved.");
            End();
        }
        catch(Exception error){Debug.LogException(error);End();}
    }
    static void Require(bool value,string message){if(!value)throw new Exception("UI/roof validation: "+message);}
    static void End(){EditorApplication.update-=Step;if(File.Exists(Request))File.Delete(Request);EditorApplication.ExitPlaymode();}
}
