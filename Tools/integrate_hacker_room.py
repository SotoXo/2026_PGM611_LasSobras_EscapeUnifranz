"""Merge only the authored hacker classroom into the independent third-floor map."""
from pathlib import Path
import struct, zlib, zipfile, importlib.util
from organize_art_catalog import replace
from create_piso2_editable import png_rgba

ROOT = Path(__file__).resolve().parents[1]
FLOOR = ROOT / 'Assets/_Project/Art/Levels/Piso_3_Aulas'
SOURCE = FLOOR / 'Hacker_muro_y_ojo_animados'
BACKUP = ROOT / 'Builds/HackerRoomBefore'

def png(width, height, rgba):
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    raw = b''.join(b'\0' + rgba[y*width*4:(y+1)*width*4] for y in range(height))
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')

def write(path, data):
    if path.exists(): replace(path, data)
    else: path.write_bytes(data)

def merge(original, incoming):
    result = bytearray(original)
    for y in range(222, 508):
        start, end = (y*1248+974)*4, (y*1248+1178)*4
        result[start:end] = incoming[start:end]
    return bytes(result)

def main():
    BACKUP.mkdir(parents=True, exist_ok=True)
    if (BACKUP/'before.zip').exists(): raise SystemExit('Room integration already applied; use the editor rebuild for scene updates.')
    scene = ROOT/'Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity'
    with zipfile.ZipFile(BACKUP/'before.zip', 'w', zipfile.ZIP_DEFLATED, compresslevel=1) as archive:
        for path in (FLOOR/'Mapa').rglob('*'):
            if path.is_file(): archive.write(path, path.relative_to(ROOT))
        for path in [scene, FLOOR/'Piso_3_editable.ase']: archive.write(path, path.relative_to(ROOT))
    (BACKUP/scene.name).write_bytes(scene.read_bytes())
    data = (SOURCE/'Piso_3_hacker_corregido.aseprite').read_bytes()
    assert struct.unpack_from('<HH', data, 8) == (1248, 736)
    size, magic, count = struct.unpack_from('<IHH', data, 128)
    layers, cels, offset = [], {}, 144
    for _ in range(count):
        length, kind = struct.unpack_from('<IH', data, offset); payload = data[offset+6:offset+length]
        if kind == 0x2004:
            n = struct.unpack_from('<H', payload, 16)[0]; layers.append(payload[18:18+n].decode())
        elif kind == 0x2005:
            index, x, y, opacity, mode, z = struct.unpack_from('<HhhBHh', payload)
            width, height = struct.unpack_from('<HH', payload, 16)
            assert (x,y,opacity,mode,width,height) == (0,0,255,2,1248,736)
            cels[index] = zlib.decompress(payload[20:])
        offset += length
    assert layers == ['Piso','Muros','Objetos','Decoracion']
    originals = {}
    for index, name in enumerate(['piso.png','muros.png','objetos.png','decoracion.png']):
        path = FLOOR/'Mapa'/name; width,height,original = png_rgba(path)
        assert (width,height) == (1248,736); originals[name] = original
        write(path, png(width,height,merge(original,cels[index])))
    _,_,broken = png_rgba(SOURCE/'muros_despues.png')
    write(FLOOR/'Mapa/muros_rotos.png', png(1248,736,merge(originals['muros.png'],broken)))
    spec = importlib.util.spec_from_file_location('floors', ROOT/'Tools/organize_art_floors.py')
    module = importlib.util.module_from_spec(spec); spec.loader.exec_module(module); module.create_editables([3])
    print('Hacker classroom merged; map pixels outside x974..1177/y222..507 preserved.')

if __name__ == '__main__': main()
