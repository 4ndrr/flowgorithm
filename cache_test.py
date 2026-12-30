import os,sys,subprocess
from pathlib import Path
sys.path.insert(0,'DAISY/kit/tools')
import buildcache as bc
def key(folder, name, headers):
    return bc.key(('dir',folder,('.h','.inc','.def','.s')) if headers else 'same headers',('file',folder+'/'+name))
w='DAISY/kit/w64'
v='backup/DAISY/kit/w64'
for file,h in [('pro.c',False),('font.m',True),('user32.m',True),('gdip.m',False),('managed.c',False)]:
 a,b=key(v,file,h),key(w,file,h)
 assert a!=b
 print(file,a[:12],b[:12])
