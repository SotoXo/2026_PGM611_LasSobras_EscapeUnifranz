from pathlib import Path
import shutil,hashlib,json
root=Path(__file__).resolve().parents[1];clone=root/'Builds/ElevatorSelectorProject';backup=root/'Builds/BombMineBefore'
backup.mkdir(parents=True,exist_ok=True);assert not (backup/'manifest.json').exists(),'Preserve initial backup.'
paths=[Path('Assets/_Project/'+p) for p in ['Scenes/Bootstrap/Bootstrap.unity','Scenes/Zones/Z08_Piso3Aulas.unity','Scenes/Zones/Z10_Piso5Aulas.unity','Art/Shared/Generated/Misiones/crafted_mine.asset','Art/Shared/Generated/Misiones/electronics_box.asset']]
manifest={str(p):hashlib.sha256((root/p).read_bytes()).hexdigest() for p in paths};(backup/'manifest.json').write_text(json.dumps(manifest,indent=2))
for p in paths:
    target=backup/p;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(root/p,target);shutil.copy2(root/p,clone/p)
for folder in ['Scripts','Tests']:
    for p in (root/'Assets/_Project'/folder).rglob('*.cs'):
        relative=p.relative_to(root);old=clone/relative
        if old.exists() and old.read_bytes()!=p.read_bytes():
            target=backup/'OriginalCode'/relative;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(old,target)
    shutil.copytree(root/'Assets/_Project'/folder,clone/'Assets/_Project'/folder,dirs_exist_ok=True)
print('Saved original scenes, item definitions and changed code; isolated validation ready.')
