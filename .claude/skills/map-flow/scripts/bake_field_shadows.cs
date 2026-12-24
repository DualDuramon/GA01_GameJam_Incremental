using System.Linq; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
var names = new[] { "NormalField", "DesertField", "SnowField" };
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.isDirty) { return "씬에 저장하지 않은 변경이 있다. 먼저 저장한다."; }
var fields = names.Select(n => scene.GetRootGameObjects().First(g => g.name == n)).ToArray();
var active = fields.Select(f => f.activeSelf).ToArray();
var crystal = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Prefabs/Environment/Materials/Snow_Crystals.mat");

// 굽는 동안만: 필드를 떨어뜨려 모두 켜고, 수정의 발광이 눈에 번지지 않게 한다.
for (int i = 0; i < fields.Length; i++) { fields[i].SetActive(true); fields[i].transform.position = new Vector3(300f * i, 0f, 0f); }
crystal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; crystal.DisableKeyword("_EMISSION");

System.Action done = null;
done = () =>
{
    Lightmapping.bakeCompleted -= done;
    for (int i = 0; i < fields.Length; i++) { fields[i].transform.position = Vector3.zero; fields[i].SetActive(active[i]); }
    crystal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; crystal.EnableKeyword("_EMISSION");
    EditorUtility.SetDirty(crystal); AssetDatabase.SaveAssets();
    Debug.Log("[필드 그림자 굽기] 완료, 씬 저장: " + EditorSceneManager.SaveScene(scene));
    System.IO.File.WriteAllText("Temp/bake_done.txt", "done");
};
System.IO.File.Delete("Temp/bake_done.txt");
Lightmapping.bakeCompleted += done;
return Lightmapping.BakeAsync();
