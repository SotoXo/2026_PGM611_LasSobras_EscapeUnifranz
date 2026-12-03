from pathlib import Path
import re
root=Path(__file__).resolve().parents[1]
clone=root/'Builds/ElevatorSelectorProject'
art=root/'Assets/_Project/Art/Levels/Escalera_U'
metas=list(art.rglob('*.meta'))+[root/'Assets/_Project/Scripts/World/UStairway.cs.meta',root/'Assets/_Project/Scripts/Core/SceneFlowController.Stairs.cs.meta']
# SpriteRenderer's default material is supplied by the installed URP package.
metas+=list((root/'Library/PackageCache').glob('com.unity.render-pipelines.universal@*/Runtime/Materials/Sprite-Lit-Default.mat.meta'))
guids={re.search(r'^guid: ([0-9a-f]{32})',p.read_text(),re.M).group(1) for p in metas}
new=set()
for floor in [3,4,5]:
    name=f'Z{floor+5:02d}_Piso{floor}Aulas.unity'
    scene=root/'Assets/_Project/Scenes/Zones'/name
    before=root/'Builds/UStairsBefore'/name
    refs=lambda p:set(re.findall(r'guid: ([0-9a-f]{32})',p.read_text()))
    new.update(refs(scene)-refs(before))
    assert scene.read_bytes()==(clone/'Assets/_Project/Scenes/Zones'/name).read_bytes()
missing=[g for g in new if g not in guids and not g.startswith('000000')]
assert not missing,missing
for p in ['Scripts/Core/SceneFlowController.cs','Scripts/Core/SceneFlowController.Elevator.cs','Scripts/Core/SceneFlowController.Stairs.cs','Scripts/World/UStairway.cs','Tests/EditMode/UStairwayTests.cs']:
    assert (root/'Assets/_Project'/p).read_bytes()==(clone/'Assets/_Project'/p).read_bytes()
print(f'Export verified: 3 scenes, matching runtime code, {len(new)} new GUID references resolved.')
