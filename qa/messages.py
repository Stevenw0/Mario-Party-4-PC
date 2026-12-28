"""Export a private USA Rev. 0 translation reference. Do not distribute the output."""
import struct,sys,json
from pathlib import Path
languages={"en":"e","de":"g","fr":"f","es":"s","it":"i"}
if len(sys.argv)==3 and sys.argv[2]=="--check-eu":
 import subprocess
 for code in languages:
  subprocess.run([sys.executable,__file__,sys.argv[1],"--check-"+code],check=True)
 sys.exit(0)
audit=len(sys.argv)==3 and sys.argv[2].startswith('--check-')
if audit:
 code=sys.argv[2][8:]
 if code not in languages:raise SystemExit('Unknown language')
 suffix=languages[code]
if len(sys.argv)!=3:raise SystemExit('python qa/messages.py DISC OUTPUT.json')
f=open(sys.argv[1],'rb')
h=f.read(32768)
def read(pos,n):
 if h[:4]!=b'CISO':
  f.seek(pos);return f.read(n)
 size=struct.unpack_from('<I',h,4)[0]
 out=b''
 while n:
  i,r=divmod(pos,size)
  if not h[8+i]: raise ValueError("Missing CISO block")
  f.seek(32768+sum(h[8:8+i])*size+r)
  k=min(n,size-r);out+=f.read(k);pos+=k;n-=k
 return out
if read(0,8)!=(b'GMPP01\0\0' if audit else b'GMPE01\0\0'):
 raise ValueError('Europe Rev. 0 required' if audit else 'USA Rev. 0 required')
banks=(f'mini_{suffix}.dat'.encode(),f'board_{suffix}.dat'.encode()) if audit else (b'mini_e.dat',b'board_e.dat')
offset,length=struct.unpack('>II',read(0x424,8))
if length>8000000:raise ValueError("Invalid FST")
fst=read(offset,length)
u=lambda data,i:struct.unpack_from('>I',data,i)[0]
count=u(fst,8)
messages={}
for i in range(count):
 a,b,c=struct.unpack_from('>III',fst,i*12)
 name=fst[12*count+(a&0xffffff):].split(b'\0',1)[0]
 if name not in banks:continue
 if c>4000000:raise ValueError("Invalid bank")
 data=read(b,c)
 print(name.decode(),len(data),'bytes')
 for j in range(u(data,0)-1):
  bank,index=struct.unpack_from('>HH',data,u(data,4)+4*j)
  base=u(data,4+4*index)
  for n in range(u(data,base)):
   off=base+u(data,base+4+4*n)
   raw=data[off:data.index(0,off)]
   messages[f'{name.decode()[0]}{bank:04x}{n:04x}']=raw.hex()
if audit:
 import re
 src=Path(__file__).resolve().parents[1]/'partyboard'/'src'
 if not src.is_dir() or not all(any(k.startswith(chr(b[0])) for k in messages) for b in banks):
  raise ValueError('Engine sources and both language banks required')
 # Only literal identifiers can be checked without running each event.
 literal=r'MAKE_MESSID\(\s*(0x[0-9a-fA-F]+|[1-9]\d*|0),\s*(0x[0-9a-fA-F]+|[1-9]\d*|0)\s*\)'
 def verify(label,pairs):
  keys=[f'b{int(x,0):04x}{int(y,0):04x}' for x,y in pairs]
  missing=set(keys)-messages.keys()
  if not keys or missing:raise ValueError((label,sorted(missing)))
  print(label,len(keys),'references OK')
 for folder in ['game/board','REL/modeseldll','REL/mentDll']+[f'REL/w{i:02d}Dll' for i in range(1,7)]:
  files=[p for p in (src/'REL').iterdir() if p.name.lower()==folder[4:].lower()] if folder.startswith('REL/') else [src/folder]
  verify(folder,{pair for root in files for p in root.glob('*.c') for pair in re.findall(literal,p.read_text(errors='replace'))})
 verify('instructions',re.findall(literal+r', // inst_mess\[\d\]',(src/'game/objsub.c').read_text(errors='replace')))
 print(code,len(messages),'entries. Dynamic IDs and visual layout require in-game checks.')
 sys.exit(0)
def spans(raw):
 parts=[]
 i=0
 while i<len(raw):
  if raw[i] not in (16,32) and (raw[i]<48 or raw[i]==255):
   i+=2 if raw[i] in (14,28,30,31) else 1
   continue
  start=i
  while i<len(raw) and (raw[i] in (16,32) or 48<=raw[i]<255):i+=1
  table={16:' ',92:"'",130:',',133:'.',194:'!',195:'?',61:'-'}
  parts.append(''.join(table.get(x,chr(x) if 48<=x<123 or x==32 else f'[{x:02x}]') for x in raw[start:i]))
 return '|'.join(parts)
result={}
for key,value in messages.items():
 raw=bytes.fromhex(value)
 h=2166136261
 for x in raw:h=((h^x)*16777619)&0xffffffff
 result[key[1:]+f':{h:08x}']=spans(raw)
if not messages:raise ValueError('Missing message banks')
print(len(messages),'entries,',len(result),'distinct keys')
with Path(sys.argv[2]).open('x',encoding='utf-8') as out:
 json.dump(result,out,ensure_ascii=False,indent=2)
