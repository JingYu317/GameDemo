from pathlib import Path
import sys
ROOT=Path(__file__).resolve().parent
for s in range(*map(int,sys.argv[sys.argv.index('--')+1:])):
    print("START",s,flush=True)
    exec(compile((ROOT/'level.py').read_text(encoding='utf-8-sig'),'level.py','exec'),dict(SNUM=s,ROOT=ROOT))
    print("DONE",s,flush=True)

