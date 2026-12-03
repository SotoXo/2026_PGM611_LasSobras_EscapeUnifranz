from pathlib import Path
import struct,zlib,json
from prepare_u_stairs import png,ROOT
source=ROOT/'Assets/_Project/Art/Levels/Escalera_U/Logica escalera.aseprite'
data=source.read_bytes();_,_,_,width,height,depth=struct.unpack_from('<I5H',data);assert depth==32
offset=144;layers=[];cels=[]
while offset<len(data):
    size,kind=struct.unpack_from('<IH',data,offset);p=data[offset+6:offset+size]
    if kind==0x2004:
        n=struct.unpack_from('<H',p,16)[0];layers.append(p[18:18+n].decode())
    elif kind==0x2005:
        layer,x,y,opacity,typ=struct.unpack_from('<HhhBH',p);assert typ==2 and opacity==255
        w,h=struct.unpack_from('<HH',p,16);pixels=zlib.decompress(p[20:]);cels.append(dict(name=layers[layer],x=x,y=y,w=w,h=h,pixels=pixels))
    offset+=size
out=ROOT/'reports/LogicaEscalera';out.mkdir(parents=True,exist_ok=True)
for cel in cels:
    png(out/(cel['name']+'.png'),cel['w'],cel['h'],cel['pixels'])
    if cel['name'] in ['Escalera1','Intermedio','Escalera2']:
        png(ROOT/'Assets/_Project/Art/Levels/Escalera_U/Generado/Logica'/(cel['name']+'.png'),cel['w'],cel['h'],cel['pixels'])
def compose(names):
    canvas=bytearray(width*height*4)
    for name in names:
        c=next(c for c in cels if c['name']==name)
        for y in range(c['h']):
            for x in range(c['w']):
                a=(y*c['w']+x)*4;b=((y+c['y'])*width+x+c['x'])*4
                if c['pixels'][a+3]:canvas[b:b+4]=c['pixels'][a:a+4]
    return canvas
for label,names in [('Origen',['Mapa5','Escalera1','Intermedio','Escalera2']),('Destino',['Mapa4','Escalera2','Intermedio','Escalera1']),('Solo_Escaleras',['Escalera1','Intermedio','Escalera2'])]:
    p=compose(names);x,y,w,h=750,530,220,190
    png(out/(label+'.png'),w,h,b''.join(p[((y+j)*width+x)*4:((y+j)*width+x+w)*4] for j in range(h)))
(out/'capas.json').write_text(json.dumps([{k:v for k,v in c.items() if k!='pixels'} for c in cels],indent=2))
print((out/'capas.json').read_text())
