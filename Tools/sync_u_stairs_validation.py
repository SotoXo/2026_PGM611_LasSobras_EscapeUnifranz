from pathlib import Path
import shutil, hashlib, json
root=Path(__file__).resolve().parents[1]
clone=root/'Builds/ElevatorSelectorProject'
backup=root/'Builds/UStairsBefore'
backup.mkdir(parents=True,exist_ok=True)
scenes=[Path(f'Assets/_Project/Scenes/Zones/Z{f+5:02d}_Piso{f}Aulas.unity') for f in [3,4,5]]
manifest={str(p):hashlib.sha256((root/p).read_bytes()).hexdigest() for p in scenes}
assert not (backup/'manifest.json').exists(), 'Do not overwrite the initial stair backup.'
(backup/'manifest.json').write_text(json.dumps(manifest,indent=2))
for p in scenes:
    shutil.copy2(root/p,backup/p.name)
    shutil.copy2(root/p,clone/p)
# Synchronize all scripts, including their GUIDs, to the already warmed validation project.
for folder in ['Scripts','Tests']:
    shutil.copytree(root/'Assets/_Project'/folder,clone/'Assets/_Project'/folder,dirs_exist_ok=True)
art=Path('Assets/_Project/Art/Levels/Escalera_U')
shutil.copytree(root/art,clone/art,dirs_exist_ok=True)
if (root/(str(art)+'.meta')).exists():shutil.copy2(root/(str(art)+'.meta'),clone/(str(art)+'.meta'))
print('Backed up three scenes and prepared isolated stair validation project.')
