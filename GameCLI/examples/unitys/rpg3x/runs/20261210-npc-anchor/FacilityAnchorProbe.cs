using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class FacilityAnchorProbe
{
    const string output="../runs/20261210-npc-anchor";
    static FacilityAnchorProbe(){EditorApplication.update+=Check;}
    static async void Check()
    {
        const string marker="Library/FacilityAnchorProbe.request";
        if(!File.Exists(marker)||EditorApplication.isCompiling||EditorApplication.isPlaying)return;
        File.Delete(marker);Directory.CreateDirectory(output);File.WriteAllText(output+"/editor-result.txt","RUNNING\n");
        try{await Verify();File.AppendAllText(output+"/editor-result.txt","PASS ALL\n");}
        catch(Exception e){File.AppendAllText(output+"/editor-result.txt","FAIL "+e);Debug.LogException(e);}
    }
    static void Require(bool ok,string text)
    {
        if(!ok)throw new Exception(text);
        File.AppendAllText(output+"/editor-result.txt","PASS "+text+"\n");
    }
    static async Task Verify()
    {
        var window=EditorWindow.GetWindow<FacilityNpcEditorWindow>();window.CreateAnchors();
        var anchors=FacilityNpcEditorWindow.GetAnchors();
        Require(anchors.Length==5,"created five building-owned anchors");
        Require(anchors.All(a=>a.gameObject.CompareTag("EditorOnly")&&a.name=="NpcAnchor"),"editor-only nodes named NpcAnchor");
        var config=JsonConvert.DeserializeObject<Config.FacilityConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FacilityConfig.bytes"));
        foreach(var a in anchors)
        {
            var f=config.data[a.id];
            Require(Vector3.Distance(a.transform.position,new Vector3(f.X,f.Y,f.Z))<.001f,"world-space configured position "+a.id);
            Require(a.transform.childCount==1,"one transient NPC preview "+a.id);
            Require(a.GetComponentsInChildren<Renderer>().Length>0,"real NPC meshes exist "+a.id);
            Require(a.GetComponentsInChildren<Renderer>().All(r=>!r.enabled),"preview hidden outside Scene rendering "+a.id);
            Require(a.transform.GetChild(0).GetComponentsInChildren<MonoBehaviour>().Length==0,"no gameplay scripts on preview "+a.id);
        }
        var target=anchors.Single(a=>a.id==3);var original=target.transform.position;var rotation=target.transform.rotation;var radius=target.radius;
        var view=EditorWindow.GetWindow<SceneView>();Selection.activeGameObject=target.gameObject;
        view.LookAtDirect(original+Vector3.up,Quaternion.Euler(35,-135,0),8f);view.orthographic=true;view.Repaint();
        Undo.IncrementCurrentGroup();Undo.RecordObject(target.transform,"Move NPC acceptance");target.transform.position=original+Vector3.right*.25f;Undo.FlushUndoRecordObjects();
        Undo.PerformUndo();Require(Vector3.Distance(target.transform.position,original)<.001f,"movement undo restores position");
        Undo.PerformRedo();Require(Vector3.Distance(target.transform.position,original+Vector3.right*.25f)<.001f,"movement redo restores edit");
        Require(anchors.All(a=>a.transform.childCount==1),"undo redo refreshes previews without duplication");
        target.transform.rotation=Quaternion.Euler(0,15,0);target.Configure(3,radius+.25f);
        try
        {
            Require(await window.Synchronize(),"actual editor sync saves Excel export and scene");
            var current=JsonConvert.DeserializeObject<Config.FacilityConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/FacilityConfig.bytes")).data[3];
            Require(Mathf.Abs(current.X-(original.x+.25f))<.001f&&Mathf.Abs(Mathf.DeltaAngle(current.Yaw,15))<.001f&&Mathf.Abs(current.Radius-(radius+.25f))<.001f,"position yaw radius exported");
            var task=window.Synchronize();target.transform.position+=Vector3.right*.25f;EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
            Require(!await task,"concurrent scene edit does not report synchronized success");
            Require(Vector3.Distance(target.transform.position,original+Vector3.right*.5f)<.001f,"concurrent edit is preserved without overwrite");
        }
        finally
        {
            target.transform.position=original;target.transform.rotation=rotation;target.Configure(3,radius);
            Require(await window.Synchronize(),"restored authored station and all exports");
        }
        Require(!File.ReadAllText("Assets/Scenes/Home.unity").Contains("NPC Preview"),"preview hierarchy not serialized in scene");
        window.Close();Require(anchors.All(a=>a.transform.childCount==0),"closing window releases previews");
        var scene=SceneManager.GetSceneByPath("Assets/Scenes/Home.unity");EditorSceneManager.CloseScene(scene,true);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Home.unity",OpenSceneMode.Additive);
        anchors=FacilityNpcEditorWindow.GetAnchors();Require(anchors.Length==5&&anchors.All(a=>a.transform.childCount==0),"scene reload preserves anchors without previews");
        window=EditorWindow.GetWindow<FacilityNpcEditorWindow>();
        Require(anchors.All(a=>a.transform.childCount==1),"reopening window rebuilds previews");
        target=anchors.Single(a=>a.id==3);Selection.activeGameObject=target.gameObject;
        view.LookAtDirect(target.transform.position+Vector3.up,Quaternion.Euler(35,-135,0),8f);view.orthographic=true;view.Repaint();
        var camera=view.camera;var rt=new RenderTexture(800,800,24);camera.targetTexture=rt;camera.Render();
        var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(800,800,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,800,800),0,0);image.Apply();File.WriteAllBytes(output+"/scene-preview.png",image.EncodeToPNG());
        RenderTexture.active=previous;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);
        Require(anchors.All(a=>a.GetComponentsInChildren<Renderer>().All(r=>!r.enabled)),"Scene render returns previews to hidden state");
        window.Close();EditorSceneManager.CloseScene(scene,true);
    }
}




