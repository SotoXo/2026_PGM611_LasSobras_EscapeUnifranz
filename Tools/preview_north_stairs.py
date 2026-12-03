from pathlib import Path
from create_piso2_editable import png_rgba
from prepare_u_stairs import png,ROOT,ART
image=bytearray(1248*736*4)
for name in ['piso','muros','objetos']:
    _,_,p=png_rgba(ROOT/f'Assets/_Project/Art/Levels/Piso_5_Aulas/Mapa/{name}.png');p=bytearray(p)
    if name!='piso':
        for cx,cy,cw,ch in [(857,86,75,145),(932,90,22,22)]:
            for yy in range(cy,cy+ch):
                for xx in range(cx,cx+cw):p[((735-yy)*1248+xx)*4:((735-yy)*1248+xx)*4+4]=b'\0'*4
    for a in range(0,len(p),4):
        if p[a+3]:image[a:a+4]=p[a:a+4]
for name,sx,sy,w,h,dx,dy,flip,scale in [('01_Escalera_Entrada',10,83,61,62,865,510,True,1),('02_Descanso',10,37,134,48,859,572,False,2),('03_Escalera_Salida',83,83,61,62,859,595,False,2)]:
    tw,th,p=png_rgba(ART/'Generado'/f'{name}.png')
    for yy in range((h+scale-1)//scale):
        for xx in range((w+scale-1)//scale):
            ry=h-1-yy*scale if flip else yy*scale;a=((sy+ry)*tw+sx+xx*scale)*4
            if p[a+3]:image[((dy+yy)*1248+dx+xx)*4:((dy+yy)*1248+dx+xx)*4+4]=p[a:a+4]
_,_,fourth=png_rgba(ROOT/'Assets/_Project/Art/Levels/Piso_5_Aulas/Mapa/chatarra_puerta.png')
for a in range(0,len(fourth),4):
    if fourth[a+3]:image[a:a+4]=fourth[a:a+4]
x,y,w,h=835,480,140,195
pixels=b''.join(image[((y+j)*1248+x)*4:((y+j)*1248+x+w)*4] for j in range(h))
png(ROOT/'reports/Escalera_Entrada_Superior.png',w,h,pixels)
