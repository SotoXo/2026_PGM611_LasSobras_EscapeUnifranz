from create_piso2_editable import png_rgba
from prepare_u_stairs import png,ROOT
width,height=1248,736
canvas=bytearray(width*height*4)
for name in ['piso','muros','objetos']:
    w,h,p=png_rgba(ROOT/f'Assets/_Project/Art/Levels/Piso_4_Aulas/Mapa/{name}.png');assert (w,h)==(width,height)
    for a in range(0,len(p),4):
        if p[a+3]:canvas[a:a+4]=p[a:a+4]
x,y,w,h=478,486,38,68
pixels=b''.join(canvas[((y+j)*width+x)*4:((y+j)*width+x+w)*4] for j in range(h))
png(ROOT/'Assets/_Project/Art/Levels/Escalera_U/Generado/Logica/Central_Escalera.png',w,h,pixels)
print('Exported the central staircase at its original 38 x 68 map pixels.')
