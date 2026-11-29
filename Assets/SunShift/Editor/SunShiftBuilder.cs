using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace SunShift.Editor
{
    // Editor-only authoring. Saved scene objects, never runtime generation.
    public static class SunShiftBuilder
    {
        const string Root="Assets/SunShift/";
        static Material checker,white,grey,accent;
        [MenuItem("Sun Shift/Build City Whitebox")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play mode first.");
            if(SceneManager.GetActiveScene().isDirty)throw new System.InvalidOperationException("Save current scene first.");
            Directory.CreateDirectory(Root+"Meshes");Directory.CreateDirectory(Root+"Textures");MakeChecker();
            checker=Mat("City Road Checker",new Color(.63f,.65f,.67f));checker.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Textures/Checker_1m.png"));
            white=Mat("City White Massing",new Color(.87f,.87f,.87f));grey=Mat("City Block Ground",new Color(.63f,.64f,.65f));accent=Mat("Blockout Player",new Color(.12f,.42f,.62f));
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var systems=Group("00_GAMEPLAY");var ground=Group("01_STREETS_AND_PLAZA");var blocks=Group("02_CITY_BLOCKS");var anchors=Group("03_SPAWN");var player=Group("04_PLAYER");var lights=Group("05_LIGHTING_AND_CAMERA");
            ShadowSceneRegistration.EnsureLayers();
            var game=systems.gameObject.AddComponent<SunShiftPrototype>();game.groundMask=LayerMask.GetMask(ShadowSceneRegistration.GroundLayer);game.shadowMask=LayerMask.GetMask(ShadowSceneRegistration.ShadowLayer,SunShiftPrototype.TreeShadowLayer);
            var baseFloor=Box("Street_Ground_76x60m",ground,new Vector3(0,-.3f,0),new Vector3(76,.6f,60),checker,false);baseFloor.layer=LayerMask.NameToLayer(ShadowSceneRegistration.GroundLayer);
            var plaza=Box("Central_Plaza_12x10m",ground,new Vector3(0,.015f,0),new Vector3(12,.03f,10),grey,false);plaza.layer=LayerMask.NameToLayer(ShadowSceneRegistration.GroundLayer);
            // 8 urban blocks. Gaps between their ground slabs are streets, with no decorative road meshes.
            for(int row=0;row<2;row++)for(int col=0;col<4;col++)
            {
                int id=row*4+col+1;float x=-24+col*16;float z=row==0?-17:17;
                var block=Group("Block_"+id.ToString("00"),blocks);block.position=new Vector3(x,0,z);
                var lot=Box("Block_"+id+"_Ground",block,new Vector3(x,.025f,z),new Vector3(12,.05f,18),grey,false);lot.layer=LayerMask.NameToLayer(ShadowSceneRegistration.GroundLayer);
                float tall=12+(id*7)%15;float low=5+(id*3)%6;float mid=9+(id*5)%9;
                AddBuilding(game,block,"B"+id+"_Tower",new Vector3(x-3,0,z+2.8f),new Vector3(4.2f,tall,7.5f));
                AddBuilding(game,block,"B"+id+"_Slab",new Vector3(x+2.6f,0,z+4.2f),new Vector3(4.3f,mid,5));
                AddBuilding(game,block,"B"+id+"_LowRise",new Vector3(x+1,0,z-5.4f),new Vector3(8.5f,low,4.5f));
            }
            // End blocks cast long shadows into the boulevard; both are playable occluders.
            var west=Group("West_Boulevard_Block",blocks);AddBuilding(game,west,"West_Tower_Start",new Vector3(-33,0,0),new Vector3(6,28,10));
            var east=Group("East_Boulevard_Block",blocks);AddBuilding(game,east,"East_Tower",new Vector3(33,0,0),new Vector3(6,24,10));
            var spawn=Group("Spawn_In_Shadow",anchors);spawn.position=new Vector3(-28,0,0);game.spawnPoint=spawn;
            var actor=Group("Player",player);actor.position=spawn.position;game.actor=actor;
            var capsule=GameObject.CreatePrimitive(PrimitiveType.Capsule);capsule.name="Player_Capsule";capsule.transform.SetParent(actor,false);capsule.transform.localPosition=new Vector3(0,.7f,0);capsule.transform.localScale=new Vector3(.55f,.7f,.55f);Object.DestroyImmediate(capsule.GetComponent<Collider>());capsule.GetComponent<Renderer>().sharedMaterial=accent;capsule.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var sunObject=new GameObject("Sun_Directional");sunObject.transform.SetParent(lights,false);var sun=sunObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.color=Color.white;sun.shadows=LightShadows.Hard;sun.shadowBias=.02f;sun.shadowNormalBias=.01f;sun.shadowNearPlane=.05f;sun.useViewFrustumForShadowCasterCull=false;game.sunlight=sun;
            RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.22f,.24f,.27f);RenderSettings.skybox=null;RenderSettings.fog=false;
            var cameraObject=new GameObject("Main Camera");cameraObject.tag="MainCamera";cameraObject.transform.SetParent(lights,false);var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=44;camera.nearClipPlane=.1f;camera.farClipPlane=250;camera.transform.position=new Vector3(-48,76,-65);camera.transform.LookAt(new Vector3(0,6,0));camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.20f,.22f,.25f);cameraObject.AddComponent<AudioListener>();game.view=camera;
            cameraObject.AddComponent<SunShiftCityCamera>();
            string pipelinePath=Root+"Materials/City Shadows.asset";if(!File.Exists(pipelinePath))AssetDatabase.CopyAsset("Assets/Settings/URP-HighFidelity.asset",pipelinePath);
            game.shadowPipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);var pipeline=new SerializedObject(game.shadowPipeline);pipeline.FindProperty("m_ShadowDistance").floatValue=180;pipeline.FindProperty("m_ShadowCascadeCount").intValue=2;pipeline.ApplyModifiedPropertiesWithoutUndo();
            game.SetSun(0);game.playerPosition=spawn.position;SunShiftCameraSetup.Configure(game);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene,Root+"Scenes/SunShiftCityWhitebox.unity");Selection.activeGameObject=blocks.gameObject;
            if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.LookAt(new Vector3(0,3,0),Quaternion.Euler(42,30,0),65);
            Debug.Log("SUN SHIFT: 76x60m city, 8 blocks, 26 functional building masses. No decorative borders, dials or gates.");
        }
        static void AddBuilding(SunShiftPrototype game,Transform parent,string name,Vector3 center,Vector3 size)
        {
            var go=Box(name,parent,center+Vector3.up*(size.y*.5f+.05f),size,white,true);go.layer=LayerMask.NameToLayer(ShadowSceneRegistration.ShadowLayer);
        }
        static Transform Group(string name,Transform parent=null){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
        static GameObject Box(string name,Transform parent,Vector3 position,Vector3 size,Material material,bool cast,bool collision=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.position=position;
            var mesh=Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);mesh.name=name;var vertices=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++){vertices[i]=Vector3.Scale(vertices[i],size);var v=vertices[i];var n=normals[i];uv[i]=Mathf.Abs(n.y)>.5f?new Vector2(v.x,v.z)*.5f:Mathf.Abs(n.x)>.5f?new Vector2(v.z,v.y)*.5f:new Vector2(v.x,v.y)*.5f;}
            mesh.vertices=vertices;mesh.uv=uv;mesh.RecalculateBounds();go.GetComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,name);
            var box=go.GetComponent<BoxCollider>();box.size=size;if(!collision)Object.DestroyImmediate(box);
            var r=go.GetComponent<Renderer>();r.sharedMaterial=material;r.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;r.receiveShadows=true;return go;
        }
        static Mesh SaveMesh(Mesh mesh,string name)
        {
            string path=Root+"Meshes/"+name+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(previous==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}EditorUtility.CopySerialized(mesh,previous);Object.DestroyImmediate(mesh);return previous;
        }
        static Material Mat(string name,Color color)
        {
            string path=Root+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.05f);EditorUtility.SetDirty(m);return m;
        }
        static void MakeChecker()
        {
            var tex=new Texture2D(256,256,TextureFormat.RGB24,false);
            for(int y=0;y<256;y++)for(int x=0;x<256;x++){bool line=x%128<2||y%128<2;float c=line?.36f:((x/128+y/128)%2==0?.76f:.58f);tex.SetPixel(x,y,new Color(c,c,c));}
            tex.Apply();string path=Root+"Textures/Checker_1m.png";File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Bilinear;importer.anisoLevel=8;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        [MenuItem("Sun Shift/Verify Playable Route")]
        public static void Verify()
        {
            var game=Object.FindObjectOfType<SunShiftPrototype>();if(game==null||!EditorApplication.isPlaying)throw new System.InvalidOperationException("Open prototype and enter Play mode first.");Directory.CreateDirectory("Artifacts");
            try{var result=SunShiftCityValidation.Verify(game);File.WriteAllText("Artifacts/SunShift-verification.txt",result);Debug.Log("SUN SHIFT "+result);}catch(System.Exception e){File.WriteAllText("Artifacts/SunShift-verification.txt","FAIL: "+e.Message);throw;}
        }
    }
}
