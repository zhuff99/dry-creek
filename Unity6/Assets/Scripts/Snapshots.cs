using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DryCreek
{
    // Pictures of the game, from F9 anywhere or from the developer panel.
    // Each one is saved with the time in its name and copied, ready to paste.
    public partial class RanchGame
    {
        bool framing,hudInPictures;
        string lastPicture="";
        string PictureFolder => capture?Path.Combine(Application.temporaryCachePath,"Pictures"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"Dry Creek");

        void Snapshot() { if(!framing) StartCoroutine(TakeSnapshot()); }
        IEnumerator TakeSnapshot()
        {
            // Give the panel one frame to get out of the way.
            framing=true; yield return null; yield return new WaitForEndOfFrame();
            string message; Texture2D photo=null;
            try
            {
                photo=ScreenCapture.CaptureScreenshotAsTexture();
                Directory.CreateDirectory(PictureFolder);
                string name="Dry Creek "+DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"),path=Path.Combine(PictureFolder,name+".png");
                for(int n=2;File.Exists(path);n++) path=Path.Combine(PictureFolder,name+" ("+n+").png");
                byte[] png=photo.EncodeToPNG(); File.WriteAllBytes(path,png); lastPicture=path;
                bool copied=!capture && Copy(Bitmap(photo.GetPixels32(),photo.width,photo.height),png);
                message=copied?"Picture saved and copied. Paste it with Ctrl+V.":"Picture saved to Pictures / Dry Creek.";
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException) { message="Could not save the picture. "+e.Message; }
            finally { if(photo) Destroy(photo); framing=false; }
            devNote=message; Tell(message,3.5f);
        }

        void PictureControls(float x,float y)
        {
            if(Button(new(x,y,206,45),"Screenshot","F9")) Snapshot();
            if(Button(new(x+214,y,206,45),"Show HUD",hudInPictures?"ON":"OFF")) { hudInPictures=!hudInPictures; devNote=hudInPictures?"Pictures include the HUD.":"Pictures leave the HUD out."; }
            if(Button(new(x+428,y,206,45),"Face the camera","›")) FaceCamera();
            if(Button(new(x+642,y,206,45),"Open pictures","›"))
            {
                Directory.CreateDirectory(PictureFolder); Application.OpenURL(new Uri(PictureFolder).AbsoluteUri); devNote="Pictures / Dry Creek";
            }
        }
        // Turns the rancher around for a portrait, and hides the panel.
        void FaceCamera()
        {
            var toward=cam.transform.position-pos; toward.y=0; if(toward.sqrMagnitude<.01f || riding) { devNote="Get down from the horse first."; return; }
            face=toward.normalized; devOpen=false; view.Equip(tool,false);
            for(int i=0;i<40;i++) view.Draw(state,pos,face,false,false,.03f);
            Tell("F9 takes the picture.",3.5f);
        }

        // The layout Windows expects on the clipboard: a small header, then rows from the bottom up in blue, green, red.
        static byte[] Bitmap(Color32[] pixels,int wide,int high)
        {
            int row=(wide*3+3)/4*4; var data=new byte[40+row*high];
            void Put(int at,int value) { for(int i=0;i<4;i++) data[at+i]=(byte)(value>>8*i); }
            Put(0,40); Put(4,wide); Put(8,high); data[12]=1; data[14]=24; Put(20,row*high);
            for(int y=0;y<high;y++) for(int x=0;x<wide;x++) { var c=pixels[y*wide+x]; int i=40+y*row+x*3; data[i]=c.b; data[i+1]=c.g; data[i+2]=c.r; }
            return data;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern bool EmptyClipboard();
        [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint format,IntPtr memory);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterClipboardFormatW(string name);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags,UIntPtr bytes);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr memory);
        static bool Copy(byte[] bitmap,byte[] png)
        {
            if(!OpenClipboard(IntPtr.Zero)) return false;
            try
            {
                EmptyClipboard();
                bool Give(uint format,byte[] data)
                {
                    var memory=GlobalAlloc(2,(UIntPtr)data.Length); if(memory==IntPtr.Zero) return false;
                    var at=GlobalLock(memory); if(at==IntPtr.Zero) { GlobalFree(memory); return false; }
                    Marshal.Copy(data,0,at,data.Length); GlobalUnlock(memory);
                    // Windows owns the memory once it accepts it.
                    if(SetClipboardData(format,memory)!=IntPtr.Zero) return true; GlobalFree(memory); return false;
                }
                bool given=Give(8,bitmap); return Give(RegisterClipboardFormatW("PNG"),png) || given;
            }
            finally { CloseClipboard(); }
        }
#else
        static bool Copy(byte[] bitmap,byte[] png) => false;
#endif
    }
}
