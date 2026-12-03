from pathlib import Path
import shutil,hashlib,json
root=Path(__file__).resolve().parents[1];clone=root/'Builds/ElevatorSelectorProject';backup=root/'Builds/DeathWorkshopBefore'
backup.mkdir(parents=True,exist_ok=True);assert not (backup/'manifest.json').exists(),'Preserve initial backup.'
p=Path('Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity')
(backup/'manifest.json').write_text(json.dumps({str(p):hashlib.sha256((root/p).read_bytes()).hexdigest()},indent=2))
target=backup/p;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(root/p,target);shutil.copy2(root/p,clone/p)
for folder in ['Scripts','Tests']:
    for p in (root/'Assets/_Project'/folder).rglob('*.cs'):
        rel=p.relative_to(root);old=clone/rel
        if old.exists() and old.read_bytes()!=p.read_bytes():
            target=backup/'OriginalCode'/rel;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(old,target)
    shutil.copytree(root/'Assets/_Project'/folder,clone/'Assets/_Project'/folder,dirs_exist_ok=True)
print('Backed up floor4 and changed code; death delay and workshop production ready.')
