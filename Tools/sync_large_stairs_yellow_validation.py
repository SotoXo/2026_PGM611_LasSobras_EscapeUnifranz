from pathlib import Path
import shutil,hashlib,json
root=Path(__file__).resolve().parents[1];clone=root/'Builds/ElevatorSelectorProject';backup=root/'Builds/LargeStairsYellowBefore'
backup.mkdir(parents=True,exist_ok=True);assert not (backup/'manifest.json').exists(),'Preserve initial backup.'
files=[Path(f'Assets/_Project/Scenes/Zones/Z{f+5:02d}_Piso{f}Aulas.unity') for f in [3,4,5]]
art=Path('Assets/_Project/Art/Characters/Enemies/MiniAutos/Auto_robot_amarillo');files.append(art/'Generated/AutoAmarillo.asset')
manifest={str(p):hashlib.sha256((root/p).read_bytes()).hexdigest() for p in files};(backup/'manifest.json').write_text(json.dumps(manifest,indent=2))
for p in files:
    target=backup/p;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(root/p,target);shutil.copy2(root/p,clone/p)
for folder in ['Scripts','Tests']:
    for p in (root/'Assets/_Project'/folder).rglob('*.cs'):
        rel=p.relative_to(root);old=clone/rel
        if old.exists() and old.read_bytes()!=p.read_bytes():
            target=backup/'OriginalCode'/rel;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(old,target)
    shutil.copytree(root/'Assets/_Project'/folder,clone/'Assets/_Project'/folder,dirs_exist_ok=True)
print('Prepared original-scale first flight and yellow car explosions; scenes and art data backed up.')
