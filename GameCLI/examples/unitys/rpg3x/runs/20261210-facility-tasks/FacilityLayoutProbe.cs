using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Newtonsoft.Json;
using Oathx.Pathfinder;
using Oathx.Battle.Maths;
[InitializeOnLoad]
public static class FacilityLayoutProbe
{
    static FacilityLayoutProbe(){EditorApplication.update+=Run;}
    static void Run()
    {
        const string marker="Library/FacilityLayoutProbe.request";
        if(!File.Exists(marker)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        File.Delete(marker);
        var path="Assets/Scenes/Home.unity";
        var scene=SceneManager.GetSceneByPath(path);
        bool opened=!scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        var map=AssetDatabase.LoadAssetAtPath<GridMapAsset>("Assets/Data/Navigation/HomeGrid.asset").CreateMap();
        var result=new System.Collections.Generic.List<object>();
        foreach(var row in JsonConvert.DeserializeObject<Config.BuildingConfig>(File.ReadAllText("Assets/Data/Jsons/Excels/BuildingConfig.bytes")).data.Values)
        {
            var parts=row.ScenePath.Split(new[]{'/'},2);
            var root=scene.GetRootGameObjects().Single(v=>v.name==parts[0]).transform.Find(parts[1]);
            var renderers=root.GetComponentsInChildren<Renderer>();
            var bounds=renderers[0].bounds;
            foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            Vector3 chosen=Vector3.zero; float best=float.MaxValue;
            for(float x=bounds.min.x-3;x<=bounds.max.x+3;x+=.5f)
            for(float z=bounds.min.z-3;z<=bounds.max.z+3;z+=.5f)
            {
                var p=new Vector3(x,0,z);
                if(x>bounds.min.x-.8f&&x<bounds.max.x+.8f&&z>bounds.min.z-.8f&&z<bounds.max.z+.8f)continue;
                bool valid=true;
                foreach(var d in new[]{Vector3.zero,Vector3.left,Vector3.right,Vector3.forward,Vector3.back})
                {
                    var q=p+d*.65f;
                    if(!map.TryWorldToCell(new F64Vector3D(f64.FromFloat(q.x),f64.Zero,f64.FromFloat(q.z)),out var gx,out var gz)||!map.IsWalkable(gx,gz)){valid=false;break;}
                }
                float score=Vector3.Distance(p,bounds.center)+Vector3.Distance(p,new Vector3(512,0,512))*.05f;
                if(valid&&score<best){chosen=p;best=score;}
            }
            if(best==float.MaxValue)throw new Exception("No NPC position "+row.ID);
            result.Add(new {buildingId=row.ID,x=chosen.x,y=0f,z=chosen.z,yaw=135f,radius=2.5f,center=bounds.center.ToString(),size=bounds.size.ToString()});
        }
        File.WriteAllText("../runs/20261210-facility-config/positions.json",JsonConvert.SerializeObject(result,Formatting.Indented));
        EditorSceneManager.CloseScene(scene,true);
    }
}
