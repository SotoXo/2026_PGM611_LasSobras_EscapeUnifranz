"""Package the existing RGBA map layers in LibreSprite's editable ASE format."""
from pathlib import Path
import struct
import zlib

ROOT = Path(__file__).resolve().parents[1]

def png_rgba(path):
    data = Path(path).read_bytes()
    assert data[:8] == b'\x89PNG\r\n\x1a\n'
    offset, packed = 8, bytearray()
    while offset < len(data):
        size = struct.unpack_from('>I', data, offset)[0]
        kind, payload = data[offset+4:offset+8], data[offset+8:offset+8+size]
        if kind == b'IHDR':
            width, height, depth, color, _, _, interlace = struct.unpack('>IIBBBBB', payload)
            assert (depth, color, interlace) == (8, 6, 0), path
        if kind == b'IDAT': packed.extend(payload)
        offset += size + 12
    raw = zlib.decompress(packed)
    stride, previous, rows = width*4, bytearray(width*4), bytearray()
    for y in range(height):
        filt = raw[y*(stride+1)]
        row = bytearray(raw[y*(stride+1)+1:(y+1)*(stride+1)])
        for x in range(stride):
            a, b, c = row[x-4] if x >= 4 else 0, previous[x], previous[x-4] if x >= 4 else 0
            if filt == 1: predictor = a
            elif filt == 2: predictor = b
            elif filt == 3: predictor = (a+b)//2
            elif filt == 4:
                p = a+b-c
                predictor = min(((abs(p-a), 0, a), (abs(p-b), 1, b), (abs(p-c), 2, c)))[2]
            else:
                assert filt == 0
                predictor = 0
            row[x] = (row[x]+predictor) & 255
        rows.extend(row)
        previous = row
    return width, height, bytes(rows)

def chunk(kind, payload):
    return struct.pack('<IH', len(payload)+6, kind)+payload

def main():
    folder = ROOT/'Assets/_Project/Art/Levels/Piso_2_Aulas/Mapa'
    layers = [('Suelo','piso.png'), ('Muros','muros.png'), ('Objetos','objetos.png')]
    chunks, originals = [], []
    for index, (name, filename) in enumerate(layers):
        width, height, rgba = png_rgba(folder/filename)
        assert (width, height) == (960,576)
        text = name.encode('utf8')
        chunks.append(chunk(0x2004, struct.pack('<6HB3xH',3,0,0,0,0,0,255,len(text))+text))
        payload = struct.pack('<HhhBHh5xHH',index,0,0,255,2,0,width,height)+zlib.compress(rgba,9)
        chunks.append(chunk(0x2005,payload))
        originals.append(rgba)
    body = b''.join(chunks)
    frame = struct.pack('<IHHH2xI',16+len(body),0xF1FA,len(chunks),100,0)+body
    header = bytearray(128)
    struct.pack_into('<I5HIH',header,0,128+len(frame),0xA5E0,1,width,height,32,1,100)
    struct.pack_into('<HBB',header,32,256,1,1)
    result = bytes(header)+frame
    output = folder.parent/'Piso_2_editable.ase'
    output.write_bytes(result)
    # Independently read every compressed cel back and compare all pixels.
    offset, recovered, names = 144, [], []
    while offset < len(result):
        size, kind = struct.unpack_from('<IH',result,offset)
        payload = result[offset+6:offset+size]
        if kind == 0x2004:
            length = struct.unpack_from('<H',payload,16)[0]
            names.append(payload[18:18+length].decode('utf8'))
        elif kind == 0x2005:
            recovered.append(zlib.decompress(payload[20:]))
        offset += size
    assert recovered == originals and names == [x[0] for x in layers]
    assert offset == len(result)
    print(f'Verificado: {output}; 960x576 RGBA, capas {names}, píxeles idénticos a los PNG.')

if __name__ == '__main__': main()
