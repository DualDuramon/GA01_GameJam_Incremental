using System.Linq; using System.Collections.Generic; using UnityEngine; using UnityEditor; using UnityEngine.Rendering;
// 소품마다 라이트맵을 받을지 정한다. 바닥과 큰 물체, 그림자가 닿는 소품만 받고 나머지는 원래 환경광을 그대로 쓴다.
var maps = new[] { ("Map_Grassland", new Vector3(50, 330, 0)), ("Map_Desert", new Vector3(35, 330, 0)), ("Map_Snowfield", new Vector3(45, 330, 0)) };
var crystal = AssetDatabase.LoadAssetAtPath<Material>("Assets/03_Prefabs/Environment/Materials/Snow_Crystals.mat");
var log = new System.Text.StringBuilder();
bool Hit(Vector3 o, Vector3 d, Vector3[] v) {
    for (int i = 0; i < v.Length; i += 3) {
        Vector3 e1 = v[i + 1] - v[i], e2 = v[i + 2] - v[i], p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p);
        if (det > -1e-7f && det < 1e-7f) continue; float inv = 1 / det; Vector3 t = o - v[i]; float u = Vector3.Dot(t, p) * inv; if (u < 0 || u > 1) continue;
        Vector3 q = Vector3.Cross(t, e1); float w = Vector3.Dot(d, q) * inv; if (w < 0 || u + w > 1) continue; if (Vector3.Dot(e2, q) * inv > 0.02f) return true; }
    return false; }
foreach (var (name, euler) in maps) {
    string path = $"Assets/03_Prefabs/Environment/{name}.prefab"; var root = PrefabUtility.LoadPrefabContents(path); var toSun = -(Quaternion.Euler(euler) * Vector3.forward);
    var all = root.GetComponentsInChildren<MeshRenderer>(true);
    var casters = all.Where(r => r.shadowCastingMode != ShadowCastingMode.Off).Select(r => { var m = r.GetComponent<MeshFilter>().sharedMesh; var vs = m.vertices; var l = r.transform.localToWorldMatrix; return (r, r.bounds, tris: m.triangles.Select(i => l.MultiplyPoint3x4(vs[i])).ToArray()); }).ToArray();
    int excluded = 0, shaded = 0, probe = 0, normal = 0;
    foreach (var r in all) {
        var b = r.bounds; bool cast = r.shadowCastingMode != ShadowCastingMode.Off; bool ground = r.transform.parent.name == "Ground"; bool isCrystal = r.sharedMaterials.Contains(crystal);
        bool small = b.size.magnitude < 2.5f || (!cast && !ground); bool inShade = false;
        if (small && !isCrystal) for (int k = 0; k < 9 && !inShade; k++) {
            var o = new Vector3(Mathf.Lerp(b.min.x, b.max.x, 0.15f + 0.35f * (k % 3)), b.max.y + 0.02f, Mathf.Lerp(b.min.z, b.max.z, 0.15f + 0.35f * (k / 3)));
            inShade = casters.Any(c => c.r != r && c.bounds.IntersectRay(new Ray(o, toSun)) && Hit(o, toSun, c.tris)); }
        var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject) | StaticEditorFlags.ContributeGI; var receive = ReceiveGI.Lightmaps; float scale = 1;
        if (isCrystal || (small && !inShade)) { receive = ReceiveGI.LightProbes; if (!cast) { flags &= ~StaticEditorFlags.ContributeGI; excluded++; } else probe++; }
        else if (small) { shaded++; scale = b.size.magnitude < 2.5f ? 2 : 1; } else normal++;
        GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags); r.receiveGI = receive; r.scaleInLightmap = scale; }
    PrefabUtility.SaveAsPrefabAsset(root, path); PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine($"{name}: 라이트맵 {normal} + 그늘 소품 {shaded}, 그림자만 드리움 {probe}, 제외 {excluded}"); }
return log.ToString();
