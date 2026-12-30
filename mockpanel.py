# Unit test only. Do not modify the shipping DAISY sources.
from pathlib import Path
import shutil
w=Path('engine/w64')
shutil.copytree('DAISY/kit/w64',w,dirs_exist_ok=True)
p=w/'menu.h'
s=p.read_text()
a=s.index('static NSArray *filepanel(')
b=s.index('static int ofn(',a)
s=s[:s.index('{',a)]+r'''{
    return [@[save ? @"C:\\daisy\\Nieuw" : @"C:\\daisy\\Somtest.fprg"] retain];
}
'''+s[b:]
p.write_text(s)
