"""One-time, GUID-preserving art migration with independent floor map copies."""
from pathlib import Path
import shutil, re, uuid, json, struct, zlib, importlib.util
ROOT=Path(__file__).resolve().parents[1]
LEVELS=ROOT/'Assets/_Project/Art/Levels'
ITEMS=ROOT/'Assets/_Project/Art/Items'
replacements=[]
def move(src,dst):
    src,dst=Path(src),Path(dst)
    assert src.resolve().is_relative_to(ROOT) and dst.resolve().is_relative_to(ROOT)
    if not src.exists():
        if dst.exists():replacements.append((src.relative_to(ROOT).as_posix(),dst.relative_to(ROOT).as_posix()))
        return
    assert not dst.exists(),dst
    dst.parent.mkdir(parents=True,exist_ok=True)
    replacements.append((src.relative_to(ROOT).as_posix(),dst.relative_to(ROOT).as_posix()))
    shutil.move(str(src),str(dst))
    meta=Path(str(src)+'.meta')
    if meta.exists():shutil.move(str(meta),str(dst)+'.meta')
def rewrite(path,mapping):
    text=path.read_text(encoding='utf-8-sig');updated=text
    for a,b in mapping.items():updated=updated.replace(a,b)
    if text!=updated:
        import ctypes
        pending=path.with_name('.'+path.name+'.pending');pending.write_text(updated,encoding='utf-8')
        replace=ctypes.windll.kernel32.ReplaceFileW;replace.argtypes=[ctypes.c_wchar_p]*3+[ctypes.c_uint,ctypes.c_void_p,ctypes.c_void_p]
        if not replace(str(path),str(pending),None,0,None,None):raise ctypes.WinError()
def main():
    for old,new in [('nivel1_planta_baja','Piso_1_PlantaBaja'),('nivel2_aulas','Piso_2_Aulas'),('nivel3_aulas','Piso_3_Aulas'),('nivel2_piso1_cocina_simulacion','Extras/Cocina_Simulacion'),('nivel3_tecnologia','Extras/Tecnologia'),('nivel4_aulas','Extras/Aulas_Anterior'),('LegacyCampaign','Extras/LegacyCampaign'),('animaciones','Compartido/Animaciones')]:move(LEVELS/old,LEVELS/new)
    for parent,old in [('Piso_1_PlantaBaja','MapaCompleto'),('Piso_2_Aulas','NuevoMapa'),('Piso_3_Aulas','tercer_piso')]:move(LEVELS/parent/old,LEVELS/parent/'Mapa')
    # Map assets receive fresh GUIDs on floors 4 and 5. References inside each copy
    # and in its scene are redirected together; this is more than a folder copy.
    src=LEVELS/'Piso_3_Aulas/Mapa';maps={}
    for floor in [4,5]:
        dest=LEVELS/f'Piso_{floor}_Aulas/Mapa';dest.mkdir(parents=True,exist_ok=True);mapping={}
        for f in src.iterdir():
            if not f.is_file() or f.suffix=='.meta' or f.name=='BasureroTemplate.prefab':continue
            if f.suffix not in ['.png','.asset']:continue
            shutil.copy2(f,dest/f.name)
            meta=Path(str(f)+'.meta')
            if meta.exists():
                text=meta.read_text();old=re.search(r'^guid: (\w+)',text,re.M)[1];new=re.search(r'^guid: (\w+)',(dest/meta.name).read_text(),re.M)[1] if (dest/meta.name).exists() else uuid.uuid4().hex;mapping[old]=new
                (dest/meta.name).write_text(text.replace(old,new))
        for f in dest.glob('*.asset'):rewrite(f,mapping)
        scene=ROOT/f'Assets/_Project/Scenes/Zones/Z{floor+5:02d}_Piso{floor}Aulas.unity';rewrite(scene,mapping);maps[str(floor)]=mapping
    # Item sources and runtime-generated resources are separated by object.
    for old,new in [('Bateria/bateria','Baterias/Actual'),('carnet','Carnet_Acceso'),('pc_virus_23x21','Computadoras/PC_Virus'),('Generated','Generados')]:move(ITEMS/old,ITEMS/new)
    for f in list(ITEMS.iterdir()):
        if not f.is_file() or f.suffix=='.meta':continue
        group=''
        if f.stem=='bateria':group='Baterias/Anterior'
        elif f.stem=='linterna':group='Linterna'
        elif f.stem.startswith('lata_'):group='Latas'
        elif f.stem=='llave':group='Llave_Anterior'
        elif f.stem in ['fusible','modulo_red','tarjeta_laboratorio','tarjeta_mantenimiento']:group='Electronica'
        if group:move(f,ITEMS/group/f.name)
    # Remove only the verified empty former Bateria wrapper, retaining its meta in
    # the backup; this is a nonrecursive removal under the workspace.
    empty=ITEMS/'Bateria'
    if empty.exists() and not any(empty.iterdir()):
        empty.rmdir();meta=Path(str(empty)+'.meta')
        if meta.exists():move(meta,ROOT/'Builds/organize-art-before/Bateria.folder.meta')
    for root in ['Assets/_Project/Scripts','Assets/_Project/Tests','Tools']:
        for p in (ROOT/root).rglob('*'):
            if p.suffix not in ['.cs','.py','.txt','.json','.cjs'] or p.name==Path(__file__).name:continue
            try:text=p.read_text(encoding='utf-8-sig')
            except UnicodeDecodeError:continue
            updated=text
            # Compose sequential moves so both old and already partially moved
            # absolute paths resolve to the final location.
            for a,b in replacements:updated=updated.replace(a,b)
            # Paths assembled from a folder name rather than the complete path.
            for a,b in [('nivel1_planta_baja','Piso_1_PlantaBaja'),('nivel2_aulas/NuevoMapa','Piso_2_Aulas/Mapa'),('nivel3_aulas/tercer_piso','Piso_3_Aulas/Mapa'),('nivel2_piso1_cocina_simulacion','Extras/Cocina_Simulacion'),('nivel3_tecnologia','Extras/Tecnologia'),('nivel4_aulas','Extras/Aulas_Anterior')]:updated=updated.replace(a,b)
            if updated!=text:p.write_text(updated,encoding='utf-8')
    create_editables()
    out=ROOT/'Builds/organize-art-before/migration.json';out.write_text(json.dumps({'moves':replacements,'floor_guids':maps},indent=2))
    print('Migración terminada:',len(replacements),'movimientos; mapas 4 y 5 independientes.')
def create_editables(floors=range(1,6)):
    spec=importlib.util.spec_from_file_location('ase_writer',ROOT/'Tools/create_piso2_editable.py');mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod)
    for floor in floors:
        folder=LEVELS/('Piso_1_PlantaBaja' if floor==1 else f'Piso_{floor}_Aulas');m=folder/'Mapa'
        names=['piso.png','muros.png','objetos.png'] if floor==1 else ['piso.png','muros.png','objetos.png'] if floor==2 else ['piso.png','muros.png','objetos.png']
        layers=list(zip(['piso','muros','objetos'] if floor==5 else ['Suelo','Muros','Objetos'],names))
        if floor==3:layers.append(('Decoracion','decoracion.png'))
        if floor==5:layers.append(('chatarra_puerta','chatarra_puerta.png'))
        chunks=[];originals=[]
        for i,(label,name) in enumerate(layers):
            width,height,rgba=mod.png_rgba(m/name);originals.append(rgba);label=label.encode()
            chunks.append(mod.chunk(0x2004,struct.pack('<6HB3xH',3,0,0,0,0,0,255,len(label))+label))
            chunks.append(mod.chunk(0x2005,struct.pack('<HhhBHh5xHH',i,0,0,255,2,0,width,height)+zlib.compress(rgba,9)))
        body=b''.join(chunks);frame=struct.pack('<IHHH2xI',16+len(body),0xF1FA,len(chunks),100,0)+body;header=bytearray(128)
        struct.pack_into('<I5HIH',header,0,128+len(frame),0xA5E0,1,width,height,32,1,100);struct.pack_into('<HBB',header,32,256,1,1)
        data=bytes(header)+frame;(folder/f'Piso_{floor}_editable.ase').write_bytes(data)
        offset=144;recovered=[]
        while offset<len(data):
            size,kind=struct.unpack_from('<IH',data,offset)
            if kind==0x2005:recovered.append(zlib.decompress(data[offset+26:offset+size]))
            offset+=size
        assert recovered==originals
        (folder/'LEEME.txt').write_text(f'PISO {floor}\nAbre Piso_{floor}_editable.ase en LibreSprite. Las imágenes PNG y sus assets de Unity están en Mapa.\nExporta cada capa manteniendo el nombre, tamaño y posición originales. Si cambias paredes o mueves muebles, actualiza también las colisiones de su escena en Unity.\nLos pisos 4 y 5 tienen texturas, sprites y GUID independientes del piso 3.\n',encoding='utf-8')
        print('Editable verificado:',floor,width,height)
    (ITEMS/'LEEME.txt').write_text('Baterias/Actual: recurso activo. Baterias/Anterior: arte previo.\nCarnet_Acceso: acceso al torniquete. Computadoras/PC_Virus: animación de monitores.\nLinterna, Latas y Electronica: recursos por objeto. Generados: assets y prefabs usados en Unity.\nLlave_Anterior: arte conservado como referencia.\n',encoding='utf-8')
if __name__=='__main__':main()
