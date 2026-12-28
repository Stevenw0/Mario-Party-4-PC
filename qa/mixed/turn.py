"""Exercise the Linux game library with a synthetic Windows-format turn."""
import ctypes,os,struct,sys
from pathlib import Path
os.environ['PB_SEATS']='2'
lib=ctypes.CDLL(str(Path(sys.argv[1]).resolve()),mode=os.RTLD_LAZY)
load=lib.OnlineLoadTurn
load.argtypes=[ctypes.c_void_p,ctypes.c_uint]
load.restype=ctypes.c_int
for turn in range(1,21):
    state=ctypes.create_string_buffer(444)
    struct.pack_into('<8I',state,0,2,1,turn,20,2,123,456,789)
    struct.pack_into('<B3xBB2xB',state,32,128,turn,20,1)
    for j in range(4):
        struct.pack_into('<H2xB',state,252+j*48,(j<<9)|((j>=2)<<13),j)
    assert load(state,443)==0 and load(state,444)==1
    state[36]=0
    assert load(state,444)==0
print('PASS Linux OnlineLoadTurn: 20 synthetic turns, valid and invalid states')
