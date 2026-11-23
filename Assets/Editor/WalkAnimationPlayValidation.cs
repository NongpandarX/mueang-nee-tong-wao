using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class WalkAnimationPlayValidation
{
    const string Request="Library/WalkAnimationPlayValidation.request";
    static PlayerAndWorldController world;
    static PlayerWalkAnimator animation;
    static CharacterController controller;
    static Transform leg;
    static Quaternion rest;
    static float maxBlend, maxAngle;
    static double started;
    static int stage;
    static bool wallHit, captured;
    static WalkAnimationPlayValidation()
    {
        EditorApplication.delayCall+=Begin;
        EditorApplication.playModeStateChanged+=Changed;
    }
    static void Begin()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        if(SceneManager.GetActiveScene().path!="Assets/Scenes/BanBuaVillageAssets.unity"||SceneManager.GetActiveScene().isDirty)return;
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state!=PlayModeStateChange.EnteredPlayMode||!File.Exists(Request))return;
        stage=0; started=EditorApplication.timeSinceStartup; EditorApplication.update+=Step;
    }
    static void Step()
    {
        try
        {
            double elapsed=EditorApplication.timeSinceStartup-started;
            if(stage==0)
            {
                if(elapsed<3)return;
                world=UnityEngine.Object.FindAnyObjectByType<PlayerAndWorldController>();
                if(world==null||world.PlayerTransform==null)throw new Exception("player missing");
                animation=world.PlayerTransform.GetComponent<PlayerWalkAnimator>();
                controller=world.PlayerTransform.GetComponent<CharacterController>();
                leg=world.PlayerTransform.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="PT_LeftUpLeg");
                Require(animation!=null && controller!=null && leg!=null,"walk component/bones");
                controller.enabled=false;world.PlayerTransform.position=new Vector3(0,1,-15);controller.enabled=true;
                Physics.SyncTransforms(); rest=leg.localRotation;maxBlend=0;maxAngle=0;captured=false;
                stage=1;started=EditorApplication.timeSinceStartup;return;
            }
            if(stage==1)
            {
                if(elapsed<1.5)
                {
                    controller.Move(Vector3.forward*Mathf.Min(Time.deltaTime,0.05f)*2.5f);
                    maxBlend=Mathf.Max(maxBlend,animation.MotionBlend);
                    maxAngle=Mathf.Max(maxAngle,Quaternion.Angle(rest,leg.localRotation));
                    if(!captured && maxAngle>10f)
                    {ScreenCapture.CaptureScreenshot("Logs/WalkAnimationPreview.png");captured=true;}
                    return;
                }
                Require(maxBlend>0.8f && maxAngle>10f,"movement animates leg");
                stage=2;started=EditorApplication.timeSinceStartup;return;
            }
            if(stage==2)
            {
                if(elapsed<0.9)return;
                Require(animation.MotionBlend<0.05f && Quaternion.Angle(rest,leg.localRotation)<1f,"idle returns to rest");
                var shop=UnityEngine.Object.FindAnyObjectByType<ShopDemoController>();
                shop.OpenQuestDialogue();Require(world.IsLocked,"quest locks movement");
                stage=3;started=EditorApplication.timeSinceStartup;return;
            }
            if(stage==3)
            {
                controller.Move(Vector3.forward*Mathf.Min(Time.deltaTime,0.05f));
                if(elapsed<0.5)return;
                Require(animation.MotionBlend<0.05f,"locked dialogue does not animate");
                var shop=UnityEngine.Object.FindAnyObjectByType<ShopDemoController>();shop.CloseDialogue();
                var wall=GameObject.Find("House collision 1").GetComponent<BoxCollider>().bounds;
                controller.enabled=false;world.PlayerTransform.position=new Vector3(wall.center.x,1f,wall.min.z-0.65f);controller.enabled=true;
                Physics.SyncTransforms();wallHit=false;stage=4;started=EditorApplication.timeSinceStartup;return;
            }
            if(stage==4)
            {
                if(elapsed<1.6)
                {
                    var hit=controller.Move(Vector3.forward*Mathf.Min(Time.deltaTime,0.05f)*2f);
                    wallHit|=(hit&CollisionFlags.Sides)!=0;
                    return;
                }
                Require(wallHit && animation.MotionBlend<0.1f,"walking stops against collision");
                Debug.Log("PLAYER_WALK_VALIDATION_PASSED: movement animates bones, idle rests, dialogue lock and collision stop animation.");
                End();
            }
        }
        catch(Exception error){Debug.LogException(error);End();}
    }
    static void Require(bool value,string message){if(!value)throw new Exception("Walk animation validation: "+message);}
    static void End(){EditorApplication.update-=Step;if(File.Exists(Request))File.Delete(Request);EditorApplication.ExitPlaymode();}
}
