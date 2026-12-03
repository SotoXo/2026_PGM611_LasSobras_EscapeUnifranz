"""GUID-preserving Art cleanup. Run --apply once; keeps a local rollback archive."""
from pathlib import Path
import collections
import ctypes
import hashlib
import json
import re
import shutil
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/_Project/Art'
BACKUP = ROOT / 'Builds/ArtCleanupBefore'
GUID = re.compile(r'^guid: ([a-f0-9]{32})$', re.M)
REF = re.compile(r'guid: ([a-f0-9]{32})')
GUIDS = {}
TEXT = {'.cs', '.py', '.json', '.txt', '.md', '.unity', '.prefab', '.asset',
        '.mat', '.controller', '.overridecontroller', '.anim', '.meta'}
MOVES = [
    ('ajustes_assets/caja', 'Items/Electronica/Caja'),
    ('ajustes_assets/camara', 'Environment/Seguridad/Camaras'),
    ('ajustes_assets/marco', 'UI/Objetivos/Marcos'),
    ('ajustes_assets/mina', 'Items/Minas'),
    ('ajustes_assets/persona_liberandose', 'Characters/NPCs/Rescate'),
    ('ajustes_assets/ui_terror_oxidada', 'UI/Marcos_Terror'),
    ('ajustes_assets/zorro', 'Characters/NPCs/Zorro'),
    ('ajustes_assets/Generated', 'Shared/Generated/Misiones'),
    ('Ataque_lata', 'Items/Latas/Efectos'),
    ('basurero', 'Environment/Props/Basureros'),
    ('Environment/Props/Basureros/6_latas', 'Environment/Props/Basureros/Con_Latas'),
    ('perdida_5_vidas', 'UI/HUD/Vidas'),
    ('Environment/expendedoras_grises_v2', 'Environment/Props/Expendedoras'),
    ('Puzzles/puzzle_circuito', 'Puzzles/Circuito'),
    ('Characters/Player/player_con_linterna', 'Characters/Player/Con_Linterna'),
    ('Characters/Enemies/Cangrejo/cangrejo_acciones', 'Characters/Enemies/Cangrejo/Acciones'),
    ('Characters/Enemies/Cangrejo/cangrejo_carrera_frente_espalda', 'Characters/Enemies/Cangrejo/Carrera_Frente_Espalda'),
    ('Characters/Enemies/Cangrejo/cangrejo_plateado', 'Characters/Enemies/Cangrejo/Base_Plateado'),
    ('Levels/Piso_3_Aulas/Mapa/cuarto_ruptura', 'Levels/Piso_3_Aulas/Mapa/Grietas_Suelo'),
    ('Levels/Piso_4_Aulas/Taller_mecanica_electronica_v4', 'Levels/Piso_4_Aulas/Taller_Mecanica_Electronica'),
    ('Levels/Piso_2_Aulas/Mapa/PisoActual.png', 'Levels/Piso_2_Aulas/Mapa/piso.png'),
    ('Levels/Piso_2_Aulas/Mapa/ObjetosActual.png', 'Levels/Piso_2_Aulas/Mapa/objetos.png'),
    ('Levels/Piso_2_Aulas/Mapa/murosActuall.png', 'Levels/Piso_2_Aulas/Mapa/muros.png'),
    ('Levels/Piso_2_Aulas/Mapa/PisoActual.asset', 'Levels/Piso_2_Aulas/Mapa/Piso.asset'),
    ('Levels/Piso_2_Aulas/Mapa/MapaCompletoActual.png', 'Levels/Piso_2_Aulas/Referencias/MapaCompleto_Anterior.png'),
    ('Levels/Piso_1_PlantaBaja/Mapa/mapa_suelo.png', 'Levels/Piso_1_PlantaBaja/Mapa/piso.png'),
    ('Levels/Piso_1_PlantaBaja/Mapa/mapa_muros.png', 'Levels/Piso_1_PlantaBaja/Mapa/muros.png'),
    ('Levels/Piso_1_PlantaBaja/Mapa/mapa_objetos.png', 'Levels/Piso_1_PlantaBaja/Mapa/objetos.png'),
    ('UI/GameOver/pantalla gameover.png', 'UI/GameOver/Fondo.png'),
    ('UI/GameOver/Cursor gameOver.png', 'UI/GameOver/Cursor.png'),
    ('UI/Victory/PantallaVictoria.png', 'UI/Victory/Fondo.png'),
    ('UI/Victory/CursorPantallaVictoria.png', 'UI/Victory/Cursor.png'),
    ('UI/Pause/menu_pausa_controles.png', 'UI/Pause/Controles.png'),
]

def safe(path):
    path = path.resolve()
    assert path.is_relative_to(ROOT), path
    return path

def replace(path, content):
    pending = path.with_name('.' + path.name + '.pending')
    pending.write_bytes(content)
    method = ctypes.windll.kernel32.ReplaceFileW
    method.argtypes = [ctypes.c_wchar_p] * 3 + [ctypes.c_uint, ctypes.c_void_p, ctypes.c_void_p]
    if not method(str(path), str(pending), None, 0, None, None):
        raise ctypes.WinError()

def read_text(path):
    try:
        return path.read_text(encoding='utf-8-sig')
    except (UnicodeDecodeError, OSError):
        return ''

def guid(path):
    if path.as_posix() in GUIDS:
        return GUIDS[path.as_posix()]
    meta = Path(str(path) + '.meta')
    match = GUID.search(read_text(meta)) if meta.exists() else None
    return match[1] if match else None

def references():
    refs = collections.defaultdict(set)
    args = ['rg', '--hidden', '--no-heading', '--line-number', 'guid: [a-f0-9]{32}', 'Assets']
    for extension in ['meta', 'unity', 'prefab', 'asset', 'mat', 'controller', 'overrideController', 'anim', 'cs']:
        args.extend(['-g', '*.' + extension])
    result = subprocess.run(args, cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace')
    if result.returncode not in (0, 1): raise RuntimeError(result.stderr)
    for line in result.stdout.splitlines():
        match = re.match(r'^(.*?):(\d+):(.*)$', line)
        if not match: continue
        relative, _, content = match.groups()
        path = ROOT / relative
        if path.suffix == '.meta' and GUID.match(content):
            GUIDS[Path(str(path)[:-5]).as_posix()] = GUID.match(content)[1]
            continue
        for value in REF.findall(content):
            refs[value].add(path.relative_to(ROOT).as_posix())
    return refs

def move_pair(source, target):
    safe(source); safe(target)
    if not source.exists():
        return False
    if target.exists():
        raise RuntimeError('Destination exists: ' + str(target))
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.move(str(source), str(target))
    meta = Path(str(source) + '.meta')
    if meta.exists():
        shutil.move(str(meta), str(target) + '.meta')
    return True

def main():
    BACKUP.mkdir(parents=True, exist_ok=True)
    if (BACKUP / 'manifest.json').exists():
        raise SystemExit('Cleanup already applied. See Builds/ArtCleanupBefore/manifest.json.')
    refs = references()
    inventory = {p.relative_to(ART).as_posix(): guid(p) for p in ART.rglob('*') if p.is_file() and p.suffix != '.meta'}
    archives = []
    retained = []
    pairs = [(n, target) for n, target in [
        ('Cursor gameOver.png', 'UI/GameOver/Cursor gameOver.png'),
        ('CursorPantallaVictoria.png', 'UI/Victory/CursorPantallaVictoria.png'),
        ('menu_pausa_controles.png', 'UI/Pause/menu_pausa_controles.png'),
        ('pantalla gameover.png', 'UI/GameOver/pantalla gameover.png'),
        ('PantallaVictoria.png', 'UI/Victory/PantallaVictoria.png'),
        ('Levels/Piso_2_Aulas/Mapa/Piso2_editable.ase', 'Levels/Piso_2_Aulas/Piso_2_editable.ase'),
        ('Levels/Piso_4_Aulas/Mapa/mapa_completo.png', 'Levels/Piso_4_Aulas/Mapa/MapaCompleto.png'),
        ('Levels/Piso_5_Aulas/Mapa/mapa_completo.png', 'Levels/Piso_5_Aulas/Mapa/MapaCompleto.png'),
    ]]
    for source, canonical in pairs:
        path, other = ART / source, ART / canonical
        if not path.exists() or not other.exists():
            continue
        if hashlib.sha256(path.read_bytes()).digest() != hashlib.sha256(other.read_bytes()).digest():
            retained.append({'path': source, 'reason': 'different content'}); continue
        uses = sorted(refs.get(guid(path), ()))
        if uses:
            retained.append({'path': source, 'reason': 'referenced GUID', 'uses': uses}); continue
        archives.append({'path': source, 'canonical': canonical, 'reason': 'unreferenced exact duplicate'})
    for name in ['ajustes_assets/camara/Piso_decoracion_4_capas_y_camaras.zip',
                 'Levels/Piso_4_Aulas/gude-2026-12-02.log']:
        path = ART / name
        if path.exists() and not refs.get(guid(path)):
            archives.append({'path': name, 'reason': 'delivery archive or tool log'})
    plan = {'moves': MOVES, 'archive': archives, 'retained': retained, 'inventory': inventory}
    (BACKUP / 'plan.json').write_text(json.dumps(plan, indent=2), encoding='utf-8')
    print('Planned moves:', len(MOVES), 'archived files:', len(archives), 'retained:', retained, flush=True)
    if '--apply' not in sys.argv:
        return
    # Complete rollback copy, including each importer and all generated subasset IDs.
    with zipfile.ZipFile(BACKUP / 'Art_before.zip', 'w', zipfile.ZIP_DEFLATED, compresslevel=1) as archive:
        for path in ART.rglob('*'):
            if path.is_file(): archive.write(path, path.relative_to(ROOT))
    for entry in archives:
        move_pair(ART / entry['path'], BACKUP / 'Archived' / entry['path'])
    applied = []
    for source, target in MOVES:
        if move_pair(ART / source, ART / target): applied.append((source, target))
    # Remove only the now-empty catch-all directory; retain its folder metadata in backup.
    legacy = ART / 'ajustes_assets'
    if legacy.exists() and not any(legacy.iterdir()):
        safe(legacy); legacy.rmdir()
        meta = Path(str(legacy) + '.meta')
        if meta.exists(): shutil.move(str(meta), str(BACKUP / 'ajustes_assets.meta'))
    changes = {}
    for base in [ROOT / 'Assets', ROOT / 'Tools']:
        for path in base.rglob('*'):
            if not path.is_file() or path.suffix.lower() not in TEXT or path.resolve() == Path(__file__).resolve() or path.suffix == '.meta': continue
            old = read_text(path)
            if not old: continue
            new = old
            for source, target in applied:
                if '/' in source:
                    new = new.replace(source, target).replace(source.replace('/', '\\'), target.replace('/', '\\'))
                else:
                    for prefix in ['Assets/_Project/Art/', 'Art/']:
                        new = new.replace(prefix + source + '/', prefix + target + '/')
            for source, target in [('PisoActual.png', 'piso.png'), ('ObjetosActual.png', 'objetos.png'), ('murosActuall.png', 'muros.png'),
                                   ('mapa_suelo', 'piso'), ('mapa_muros', 'muros'), ('mapa_objetos', 'objetos'),
                                   ('player_con_linterna/', 'Con_Linterna/'), ('cuarto_ruptura/', 'Grietas_Suelo/'),
                                   ('Taller_mecanica_electronica_v4/', 'Taller_Mecanica_Electronica/')]:
                new = new.replace(source, target)
            for source, target in [('GameOver/pantalla gameover.png', 'GameOver/Fondo.png'),
                                   ('GameOver/Cursor gameOver.png', 'GameOver/Cursor.png'),
                                   ('Victory/PantallaVictoria.png', 'Victory/Fondo.png'),
                                   ('Victory/CursorPantallaVictoria.png', 'Victory/Cursor.png'),
                                   ('Pause/menu_pausa_controles.png', 'Pause/Controles.png')]:
                new = new.replace(source, target)
            new = new.replace('MapaCompleto/objetos.png', 'Mapa/objetos.png')
            if new != old:
                backup = BACKUP / 'TextBefore' / path.relative_to(ROOT)
                backup.parent.mkdir(parents=True, exist_ok=True); shutil.copy2(path, backup)
                replace(path, new.encode('utf-8')); changes[path.relative_to(ROOT).as_posix()] = True
    plan['moves'] = applied; plan['updated_text'] = list(changes)
    (BACKUP / 'manifest.json').write_text(json.dumps(plan, indent=2), encoding='utf-8')
    print('Applied moves:', len(applied), 'updated text files:', len(changes), flush=True)

if __name__ == '__main__':
    main()
