from pathlib import Path
import shutil,json,hashlib
r=Path(__file__).resolve().parents[1];c=r/'Builds/ElevatorSelectorProject';b=r/'Builds/MetalFactoryBefore'
b.mkdir(exist_ok=True);assert not (b/'manifest.json').exists()
paths=[Path('Assets/_Project/Scenes/Zones/'+n+'.unity') for n in ['Z09_Piso4Aulas','Z10_Piso5Aulas']]
manifest={str(p):hashlib.sha256((r/p).read_bytes()).hexdigest() for p in paths}
(b/'manifest.json').write_text(json.dumps(manifest,indent=2))
for p in paths:
    dest=b/p;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/p,dest);shutil.copy2(r/p,c/p)
for folder in ['Scripts','Tests','Art/Levels/Piso_4_Aulas/Taller_Mecanica_Electronica/Puerta_metalica','Art/Items/USB_flash']:
    shutil.copytree(r/'Assets/_Project'/folder,c/'Assets/_Project'/folder,dirs_exist_ok=True)
print('Metal factory validation copy prepared and scenes backed up.')
