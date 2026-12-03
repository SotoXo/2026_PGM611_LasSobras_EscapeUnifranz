from pathlib import Path
from copy import deepcopy
import re,hashlib,json
from docx import Document
from docx.shared import Inches,Pt,RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH,WD_BREAK,WD_TAB_ALIGNMENT,WD_TAB_LEADER
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.section import WD_SECTION_START
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from PIL import Image,ImageDraw,ImageFont

ROOT=Path('D:/Unity/EscapeGrupo'); WORK=ROOT/'reports/InformeIntegrador'
SOURCE=Path('D:/INTEGRADOR/Informe de integrador/INTEGRADOR2026.docx')
OUT=WORK/'Informe_completo_Escape_UNIFRANZ.docx'
original_hash=hashlib.sha256(SOURCE.read_bytes()).hexdigest()
doc=Document(SOURCE)
cover=[deepcopy(p._p) for p in doc.paragraphs[:46]]
section=deepcopy(doc.sections[0]._sectPr)
table_props=deepcopy(doc.tables[0]._tbl.tblPr)
for element in list(doc._element.body):doc._element.body.remove(element)
for p in cover:
 for sect in p.xpath('.//w:sectPr'):sect.getparent().remove(sect)
 for para in [p,*p.xpath('.//w:txbxContent/w:p')]:
  pr=para.find(qn('w:pPr'))
  if pr is None:pr=OxmlElement('w:pPr');para.insert(0,pr)
  spacing=pr.find(qn('w:spacing'))
  if spacing is None:spacing=OxmlElement('w:spacing');pr.append(spacing)
  spacing.set(qn('w:after'),'0');spacing.set(qn('w:line'),'240');spacing.set(qn('w:lineRule'),'auto')
 for box in p.xpath('.//w:txbxContent/w:p'):
  ts=box.xpath('.//w:t');t=''.join(x.text or ''for x in ts)
  new=None
  if t.startswith('“SISTEMA WEB'):new='“DESARROLLO DE UN VIDEOJUEGO DE TERROR Y EXPLORACIÓN EN DOS DIMENSIONES ESCAPE UNIFRANZ PROYECTO INTEGRADOR GESTIÓN 2026”'
  elif 'CASO:' in t:new='CASO: CAMPUS UNIVERSITARIO UNIFRANZ'
  if new:
   ts[0].text=new
   for x in ts[1:]:x.text=''
 doc._element.body.append(p)
doc._element.body.append(section)

def clear_header(sec):
 for part in [sec.header,sec.first_page_header,sec.even_page_header,sec.footer,sec.first_page_footer,sec.even_page_footer]:
  part.is_linked_to_previous=False
  for x in list(part._element):part._element.remove(x)
  part.add_paragraph()
def field(p,instruction,cached=''):
 instruction=instruction.replace(chr(92)*2,chr(92))
 r=p.add_run();f=OxmlElement('w:fldChar');f.set(qn('w:fldCharType'),'begin');r._r.append(f)
 r=p.add_run();ins=OxmlElement('w:instrText');ins.set(qn('xml:space'),'preserve');ins.text=' '+instruction+' ';r._r.append(ins)
 r=p.add_run();f=OxmlElement('w:fldChar');f.set(qn('w:fldCharType'),'separate');r._r.append(f)
 p.add_run(cached)
 r=p.add_run();f=OxmlElement('w:fldChar');f.set(qn('w:fldCharType'),'end');r._r.append(f)

clear_header(doc.sections[0]);doc.sections[0].different_first_page_header_footer=True
for n in ['Heading 1','Heading 2','Heading 3']:
 s=doc.styles[n];s.font.name='Arial';s.font.size=Pt(12);s.font.bold=True;s.font.color.rgb=RGBColor(0,0,0)
 pf=s.paragraph_format;pf.left_indent=Pt(0);pf.first_line_indent=Pt(0);pf.keep_with_next=True;pf.space_before=Pt(8);pf.space_after=Pt(6);pf.line_spacing=1.15
 for x in list(s.element.rPr or []):
  if x.tag==qn('w:color') and x.get(qn('w:themeColor')):x.attrib.pop(qn('w:themeColor'),None)
 for x in s.element.xpath('./w:pPr/w:numPr'):x.getparent().remove(x)
normal=doc.styles['Normal'];normal.font.name='Arial';normal.font.size=Pt(12)
normal.paragraph_format.line_spacing=1.5;normal.paragraph_format.space_after=Pt(8)
normal.paragraph_format.widow_control=True
for n in ['Caption']:
 s=doc.styles[n];s.font.name='Times New Roman';s.font.size=Pt(10);s.font.bold=True;s.font.italic=True;s.font.color.rgb=RGBColor(0,0,0)
 s.paragraph_format.line_spacing=1;s.paragraph_format.space_after=Pt(3)
if 'AnnexHeading' not in doc.styles:
 s=doc.styles.add_style('AnnexHeading',1);s.base_style=doc.styles['Heading 2'];s.font.name='Arial';s.font.size=Pt(12);s.font.bold=True
 ol=OxmlElement('w:outlineLvl');ol.set(qn('w:val'),'1');s.element.get_or_add_pPr().append(ol)

def heading(text,level=1):
 p=doc.add_paragraph(text,'Heading '+str(level));p.alignment=WD_ALIGN_PARAGRAPH.LEFT
 return p
def body(text):
 p=doc.add_paragraph(text);p.alignment=WD_ALIGN_PARAGRAPH.JUSTIFY
 return p
front=doc.add_section(WD_SECTION_START.NEW_PAGE);clear_header(front);front.different_first_page_header_footer=False
for i,(title,instr) in enumerate([
 ('ÍNDICE GENERAL','TOC \\o "1-3" \\h \\z \\u'),
 ('ÍNDICE DE TABLAS','TOC \\h \\z \\c "Tabla"'),
 ('ÍNDICE DE FIGURAS','TOC \\h \\z \\c "Figura"'),
 ('ÍNDICE DE ANEXOS','TOC \\h \\z \\t "AnnexHeading,1"')]):
 if i:doc.add_page_break()
 p=doc.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.space_after=Pt(18)
 r=p.add_run(title);r.bold=True;r.font.name='Arial';r.font.size=Pt(12)
 if title=='ÍNDICE DE ANEXOS':
  for letter,label,page in [('A','Capturas del videojuego','27'),('B','Enlace al repositorio GitHub','30'),('C','Enlace a ejecutables y APK','31')]:
   p=doc.add_paragraph('Anexo '+letter+'. '+label+'\t');p.paragraph_format.line_spacing=1.15;p.paragraph_format.tab_stops.add_tab_stop(Inches(6.5),WD_TAB_ALIGNMENT.RIGHT,WD_TAB_LEADER.DOTS)
   field(p,'PAGEREF anexo_'+letter+' '+chr(92)+'h',page)
 else:field(doc.add_paragraph(),instr,'Índice pendiente de actualización')
for n in ['toc 1','toc 2','toc 3','TOC 1','TOC 2','TOC 3']:
 try:
  s=doc.styles[n];s.font.name='Arial';s.font.size=Pt(11);s.font.color.rgb=RGBColor(0,0,0);s.paragraph_format.line_spacing=1;s.paragraph_format.space_after=Pt(4)
 except KeyError:pass
main=doc.add_section(WD_SECTION_START.NEW_PAGE);clear_header(main);main.different_first_page_header_footer=False
pg=OxmlElement('w:pgNumType');pg.set(qn('w:start'),'1');pg.set(qn('w:fmt'),'decimal');main._sectPr.append(pg)
p=main.header.paragraphs[0];p.alignment=WD_ALIGN_PARAGRAPH.RIGHT;field(p,'PAGE','1')
for r in p.runs:r.font.name='Arial';r.font.size=Pt(10)

fontpath='C:/Windows/Fonts/arial.ttf';boldpath='C:/Windows/Fonts/arialbd.ttf'
def schematic(name,title,lines):
 im=Image.new('RGB',(1000,470),'#121a25');d=ImageDraw.Draw(im)
 d.text((40,24),title,font=ImageFont.truetype(boldpath,30),fill='#d7e3e4')
 y=90
 for line in lines:
  d.rectangle((45,y,955,y+46),outline='#62d7ce',width=2)
  d.text((65,y+7),line,font=ImageFont.truetype(fontpath,24),fill='white');y+=61
 path=WORK/(name+'.png');im.save(path);return path
fig={
 'build':schematic('fig_build','ESTRUCTURA DE DISTRIBUCIÓN WINDOWS', ['EscapeUNIFRANZ.exe','EscapeUNIFRANZ_Data /','UnityPlayer.dll y bibliotecas de la compilación','Conservar y distribuir la carpeta completa']),
 'menu':schematic('fig_menu','MENÚ PRINCIPAL  ESQUEMA FUNCIONAL',['Nueva partida  |  Continuar','Controles  |  Opciones','Créditos','Salir']),
 'pause':schematic('fig_pause','PAUSA  ESQUEMA FUNCIONAL',['Reanudar','Reintentar desde punto de control','Controles y opciones','Volver al menú principal']),
 'victory':ROOT/'Assets/_Project/Art/PantallaVictoria.png',
 'defeat':ROOT/'Assets/_Project/Art/pantalla gameover.png',
 'game':Path('C:/Users/victus/Pictures/Screenshots/Screenshot 2026-11-19 110033.png'),
 'desk':Path('C:/Users/victus/Pictures/Screenshots/Screenshot 2026-11-19 100409.png'),
 'hall1':Path('C:/Users/victus/Pictures/Screenshots/Screenshot 2026-11-19 094922.png'),
 'hall2':Path('C:/Users/victus/Pictures/Screenshots/Screenshot 2026-11-19 110010.png')}

def caption(label,title):
 p=doc.add_paragraph(style='Caption');p.add_run(label+' ');field(p,'SEQ '+label+' \\* ARABIC');p.add_run('. '+title)
 p.paragraph_format.keep_with_next=True
 p=doc.add_paragraph('Fuente: elaboración propia y recursos del proyecto.');p.alignment=WD_ALIGN_PARAGRAPH.CENTER
 p.paragraph_format.line_spacing=1;p.paragraph_format.space_after=Pt(8)
 for r in p.runs:r.font.name='Times New Roman';r.font.size=Pt(9);r.italic=True

def picture(num,title,key):
 path=fig[key];im=Image.open(path);w,h=im.size
 maxheight=1.5 if num in [1,2] else 1.65 if num in [5,6] else 2.5 if num in [3,4,7,8] else 2.8
 width=min(5.7,maxheight*w/h);height=width*h/w
 p=doc.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.keep_with_next=True;p.paragraph_format.line_spacing=1;p.paragraph_format.space_after=Pt(5)
 p.add_run().add_picture(str(path),width=Inches(width),height=Inches(height))
 caption('Figura',title)

def table(title,rows):
 tab=doc.add_table(rows=0,cols=len(rows[0]));tab.autofit=False
 old=tab._tbl.tblPr;tab._tbl.replace(old,deepcopy(table_props))
 tab.alignment=WD_TABLE_ALIGNMENT.CENTER;tab.autofit=False
 for e in tab._tbl.tblPr.findall(qn('w:tblInd')):tab._tbl.tblPr.remove(e)
 tw=tab._tbl.tblPr.find(qn('w:tblW'));tw.set(qn('w:w'),'9360');tw.set(qn('w:type'),'dxa')
 widths=[1.6,4.9] if len(rows[0])==2 else [1.65,2.3,2.55]
 for col,width in zip(tab.columns,widths):col.width=Inches(width)
 for i,row in enumerate(rows):
  cells=tab.add_row().cells
  for j,(cell,text) in enumerate(zip(cells,row)):
   cell.width=Inches(widths[j]);cell.text=text
   pr=cell._tc.get_or_add_tcPr();sh=OxmlElement('w:shd');sh.set(qn('w:fill'),'92D050' if i==0 else 'FFFFFF' if i%2 else 'F1F6E9');pr.append(sh)
   borders=OxmlElement('w:tcBorders')
   for side in ['top','left','bottom','right']:
    e=OxmlElement('w:'+side);e.set(qn('w:val'),'single');e.set(qn('w:sz'),'4');e.set(qn('w:color'),'76923C');borders.append(e)
   pr.append(borders)
   margins=OxmlElement('w:tcMar')
   for side in ['top','left','bottom','right']:
    e=OxmlElement('w:'+side);e.set(qn('w:w'),'80');e.set(qn('w:type'),'dxa');margins.append(e)
   pr.append(margins)
   for p in cell.paragraphs:
    p.alignment=WD_ALIGN_PARAGRAPH.LEFT;p.paragraph_format.line_spacing=1.05;p.paragraph_format.space_after=Pt(2);p.paragraph_format.space_before=Pt(2)
    for r in p.runs:r.font.name='Arial';r.font.size=Pt(10);r.bold=i==0
  trpr=tab.rows[-1]._tr.get_or_add_trPr();keep=OxmlElement('w:cantSplit');trpr.append(keep)
  if i==0:trpr.append(OxmlElement('w:tblHeader'))
 caption('Tabla',title)

lines=(WORK/'content.txt').read_text(encoding='utf-8').splitlines();i=0;current_page=0
while i<len(lines):
 line=lines[i];i+=1
 if not line:continue
 if line.startswith('@'):
  current_page=int(line[1:])
  if line!='@1':doc.add_page_break()
 elif line.startswith('### '):heading(line[4:],3)
 elif line.startswith('## '):
  t=line[3:]
  if t.startswith('Anexo '):
   p=doc.add_paragraph(t,'AnnexHeading');letter=t[6];bid=str(9001+ord(letter)-ord('A'))
   start=OxmlElement('w:bookmarkStart');start.set(qn('w:id'),bid);start.set(qn('w:name'),'anexo_'+letter)
   end=OxmlElement('w:bookmarkEnd');end.set(qn('w:id'),bid);p._p.insert(1,start);p._p.append(end)
  else:heading(t,2)
 elif line.startswith('# '):heading(line[2:],1)
 elif line.startswith('!figure '):
  n,title,key=line[8:].split('|');picture(int(n),title,key)
 elif line.startswith('!table '):
  title,head=line[7:].split('|',1);rows=[head.split(';')]
  while lines[i]!='!end':rows.append(lines[i].split(';'));i+=1
  i+=1;table(title,rows)
 else:
  p=body(line)
  if current_page==26:
   p.alignment=WD_ALIGN_PARAGRAPH.LEFT;p.paragraph_format.left_indent=Inches(.35);p.paragraph_format.first_line_indent=Inches(-.35);p.paragraph_format.line_spacing=1.15;p.paragraph_format.space_after=Pt(11)

up=OxmlElement('w:updateFields');up.set(qn('w:val'),'true');doc.settings.element.append(up)
doc.core_properties.title='Escape UNIFRANZ Informe del proyecto integrador'
doc.core_properties.author='Marco Antonio Calderon Rojas y equipo Las Sobras'
doc.core_properties.subject='Diseño desarrollo implementación y manual de usuario'
doc.core_properties.comments=''
doc.save(OUT)
assert hashlib.sha256(SOURCE.read_bytes()).hexdigest()==original_hash
(WORK/'build_audit.json').write_text(json.dumps({'source_sha256':original_hash,'output':str(OUT),'tables':len(doc.tables),'figures':len(doc.inline_shapes),'sections':len(doc.sections),'paragraphs':len(doc.paragraphs)},indent=2),encoding='utf-8')
print(OUT)
