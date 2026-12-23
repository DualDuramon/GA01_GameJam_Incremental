"""맵 시안용 Blender 도구. 사용법은 ../references/mockup.md에 있다.

모든 함수의 좌표, 회전, 스케일은 Unity 월드 기준이다(x 오른쪽, y 위, z 앞, yaw는 도 단위).
Blender 축으로 바꾸는 일은 to_blender()와 put() 안에서만 한다. 배치 정보는 .blend에 저장되므로
Blender를 다시 켠 뒤에도 export()할 수 있다.
"""
import json
import math
import os
import random
import re
from collections import Counter
from pathlib import Path

import bmesh
import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector

REPO = Path(__file__).resolve().parents[4]
EXTERNAL = REPO / 'Assets/99_ExternalAssets'
PREFAB, FBX, GUID = {}, {}, {}


# ---------------------------------------------------------------- 에셋 읽기

def scan(*folders):
    """EXTERNAL 아래 폴더의 프리팹, FBX, 머티리얼, 텍스처를 색인한다. Blender를 켤 때마다 한 번 부른다."""
    for folder in folders:
        root = EXTERNAL / folder
        if not root.is_dir():
            raise FileNotFoundError(root)
        for path, _, files in os.walk(root):
            for f in files:
                stem, ext = os.path.splitext(f)
                full = os.path.join(path, f).replace('\\', '/')
                if ext == '.prefab':
                    add(PREFAB, stem, full)
                elif ext.lower() == '.fbx':
                    add(FBX, stem, full)
                elif ext == '.meta' and stem.lower().endswith(('.mat', '.png', '.tga', '.jpg', '.psd')):
                    m = re.search(r'^guid: (\w+)', open(full, encoding='utf8').read(), re.M)
                    GUID[m[1]] = full[:-5]
    print('프리팹', len(PREFAB), 'FBX', len(FBX))


def add(index, name, path):
    paths = index.setdefault(name, [])
    if path not in paths:
        paths.append(path)


def prefab_path(name):
    """이름이 같은 프리팹이 여럿이면 오브젝트가 하나뿐인 것을 고른다. 자식 콜라이더가 없어 다루기 쉽다."""
    if name not in PREFAB:
        raise KeyError(f'{name}: 색인에 없다. scan()을 먼저 부르거나 이름을 확인한다')
    return min(PREFAB[name], key=lambda p: (len(docs(p, 1)), p))


def docs(path, class_id):
    text = open(path, encoding='utf8').read()
    return [d for d in re.split(r'^--- !u!', text, flags=re.M)[1:] if d.startswith(f'{class_id} ')]


def prefab_materials(name):
    out = []
    for class_id in (23, 137):
        for d in docs(prefab_path(name), class_id):
            block = re.search(r'm_Materials:\n((?:  - .*\n)+)', d)
            out += [GUID.get(g, g) for g in re.findall(r'guid: (\w+)', block[1])] if block else []
    return out


def describe(*names):
    """배치 전에 볼 정보. 피벗이 치우쳤거나 루트에 회전·스케일이 있거나 머티리얼이 다른 에셋을 찾는다."""
    for n in names:
        p = prefab_path(n)
        lo, hi = unity_bounds(load(n))
        root = next((d for d in docs(p, 4) if 'm_Father: {fileID: 0}' in d), '')
        spin = re.search(r'm_LocalRotation: (.*)', root)
        size = re.search(r'm_LocalScale: (.*)', root)
        print(f'{n}: 크기', fmt(hi - lo), '중심', fmt((hi + lo) / 2), '삼각형', tris(load(n)),
              '| 머티리얼', [m.name[2:] for m in load(n).materials],
              '| 콜라이더', sum(len(docs(p, c)) for c in (64, 65, 135, 136)), 'LODGroup', len(docs(p, 205)))
        if spin and size and (spin[1] != '{x: 0, y: 0, z: 0, w: 1}' or size[1] != '{x: 1, y: 1, z: 1}'):
            print('   주의: 프리팹 루트에 변환이 있어 내보낸 회전·스케일을 그대로 넣을 수 없다', spin[1], size[1])


def fmt(v):
    return tuple(round(x, 2) for x in v)


# ---------------------------------------------------------------- 머티리얼과 메시

def linear(c):
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c) + (1,)


def material(mat_file):
    """Unity .mat의 텍스처나 색을 그대로 쓴다. _Color1~3이 있으면 RGB 마스크 셰이더로 본다."""
    key = 'U_' + Path(mat_file).stem
    if key in bpy.data.materials:
        return bpy.data.materials[key]
    text = open(mat_file, encoding='utf8').read()
    tex = {k: GUID[g] for k, g in re.findall(r'- (\w+):\n\s+m_Texture: \{fileID: -?\d+, guid: (\w+)', text) if g in GUID}
    colors = {k: tuple(map(float, v)) for k, *v in
              re.findall(r'- (_\w+): \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+)', text)}

    m = bpy.data.materials.new(key)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Roughness'].default_value = 1
    bsdf.inputs['Specular IOR Level'].default_value = 0
    bsdf.inputs['Base Color'].default_value = linear(colors.get('_BaseColor', (1, 1, 1)))
    image = tex.get('_BaseMap') or tex.get('_MainTex') or next(iter(tex.values()), None)
    if not image:
        return m

    t = nodes.new('ShaderNodeTexImage')
    t.image = bpy.data.images.load(image, check_existing=True)
    t.interpolation = 'Closest'
    out = t.outputs['Color']
    if all(f'_Color{i}' in colors for i in (1, 2, 3)):
        split = nodes.new('ShaderNodeSeparateColor')
        links.new(out, split.inputs[0])
        out = None
        for i in range(3):
            part = nodes.new('ShaderNodeVectorMath')
            part.operation = 'SCALE'
            part.inputs[0].default_value = linear(colors[f'_Color{i + 1}'])[:3]
            links.new(split.outputs[i], part.inputs['Scale'])
            if out:
                total = nodes.new('ShaderNodeVectorMath')
                links.new(out, total.inputs[0])
                links.new(part.outputs[0], total.inputs[1])
                part = total
            out = part.outputs[0]
    links.new(out, bsdf.inputs['Base Color'])
    return m


def slot_materials(name):
    """프리팹에 머티리얼이 적혀 있지 않은 모델은 FBX .meta의 슬롯 연결을 쓴다(캐릭터 팩)."""
    text = open(FBX[name][0] + '.meta', encoding='utf8').read()
    return {n: GUID[g] for n, g in re.findall(r'name: (.*)\n    second: \{fileID: \d+, guid: (\w+)', text) if g in GUID}


def load(name, mat_file=None):
    """프리팹과 같은 이름의 FBX를 한 번만 읽는다. mat_file을 주면 프리팹 머티리얼 대신 쓴다.

    머티리얼 슬롯이 여럿이면 mat_file에 슬롯 순서대로 경로 목록을 준다.
    """
    given = [mat_file] if isinstance(mat_file, (str, Path)) else list(mat_file or [])
    key = 'P_' + name + ''.join('@' + Path(m).stem for m in given)
    if key in bpy.data.meshes:
        return bpy.data.meshes[key]
    if name not in FBX:
        raise KeyError(f'{name}: 같은 이름의 FBX가 없다')
    before, before_mats = set(bpy.data.objects), set(bpy.data.materials)
    bpy.ops.wm.fbx_import(filepath=FBX[name][0])
    new = [o for o in bpy.data.objects if o not in before]
    parts = [o for o in new if o.type == 'MESH']
    if len(parts) != 1:
        raise ValueError(f'{name}: 메시가 {len(parts)}개다. 하나로 합친 에셋을 쓴다')
    me = parts[0].data.copy()
    me.transform(parts[0].matrix_world)
    me.name = key
    me.use_fake_user = True
    mats = given or prefab_materials(name)
    if not mats:
        named = slot_materials(name)
        mats = [named[re.sub(r'\.\d+$', '', m.name)] for m in me.materials]
    if len(mats) != max(len(me.materials), 1):
        raise ValueError(f'{name}: 슬롯 {len(me.materials)}개에 머티리얼 {[Path(m).stem for m in mats]}')
    faces = [p.material_index for p in me.polygons]
    me.materials.clear()
    for m in mats:
        me.materials.append(material(m))
    me.polygons.foreach_set('material_index', faces)
    me.shade_flat()
    source = parts[0].data
    for o in new:
        bpy.data.objects.remove(o)
    bpy.data.meshes.remove(source)
    for m in set(bpy.data.materials) - before_mats:
        if not m.users:
            bpy.data.materials.remove(m)
    return me


def clump(name, source, parts, mat_file=None):
    """작은 식물 여러 포기를 메시 하나로 합친다. parts는 scatter_parts()의 결과나 같은 형식의 목록이다."""
    key = 'P_' + name
    if key in bpy.data.meshes:
        raise ValueError(f'{name}: 이미 있다. 다른 이름을 쓴다')
    src = load(source, mat_file)
    bm = bmesh.new()
    for p in parts:
        t = src.copy()
        x, y, z = p['position']
        # 메시 로컬은 (-x, z, -y)로 대응한다(to_blender 설명 참고).
        t.transform(Matrix.Translation((-x, -z, y)) @ Matrix.Rotation(-math.radians(p['rotationY']), 4, 'Z')
                    @ Matrix.Scale(p['scale'], 4))
        bm.from_mesh(t)
        bpy.data.meshes.remove(t)
    me = bpy.data.meshes.new(key)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(src.materials[0])
    me.use_fake_user = True
    me['clump'] = json.dumps(dict(source=rel(prefab_path(source)), material=rel(mat_file or prefab_materials(source)[0]),
                                  parts=parts))
    return name


def scatter_parts(count, spread, scale_min, scale_max, seed):
    rnd = random.Random(seed)
    out = []
    for _ in range(count):
        a, r = rnd.uniform(0, math.tau), spread * math.sqrt(rnd.random())
        out.append(dict(position=[round(r * math.cos(a), 4), 0, round(r * math.sin(a), 4)],
                        rotationY=round(rnd.uniform(0, 360), 2), scale=round(rnd.uniform(scale_min, scale_max), 3)))
    return out


def rel(path):
    return Path(path).resolve().relative_to(REPO).as_posix()


def tris(me):
    return sum(len(p.vertices) - 2 for p in me.polygons)


def contact_sheet(path, *names, columns=8):
    """후보 에셋을 이름과 함께 한 장에 그린다. 이름만으로는 모양과 색을 알 수 없다."""
    game = bpy.context.window.scene
    sc = bpy.data.scenes.new('SHEET')
    bpy.context.window.scene = sc
    sc.world = bpy.data.worlds.new('SHEET')
    sc.view_settings.view_transform = 'Standard'
    for i, n in enumerate(names):
        me = load(n)
        lo, hi = unity_bounds(me)
        s, x, z = 1.7 / max(hi - lo), i % columns * 2.2, -(i // columns) * 3
        mid = (lo + hi) / 2 * s
        o = bpy.data.objects.new(n, me)
        o.scale, o.rotation_euler = (s, s, s), (0, 0, math.pi)
        o.location = to_blender(x - mid.x, -lo.y * s, z - mid.z)
        text = bpy.data.curves.new(n, 'FONT')
        text.body, text.size, text.align_x = f'{n}\n{hi.x - lo.x:.1f} x {hi.y - lo.y:.1f} x {hi.z - lo.z:.1f}', .16, 'CENTER'
        label = bpy.data.objects.new('label', text)
        label.location = to_blender(x, .02, z - 1.15)
        sc.collection.objects.link(o)
        sc.collection.objects.link(label)
    sun = bpy.data.objects.new('SheetSun', bpy.data.lights.new('SheetSun', 'SUN'))
    sun.data.energy, sun.rotation_euler = 3, (math.radians(40), 0, math.radians(35))
    cam = bpy.data.objects.new('SheetCamera', bpy.data.cameras.new('SheetCamera'))
    rows, tilt = math.ceil(len(names) / columns), math.radians(35)
    cam.data.type, cam.data.ortho_scale, cam.data.sensor_fit = 'ORTHO', columns * 2.2, 'HORIZONTAL'
    middle = to_blender((columns - 1) * 1.1, .4, -(rows - 1) * 1.5 - .3)
    cam.location, cam.rotation_euler = middle + Vector((0, -math.sin(tilt), math.cos(tilt))) * 60, (tilt, 0, 0)
    sc.collection.objects.link(sun)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = 1800, int(1800 * (rows * 3 * math.cos(tilt) + 1.2) / (columns * 2.2))
    sc.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    bpy.context.window.scene = game
    for o in list(sc.objects):
        bpy.data.objects.remove(o)
    bpy.data.scenes.remove(sc)


# ---------------------------------------------------------------- 좌표와 배치

def to_blender(x, y, z):
    """Unity 월드 (x, y, z) = Blender (x, z, y).

    FBX 메시 로컬은 Unity (-x, z, -y) = Blender (x, y, z)라서 오브젝트 회전에 180도가 더 붙는다:
    yaw = 180 - (Blender Z 회전). 프리팹 콜라이더 좌표와 비교해 확인한 규칙이다.
    """
    return Vector((x, z, y))


def unity_bounds(me):
    """프리팹을 회전 없이 놓았을 때의 Unity 기준 범위"""
    pts = [(-v.co.x, v.co.z, -v.co.y) for v in me.vertices]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])


def collection(name, parent=None):
    c = bpy.data.collections.get(name)
    if not c:
        c = bpy.data.collections.new(name)
        (parent or bpy.context.scene.collection).children.link(c)
    return c


def put(name, x, z, yaw=0, scale=1, y=0, group='Border', soft=False, collider=None, shadow=None,
        centered=False, mat_file=None):
    """환경 오브젝트 하나를 놓는다.

    soft: 해골이 밟고 지나가고 시야를 막지 않는 낮은 소품. 콜라이더와 그림자의 기본값도 끈다.
    centered: x, z를 피벗이 아니라 조각의 가운데로 본다. 피벗이 모서리에 있는 지형 조각에 쓴다.
    mat_file: 프리팹 기본 머티리얼을 바꿀 때 .mat 경로를 준다.
    """
    sx, sy, sz = scale if isinstance(scale, (tuple, list)) else (scale,) * 3
    if min(sx, sy, sz) <= 0:
        raise ValueError('음수 스케일은 쓰지 않는다. 좌우 반전은 위치와 yaw로 한다')
    me = bpy.data.meshes.get('P_' + name)
    is_clump = me is not None and 'clump' in me
    if not is_clump:
        me = load(name, mat_file)
    if centered:
        lo, hi = unity_bounds(me)
        cx, cz, a = (lo.x + hi.x) / 2 * sx, (lo.z + hi.z) / 2 * sz, math.radians(yaw)
        x -= cx * math.cos(a) + cz * math.sin(a)
        z -= -cx * math.sin(a) + cz * math.cos(a)

    o = bpy.data.objects.new(name, me)
    o.location = to_blender(x, y, z)
    o.rotation_euler = (0, 0, math.radians(180 - yaw))
    o.scale = (sx, sz, sy)
    o['asset'], o['soft'] = name, soft
    o['collider'] = (not soft) if collider is None else collider
    o['shadow'] = (not soft) if shadow is None else shadow
    if not is_clump:
        o['prefab'] = rel(prefab_path(name))
        if mat_file:
            o['material'] = rel(mat_file)
    o.visible_shadow = o['shadow']
    collection(group, collection('ENV')).objects.link(o)
    return o


def actor(name, x, z, yaw=0, y=None, label=None, mat_file=None):
    """미리보기 캐릭터. y를 생략하면 바닥이나 절벽 표면에 세운다. 내보내기의 환경 목록에는 들어가지 않는다."""
    o = bpy.data.objects.new(label or name, load(name, mat_file))
    o.location = to_blender(x, surface(x, z) if y is None else y, z)
    o.rotation_euler = (0, 0, math.radians(180 - yaw))
    o['asset'] = name
    collection('ACTORS').objects.link(o)
    return o


def camera(position, pitch, fov, sun=(-.32, -.77, .56)):
    """position, pitch, fov는 GameScene의 Main Camera 값. sun은 Directional Light가 향하는 방향이다."""
    for n in ('GameCamera', 'Sun'):
        if n in bpy.data.objects:
            bpy.data.objects.remove(bpy.data.objects[n])
    sc, rig = bpy.context.scene, collection('RIG')
    cam = bpy.data.objects.new('GameCamera', bpy.data.cameras.new('GameCamera'))
    cam.data.sensor_fit = 'VERTICAL'
    cam.data.angle = math.radians(fov)
    cam.data.clip_end = 1000
    cam.location = to_blender(*position)
    cam.rotation_euler = (math.radians(90 - pitch), 0, 0)
    cam['unity'] = json.dumps(dict(position=list(position), rotationX=pitch, verticalFov=fov))
    rig.objects.link(cam)
    sc.camera = cam

    light = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN'))
    light.data.energy, light.data.angle, light.data.color = 2.7, .01, (1, .95, .84)
    light.rotation_euler = to_blender(*sun).to_track_quat('-Z', 'Y').to_euler()
    rig.objects.link(light)
    sc.world = sc.world or bpy.data.worlds.new('World')
    sc.world.use_nodes = True
    bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value, bg.inputs[1].default_value = (.55, .68, .85, 1), .55
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = 1920, 1080
    bpy.context.view_layer.update()


# ---------------------------------------------------------------- 검증

class scenery_only:
    """캐릭터를 잠시 숨기고 광선 검사를 한다."""

    def __enter__(self):
        collection('ACTORS').hide_viewport = True
        bpy.context.view_layer.update()
        self.graph = bpy.context.evaluated_depsgraph_get()
        return self

    def __exit__(self, *_):
        collection('ACTORS').hide_viewport = False
        bpy.context.view_layer.update()

    def hit(self, start, end, skip_soft=True):
        """start에서 end 사이에서 처음 맞은 것. soft 소품은 통과한다."""
        d = end - start
        left, unit = d.length - .05, d.normalized()
        while left > 0:
            ok, at, _, _, o, _ = bpy.context.scene.ray_cast(self.graph, start, unit, distance=left)
            if not ok:
                return None
            if not (skip_soft and o.get('soft')):
                return o.name, at
            left -= (at - start).length + .01
            start = at + unit * .01
        return None


def surface(x, z):
    with scenery_only() as s:
        h = s.hit(to_blender(x, 100, z), to_blender(x, -100, z), skip_soft=False)
    return h[1].z if h else 0


def screen(x, y, z):
    """화면 좌표. (0, 0)은 왼쪽 아래, (1, 1)은 오른쪽 위"""
    p = world_to_camera_view(bpy.context.scene, bpy.data.objects['GameCamera'], to_blender(x, y, z))
    return p.x, p.y


def stand(s, x, z, height, frame):
    """(x, z)에 키가 height인 몸이 서면 생기는 문제. 문제가 없으면 None"""
    left, bottom, right, top = frame
    for y in (0, height):
        u, v = screen(x, y, z)
        if not (left <= u <= right and bottom <= v <= top):
            return '화면이나 HUD 밖'
    ground = s.hit(to_blender(x, 100, z), to_blender(x, -100, z))
    if ground and ground[1].z > .3:
        return '장애물 위: ' + ground[0]
    eye = bpy.data.objects['GameCamera'].matrix_world.translation
    for k in (.15, .5, .9):
        h = s.hit(eye, to_blender(x, height * k, z))
        if h:
            return '가림: ' + h[0]
    return None


def check_clusters(centers, radius, height, frame):
    """군집 원 전체를 0.5m 간격으로 검사한다. 배치한 해골만 보면 배회할 때 가려지는 곳을 놓친다.

    frame은 HUD를 뺀 안전 영역 (left, bottom, right, top)이다. 빈 dict면 통과.
    """
    out, n = {}, int(radius / .5)
    with scenery_only() as s:
        for k, (cx, cz) in enumerate(centers, 1):
            why = Counter()
            for i in range(-n, n + 1):
                for j in range(-n, n + 1):
                    if (i * i + j * j) * .25 <= radius * radius:
                        why[stand(s, cx + i * .5, cz + j * .5, height, frame)] += 1
            del why[None]
            if why:
                out[k] = dict(why)
    gap = min((math.dist(a, b) for i, a in enumerate(centers) for b in centers[:i]), default=0)
    print('군집', len(centers), '중심 간 최소 거리', round(gap, 2), '문제', out)
    return out


def find_centers(count, radius, height, frame, area, seed=1):
    """area(x 최소, z 최소, x 최대, z 최대) 안에서 원 전체가 안전한 중심을 서로 멀리 떨어뜨려 고른다."""
    x0, z0, x1, z1 = area
    with scenery_only() as s:
        ok = {(i, j) for i in range(math.ceil(x0 * 2), int(x1 * 2) + 1) for j in range(math.ceil(z0 * 2), int(z1 * 2) + 1)
              if not stand(s, i / 2, j / 2, height, frame)}
    n = int(radius * 2)
    disc = [(a, b) for a in range(-n, n + 1) for b in range(-n, n + 1) if a * a + b * b <= 4 * radius * radius]
    free = [(i / 2, j / 2) for i, j in sorted(ok) if all((i + a, j + b) in ok for a, b in disc)]
    if len(free) < count:
        raise ValueError(f'원 전체가 안전한 중심이 {len(free)}곳뿐이다. 장애물이나 카메라를 조정한다')
    rnd, best = random.Random(seed), (0, None)
    for _ in range(12):
        c = [rnd.choice(free)]
        while len(c) < count:
            c.append(max(free, key=lambda p: min(math.dist(p, q) for q in c)))
        for _ in range(4):
            for k in range(count):
                rest = c[:k] + c[k + 1:]
                c[k] = max(free, key=lambda p: min((math.dist(p, q) for q in rest), default=0))
        gap = min((math.dist(a, b) for i, a in enumerate(c) for b in c[:i]), default=0)
        best = max(best, (gap, c), key=lambda t: t[0])
    print('중심 간 최소 거리', round(best[0], 2), '후보', len(free))
    return best[1]


def fill_clusters(name, centers, radius, total, gap, seed=1, mat_file=None):
    """해골을 군집에 고르게 나눠 세운다. 자리가 모자라면 개수를 줄이지 않고 오류를 낸다."""
    rnd, placed = random.Random(seed), []
    for k, (cx, cz) in enumerate(centers):
        want = total // len(centers) + (k < total % len(centers))
        for _ in range(want):
            for _ in range(4000):
                a, r = rnd.uniform(0, math.tau), radius * math.sqrt(rnd.random())
                p = (cx + r * math.cos(a), cz + r * math.sin(a))
                if all(math.dist(p, q[:2]) >= gap for q in placed):
                    break
            else:
                raise ValueError(f'군집 {k + 1}에 {want}마리가 들어가지 않는다. gap을 줄이거나 반경을 키운다')
            placed.append((*p, k))
    with scenery_only() as s:
        spots = [(x, z, k, s.hit(to_blender(x, 100, z), to_blender(x, -100, z), skip_soft=False)) for x, z, k in placed]
    for i, (x, z, k, h) in enumerate(spots):
        o = actor(name, x, z, rnd.uniform(0, 360), h[1].z if h else 0, f'Monster_{i + 1:03d}', mat_file)
        o['cluster'] = k + 1


def hidden_ratio(x, z, height, radius, y=0):
    """(x, y, z)에 선 원기둥 몸이 환경에 가려지는 비율과 화면 세로 범위. 보스 영역 모서리나 마법사 자리에 쓴다."""
    eye, total, hidden = bpy.data.objects['GameCamera'].matrix_world.translation, 0, Counter()
    with scenery_only() as s:
        for k in range(9):
            for a in range(8):
                for r in (0, radius / 2, radius):
                    p = to_blender(x + r * math.cos(a * math.pi / 4), y + .1 + k * (height - .1) / 8,
                                   z + r * math.sin(a * math.pi / 4))
                    h = s.hit(eye, p)
                    total += 1
                    if h:
                        hidden[h[0]] += 1
    return round(sum(hidden.values()) / total, 3), (round(screen(x, y, z)[1], 3), round(screen(x, y + height, z)[1], 3)), dict(hidden)


def budget():
    env = list(collection('ENV').all_objects)
    print('오브젝트', len(env), '고유 메시', len({o.data.name for o in env}),
          '머티리얼', sorted({m.name for o in env for m in o.data.materials}),
          '삼각형', sum(tris(o.data) for o in env), '콜라이더', sum(bool(o['collider']) for o in env))
    print('캐릭터 1개당 삼각형', {o['asset']: tris(o.data) for o in collection('ACTORS').objects})


# ---------------------------------------------------------------- 결과물

def render(path, actors=True):
    c = collection('ACTORS')
    c.hide_render = not actors
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    c.hide_render = False


def render_plan(path, centers, radius, width=90, center=(0, 5)):
    """위에서 본 배치도. 빨간 원은 군집이다."""
    sc, guides = bpy.context.scene, collection('GUIDES')
    for o in list(guides.objects):
        bpy.data.objects.remove(o)
    red = bpy.data.materials.get('Guide') or bpy.data.materials.new('Guide')
    red.use_nodes = True
    bsdf = next(n for n in red.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Emission Color'].default_value, bsdf.inputs['Emission Strength'].default_value = (1, .02, .01, 1), 1
    for cx, cz in centers:
        cu = bpy.data.curves.new('Cluster', 'CURVE')
        cu.dimensions, cu.bevel_depth = '3D', .13
        cu.materials.append(red)
        line = cu.splines.new('POLY')
        line.points.add(31)
        line.use_cyclic_u = True
        for i, p in enumerate(line.points):
            a = math.tau * i / 32
            p.co = (*to_blender(cx + radius * math.cos(a), 30, cz + radius * math.sin(a)), 1)
        o = bpy.data.objects.new('Cluster', cu)
        o.visible_shadow = False
        guides.objects.link(o)
    top = bpy.data.objects.new('PlanCamera', bpy.data.cameras.new('PlanCamera'))
    top.data.type, top.data.ortho_scale, top.data.clip_end = 'ORTHO', width, 1000
    top.location = to_blender(center[0], 150, center[1])
    guides.objects.link(top)
    guides.hide_render = False
    game, sc.camera = sc.camera, top
    render(path)
    sc.camera, guides.hide_render = game, True


def export(path, centers, radius, player, extra=None):
    """layout.json을 쓴다. 항목마다 Unity 변환식으로 정점을 다시 계산해 Blender 위치와 비교한다."""
    bpy.context.view_layer.update()
    items, assets, clumps, worst = [], {}, {}, 0
    for group in collection('ENV').children:
        for o in sorted(group.objects, key=lambda o: o.name):
            if abs(o.rotation_euler.x) > 1e-4 or abs(o.rotation_euler.y) > 1e-4 or min(o.scale) <= 0:
                raise ValueError(f'{o.name}: 기울기나 음수 스케일은 내보내지 않는다')
            yaw, a = (180 - math.degrees(o.rotation_euler.z)) % 360, math.pi - o.rotation_euler.z
            pos, sc = (o.location.x, o.location.z, o.location.y), (o.scale.x, o.scale.z, o.scale.y)
            lo, hi = [math.inf] * 3, [-math.inf] * 3
            for v in o.data.vertices:
                u = (-v.co.x * sc[0], v.co.z * sc[1], -v.co.y * sc[2])
                w = (math.cos(a) * u[0] + math.sin(a) * u[2] + pos[0], u[1] + pos[1],
                     -math.sin(a) * u[0] + math.cos(a) * u[2] + pos[2])
                worst = max(worst, (to_blender(*w) - o.matrix_world @ v.co).length)
                lo, hi = [min(p, q) for p, q in zip(lo, w)], [max(p, q) for p, q in zip(hi, w)]
            name = o['asset']
            items.append(dict(group=group.name, name=o.name, asset=name, position=rounded(pos), rotationY=round(yaw, 3),
                              scale=rounded(sc), collider=bool(o['collider']), castShadow=bool(o['shadow']),
                              boundsCenter=rounded((p + q) / 2 for p, q in zip(lo, hi)),
                              boundsSize=rounded(q - p for p, q in zip(lo, hi))))
            if 'clump' in o.data:
                clumps[name] = json.loads(o.data['clump'])
            else:
                spec = dict(prefab=o['prefab'], **({'material': o['material']} if 'material' in o else {}))
                if assets.setdefault(name, spec) != spec:
                    raise ValueError(f'{name}: 한 에셋에 머티리얼을 두 가지로 쓰면 내보낼 수 없다')
    if worst > .001:
        raise ValueError(f'좌표 변환 오차 {worst}')

    monsters = [[] for _ in centers]
    for o in collection('ACTORS').objects:
        if 'cluster' in o:
            monsters[o['cluster'] - 1].append(rounded((o.location.x, o.location.y, (180 - math.degrees(o.rotation_euler.z)) % 360), 2))
    # 군집 안에서 앞에서부터 몇 개만 써도 고르게 퍼지도록, 이미 고른 자리에서 먼 순서로 놓는다.
    for k, spots in enumerate(monsters):
        order = []
        while spots:
            far = max(spots, key=lambda p: min((math.dist(p[:2], q[:2]) for q in order), default=0))
            spots.remove(far)
            order.append(far)
        monsters[k] = order

    data = dict(space='Unity 월드 좌표(m). 회전은 Y축(도). 변환이 끝난 값이므로 그대로 넣는다.',
                camera=json.loads(bpy.data.objects['GameCamera']['unity']), player=player, **(extra or {}),
                clusters=[dict(center=[x, 0, z], radius=radius, monsters_x_z_yaw=m) for (x, z), m in zip(centers, monsters)],
                assets=assets, clumps=clumps, items=items)
    rows = []
    for k, v in data.items():
        if isinstance(v, list):
            text = '[\n' + ',\n'.join('  ' + json.dumps(x) for x in v) + '\n]'
        elif k in ('assets', 'clumps'):
            text = '{\n' + ',\n'.join(f'  {json.dumps(a)}: {json.dumps(b)}' for a, b in v.items()) + '\n}'
        else:
            text = json.dumps(v, ensure_ascii=False)
        rows.append(f'{json.dumps(k)}: {text}')
    text = '{\n' + ',\n'.join(rows) + '\n}\n'
    json.loads(text)
    Path(path).write_text(text, encoding='utf8', newline='\n')
    print('내보냄', len(items), dict(Counter(i['group'] for i in items)), '변환 오차', worst)


def rounded(values, digits=4):
    return [round(float(v), digits) for v in values]


def save(path):
    """텍스처를 파일 안에 넣어 저장한다. 다른 폴더나 PC에서 열어도 색이 유지된다."""
    for image in list(bpy.data.images):
        if image.source == 'FILE' and not image.packed_file:
            if os.path.exists(bpy.path.abspath(image.filepath)):
                image.pack()
            else:
                bpy.data.images.remove(image)
    bpy.ops.wm.save_as_mainfile(filepath=str(path))
