"""Export the three authored ASE layers without changing the editable source."""
from pathlib import Path
import struct, zlib
from create_piso2_editable import png_rgba
ROOT = Path(__file__).resolve().parents[1]
ART = ROOT/'Assets/_Project/Art/Levels/Escalera_U'
def png(path,w,h,pixels):
    def c(k,d): return struct.pack('>I',len(d))+k+d+struct.pack('>I',zlib.crc32(k+d)&0xffffffff)
    raw=b''.join(b'\0'+pixels[y*w*4:(y+1)*w*4] for y in range(h))
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+c(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+c(b'IDAT',zlib.compress(raw,9))+c(b'IEND',b''))
def main():
    data=(ART/'escalera_U.aseprite').read_bytes(); offset=144; layers={}; merged=bytearray(150*150*4)
    while offset<len(data):
        size,kind=struct.unpack_from('<IH',data,offset);p=data[offset+6:offset+size]
        if kind==0x2005:
            layer,x,y,opacity,typ=struct.unpack_from('<HhhBH',p)
            assert typ==2 and opacity==255
            w,h=struct.unpack_from('<HH',p,16);rgba=zlib.decompress(p[20:]);canvas=bytearray(150*150*4)
            for j in range(h):
                for i in range(w):
                    a=(j*w+i)*4;b=((y+j)*150+x+i)*4
                    canvas[b:b+4]=rgba[a:a+4]
                    if rgba[a+3]:merged[b:b+4]=rgba[a:a+4]
            layers[layer]=canvas
        offset+=size
    for index,name in [(0,'01_Escalera_Entrada'),(1,'02_Descanso'),(2,'03_Escalera_Salida')]:png(ART/'Generado'/f'{name}.png',150,150,layers[index])
    png(ROOT/'reports/Escalera_U_Arte.png',150,150,merged)
    for floor in [3,4,5]:
        folder=ROOT/f'Assets/_Project/Art/Levels/Piso_{floor}_Aulas/Mapa'; image=bytearray(1248*736*4)
        for name in ['piso','muros','objetos']:
            w,h,pixels=png_rgba(folder/f'{name}.png')
            for a in range(0,len(pixels),4):
                if pixels[a+3]:image[a:a+4]=pixels[a:a+4]
        # Lower right stairwell and its corridor, enlarged with nearest-neighbour.
        x,y,w,h=810,520,170,190;small=bytearray(w*h*4)
        for j in range(h):small[j*w*4:(j+1)*w*4]=image[((y+j)*1248+x)*4:((y+j)*1248+x+w)*4]
        png(ROOT/f'reports/Escalera_Zona_Piso{floor}.png',w,h,small)
    print('Exported original stair layers and stairwell previews.')
if __name__=='__main__':main()
