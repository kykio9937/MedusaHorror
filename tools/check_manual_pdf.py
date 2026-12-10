"""检查学习手册PDF，渲染近期章节与表格代表页。"""
from pathlib import Path
import json
import pypdfium2 as pdfium
from pypdf import PdfReader

base=Path('E:/UnityProjects/PlayerAnimationWork/Manual20261211')
path=base/'MedusaHorror_Unity客户端开发学习与面试手册.pdf'
reader=PdfReader(path)
texts=[page.extract_text() or '' for page in reader.pages]
need=['33 写实堡垒','34 攻城状态','35 生存需求','36 死亡掉落','37 界面输入','38 最近问题','39 现在拿去面试','详细补齐表']
found={s:next((i for i,t in enumerate(texts) if s in t),None) for s in need}
assert all(v is not None for v in found.values()),found
pages=sorted(set([0]+[found[s] for s in ['33 写实堡垒','36 死亡掉落','详细补齐表']]+[found['详细补齐表']+1]))
pdf=pdfium.PdfDocument(str(path))
for i in pages:pdf[i].render(scale=1.25).to_pil().save(base/f'验版_{i+1}.png')
report={'pages':len(texts),'sectionPages':{k:v+1 for k,v in found.items()},'renderedPages':[p+1 for p in pages]}
(base/'PDF检查.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(report,ensure_ascii=False))
