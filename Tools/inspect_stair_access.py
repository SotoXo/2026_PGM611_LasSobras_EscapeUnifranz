from pathlib import Path
from create_piso2_editable import png_rgba
from prepare_u_stairs import png,ROOT,ART
image=bytearray(1248*736*4)
for name in ['piso','muros','objetos']:
    _,_,p=png_rgba(ROOT/f'Assets/_Project/Art/Levels/Piso_5_Aulas/Mapa/{name}.png')
    p=bytearray(p)
    if name!='piso':
        for cx,cy,cw,ch in [(857,86,75,87),(932,90,22,22)]:
            for yy in range(cy,cy+ch):
                for xx in range(cx,cx+cw):p[((735-yy)*1248+xx)*4:((735-yy)*1248+xx)*4+4]=b'\0'*4
    for a in range(0,len(p),4):
        if p[a+3]:image[a:a+4]=p[a:a+4]
for name in ['01_Escalera_Entrada','02_Descanso','03_Escalera_Salida']:
    _,_,p=png_rgba(ART/'Generado'/f'{name}.png')
    for yy in range(75):
        for xx in range(75):
            a=(yy*2*150+xx*2)*4
            if p[a+3]:
                b=((553+yy)*1248+854+xx)*4
                image[b:b+4]=p[a:a+4]
x,y,w,h=810,520,280,190
pixels=bytearray(w*h*4)
for j in range(h):pixels[j*w*4:(j+1)*w*4]=image[((y+j)*1248+x)*4:((y+j)*1248+x+w)*4]
png(ROOT/'reports/Escalera_Acceso.png',w,h,pixels)
