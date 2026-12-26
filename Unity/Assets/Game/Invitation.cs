using UnityEngine;
using static UnityEngine.TextAnchor;

namespace Dealer
{
    public sealed partial class PokerApp
    {
        const int CardWidth=1200, CardHeight=800;

        // Identical layout for the scaled preview and the exported image. Never capture the screen.
        void DrawInvitation(Transform card)
        {
            var run=player.daily;
            Box(card,0,0,CardWidth,CardHeight,"08162B",0,"122D4B");
            Box(card,0,0,1200,526,"FFFFFF",0,null,"Dealer",new Rect(0,74f/600,1,526f/600));
            Box(card,0,0,740,526,"05132A00",0,"05132AF8").horizontal=true;
            Box(card,0,352,1200,174,"05132A00",0,"05132AE0");

            Shine(card,"Maya’s Daily Challenge",52,42,574,69,46,White,MiddleLeft);
            Label(card,DailyRun.DayLabel(dailyDay)+" UTC",55,112,550,50,32,Muted,MiddleLeft);
            Shine(card,run.Wins+" / 5",42,159,400,228,146,Gold,MiddleLeft);
            Shine(card,run.Wins==1 ? "WIN" : "WINS",392,261,150,80,44,Gold,MiddleLeft);
            for(int i=0;i<DailyRun.Count;i++)
            {
                string color=run.Won(i)?Mint:run.Tied(i)?Gold:"FF99A6";
                var chip=Box(card,53+124*i,403,110,64,color,15);
                Label(chip.transform,run.Won(i)?"WIN":run.Tied(i)?"TIE":"LOSS",0,0,110,64,30,Dark,MiddleCenter,bold);
            }
            Box(card,0,524,1200,4,Gold);
            Shine(card,run.Challenge,52,556,836,86,62,White,MiddleLeft);
            Label(card,Application.productName,55,657,820,55,40,Gold,MiddleLeft,bold);
            Label(card,"Get it on Google Play and open Daily",55,712,826,60,35,White,MiddleLeft);
            Box(card,914,540,244,244,"FFFFFF",12,null,"InviteQR");
        }

        byte[] RenderInvitation()
        {
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(CardWidth,CardHeight,24,RenderTextureFormat.ARGB32);
            var root=new GameObject("Invitation camera",typeof(Camera));
            Texture2D pixels=null;
            try
            {
                var camera=root.GetComponent<Camera>();
                camera.enabled=false;
                camera.targetTexture=target;
                camera.orthographic=true;
                camera.orthographicSize=CardHeight*.5f;
                camera.cullingMask=1<<29;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=C(Ink);
                var sheet=new GameObject("Invitation",typeof(Canvas)).GetComponent<Canvas>();
                sheet.renderMode=RenderMode.WorldSpace;
                sheet.transform.SetParent(root.transform,false);
                sheet.transform.localPosition=Vector3.forward*10;
                ((RectTransform)sheet.transform).sizeDelta=new Vector2(CardWidth,CardHeight);
                DrawInvitation(sheet.transform);
                foreach(var child in sheet.GetComponentsInChildren<Transform>()) child.gameObject.layer=29;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active=target;
                pixels=new Texture2D(CardWidth,CardHeight,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,CardWidth,CardHeight),0,0,false);
                return pixels.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active=previous;
                root.GetComponent<Camera>().targetTexture=null;
                Destroy(root);
                if (pixels) Destroy(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
