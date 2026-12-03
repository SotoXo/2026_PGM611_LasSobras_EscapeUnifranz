from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from hashlib import sha256
from copy import deepcopy
import json
from lxml import etree

SOURCE = Path('C:/Users/victus/Downloads/informe unifranz videojuegos.docx')
OUTDIR = Path('D:/Unity/EscapeGrupo/reports/InformeEntrega')
OUT = OUTDIR / 'Informe_UNIFRANZ_actualizado.docx'
OUTDIR.mkdir(parents=True, exist_ok=True)
W = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'
R = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships'
P = 'http://schemas.openxmlformats.org/package/2006/relationships'
NS = {'w': W}
REPO = 'https://github.com/SotoXo/2026_PGM611_LasSobras_EscapeUnifranz'
BRANCH = REPO + '/tree/feature/marco'
DRIVE = 'https://drive.google.com/drive/folders/1dLn3Wdapo5AHEx9H0LALqf1XsUoNcHr-?usp=sharing'
source_hash = sha256(SOURCE.read_bytes()).hexdigest()
with ZipFile(SOURCE) as z:
    entries = {n: z.read(n) for n in z.namelist()}
root = etree.fromstring(entries['word/document.xml'])
rels = etree.fromstring(entries['word/_rels/document.xml.rels'])
body = root.find(f'{{{W}}}body')
paragraphs = list(body.findall(f'{{{W}}}p'))

def text(p):
    return ''.join(p.xpath('.//w:t/text()', namespaces=NS))

def replace(p, value, relationship=None):
    original_rpr = p.find(f'{{{W}}}r/{{{W}}}rPr')
    for child in list(p):
        if child.tag not in (f'{{{W}}}pPr', f'{{{W}}}bookmarkStart', f'{{{W}}}bookmarkEnd'):
            p.remove(child)
    target = p
    if relationship:
        target = etree.SubElement(p, f'{{{W}}}hyperlink', {f'{{{R}}}id': relationship})
        ppr = p.find(f'{{{W}}}pPr')
        if ppr is None:
            ppr = etree.Element(f'{{{W}}}pPr'); p.insert(0, ppr)
        jc = ppr.find(f'{{{W}}}jc')
        if jc is None: jc = etree.SubElement(ppr, f'{{{W}}}jc')
        jc.set(f'{{{W}}}val', 'left')
    run = etree.SubElement(target, f'{{{W}}}r')
    if original_rpr is not None:
        run.append(deepcopy(original_rpr))
    if relationship:
        rpr = run.find(f'{{{W}}}rPr')
        if rpr is None: rpr = etree.SubElement(run, f'{{{W}}}rPr')
        color = rpr.find(f'{{{W}}}color')
        if color is None: color = etree.SubElement(rpr, f'{{{W}}}color')
        color.set(f'{{{W}}}val', '0563C1')
        underline = etree.SubElement(rpr, f'{{{W}}}u')
        underline.set(f'{{{W}}}val', 'single')
    etree.SubElement(run, f'{{{W}}}t').text = value

for name, url in [('EntregaRepo', REPO), ('EntregaRama', BRANCH), ('EntregaDrive', DRIVE)]:
    assert not rels.xpath('//*[@Id=$id]', id='rId' + name)
    etree.SubElement(rels, f'{{{P}}}Relationship', Id='rId' + name,
                     Type=R + '/hyperlink', Target=url, TargetMode='External')

# Update obsolete download wording while retaining the report's factual limits.
for p in paragraphs:
    value = text(p)
    if value == REPO:
        replace(p, REPO, 'rIdEntregaRepo')
    elif value == BRANCH:
        replace(p, BRANCH, 'rIdEntregaRama')
    elif 'Este informe no atribuye un enlace de descarga inexistente' in value:
        replace(p, value.replace('Este informe no atribuye un enlace de descarga inexistente a los ejecutables o al APK.',
                                'Los enlaces de acceso al repositorio y a la carpeta de descarga del ejecutable y del APK se presentan en los anexos B y C.'))
    elif 'El equipo registrado en el proyecto incluye a' in value:
        replace(p, 'El equipo Las Sobras está integrado por Limber Soto Cazu, Abril Michelle Callyagua, Marco Antonio Calderon Rojas y Edson Teddy Tito Chuquimia. Docente: Ing. Ruben Gonzalo Soria Soria. Los recursos y cambios deben conservar la atribución correspondiente a su procedencia y licencia.')

start = next(i for i, p in enumerate(paragraphs) if text(p).strip() == 'Anexo C. Enlace a ejecutables y APK')
old = [p for p in paragraphs[start+1:] if text(p).strip()]
content = [
    ('El ejecutable para Windows y el archivo APK para Android se distribuyen en la carpeta compartida del equipo Las Sobras en Google Drive:', None),
    (DRIVE, 'rIdEntregaDrive'),
    ('Windows: descargar el paquete completo y descomprimirlo. Ejecutar EscapeUNIFRANZ.exe conservando su carpeta de datos y las bibliotecas en la misma ubicación.', None),
    ('Android: descargar el archivo APK de la carpeta e instalarlo en un dispositivo compatible. La configuración del proyecto utiliza ARM64, Android 7.1 o superior y orientación horizontal.', None),
    ('Para acceder al código fuente y a la documentación, utilizar el repositorio del anexo B. Antes del envío definitivo, comprobar que las descargas estén disponibles para el evaluador y ejecutar ambos paquetes para confirmar su funcionamiento y versión.', None),
]
assert len(old) == len(content), (len(old), len(content))
for p, (value, rid) in zip(old, content): replace(p, value, rid)

entries['word/document.xml'] = etree.tostring(root, xml_declaration=True, encoding='UTF-8', standalone=True)
entries['word/_rels/document.xml.rels'] = etree.tostring(rels, xml_declaration=True, encoding='UTF-8', standalone=True)
with ZipFile(OUT, 'w', ZIP_DEFLATED) as z:
    for name, value in entries.items(): z.writestr(name, value)
assert sha256(SOURCE.read_bytes()).hexdigest() == source_hash
with ZipFile(SOURCE) as a, ZipFile(OUT) as b:
    changed = [n for n in a.namelist() if a.read(n) != b.read(n)]
assert changed == ['word/document.xml', 'word/_rels/document.xml.rels'] or set(changed) == {'word/document.xml', 'word/_rels/document.xml.rels'}
print(json.dumps({'output': str(OUT), 'source_unchanged': True, 'modified_parts': changed}, ensure_ascii=False))
